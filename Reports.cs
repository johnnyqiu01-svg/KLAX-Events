using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using BepInEx.Configuration;
namespace KLAX {
 // Disk work never runs on the simulation thread. Drop samples before backlogging.
 internal static class Journal {
    static readonly object gate=new object();
    static readonly Encoding utf8=new UTF8Encoding(false);
    static readonly Queue<Action> work=new Queue<Action>();
    static bool active;
    internal static volatile int status;
    internal static volatile bool fault;
    internal static string root;
    static string Log {get{return Path.Combine(root,"flight.log");}}
    static string Old {get{return Path.Combine(root,"previous.log");}}
    static bool Queue(Action job){
        lock(gate){
            if(work.Count>=8)return false;
            work.Enqueue(job);
            if(!active){active=true;ThreadPool.QueueUserWorkItem(Drain);}
            return true;
        }
    }
    static void Drain(object unused){
        while(true){
            Action job;
            lock(gate){if(work.Count==0){active=false;return;}job=work.Dequeue();}
            try{job();}catch(Exception){fault=true;}
        }
    }
    internal static void Append(string value){
        if(value.Length==0)return;
        Queue(delegate{
            Directory.CreateDirectory(root);
            if(File.Exists(Log)&&new FileInfo(Log).Length+utf8.GetByteCount(value)>1024*1024){
                if(File.Exists(Old))File.Delete(Old);
                File.Move(Log,Old);
            }
            File.AppendAllText(Log,value,utf8);
        });
    }
    // Always serialize deletion behind any final append. Never glob user files.
    internal static void DeleteLogs(){
        status=1;
        if(!Queue(delegate{
            try{
                if(File.Exists(Log))File.Delete(Log);
                if(File.Exists(Old))File.Delete(Old);
                fault=false;status=3;
            }catch(Exception){fault=true;status=-2;}
        }))status=-2;
    }
    internal static void Save(string text,bool export){
        status=1;
        if(!Queue(delegate{
            try{Directory.CreateDirectory(root);
            string name=(export?"export-":"report-")+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".txt";
            using(var stream=new FileStream(Path.Combine(root,name),FileMode.CreateNew,FileAccess.Write)){
                var data=utf8.GetBytes(text);stream.Write(data,0,data.Length);
                if(export)foreach(string f in new[]{Old,Log})if(File.Exists(f))using(var input=File.OpenRead(f))input.CopyTo(stream);
            }
            status=2;}catch(Exception){fault=true;status=-1;}
        }))status=-1;
    }
 }
 public sealed partial class Sector {
    static ConfigEntry<int> diagMode;
    static ConfigEntry<bool> compact;
    readonly StringBuilder samples=new StringBuilder(4096);
    readonly List<string> recent=new List<string>();
    float flushAt,verboseUntil,worstFrame,worstRadar,statsStart,reportPulse,stampSec;
    int frames,stampId,ackId,reportCounter;
    string reportTime="",reportText="",reportHeader="";
    bool reporting,toolsPage,ownsPause,submitting,forceFocus;
    Vector2 scroll;
    float previousSpeed;
    readonly Dictionary<SteamLink.Peer,float> leases=new Dictionary<SteamLink.Peer,float>();
    readonly List<SteamLink.Peer> expired=new List<SteamLink.Peer>();
    internal static bool WritingReport {get{return currentSector&&currentSector.reporting;}}
    bool ReportPaused {get{return reporting||(!guest?leases.Count>0:Connected&&remote.Reporting);}}
    float Stamp {get{return guest?(remote==null?0:remote.Seconds):Time.realtimeSinceStartup-sixStart;}}
    long Session {get{return guest?(remote==null?0:remote.Shift):shift;}}
    bool Detailed {get{return Logging&&verboseUntil>Time.realtimeSinceStartup;}}
    void History(string item){
        if(recent.Count>=6)recent.RemoveAt(0);
        recent.Add(Words.Timer((int)Stamp)+"   "+item);
    }
    string Header(){
        return "KLAX 1.6.2-beta.8-r24 / "+Application.version+" / "+Application.platform+" / "+mode+
          " / "+Screen.width+"x"+Screen.height+" / shift "+Session.ToString("X")+" / session "+Room.SessionCode;
    }
    bool awaitingLogTag;
    void RecordSession(){
        awaitingLogTag=guest&&Logging&&Room.SessionCode=="local";
        if(Logging)Record(Header());
    }
    void CompleteLogTag(string tag){
        if(!awaitingLogTag)return;
        if(!Logging){awaitingLogTag=false;return;}
        if(tag=="local"||samples.Length>12288)return;
        Record("shift "+Session.ToString("X")+" / session "+tag);
        awaitingLogTag=false;
    }
    void Record(string text){
        if(!Logging||samples.Length>12288)return;
        if(samples.Length==0)samples.Append(Session.ToString("X")).Append(' ');
        samples.Append(Stamp.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)).Append(' ').AppendLine(text);
    }
    void FlushLog(){if(samples.Length>0){if(Logging)Journal.Append(samples.ToString());samples.Length=0;}}
    int stepsNow,maxPhysics;
    long lastWall,maxWall;
    void FixedUpdate(){if(Logging)stepsNow++;}
    void Sample(){
        if(!Logging){stepsNow=maxPhysics=0;lastWall=maxWall=0;return;}
        long tick=System.Diagnostics.Stopwatch.GetTimestamp();
        if(lastWall!=0)maxWall=Math.Max(maxWall,tick-lastWall);
        lastWall=tick;maxPhysics=Math.Max(maxPhysics,stepsNow);stepsNow=0;
        float now=Time.realtimeSinceStartup;
        FrameSample();
        frames++;worstFrame=Mathf.Max(worstFrame,Time.unscaledDeltaTime);
        if(now<flushAt)return;
        if(MetricsOn)Record("fps="+Mathf.RoundToInt(frames/Mathf.Max(.1f,now-statsStart))+" maxMs="+(int)(worstFrame*1000)+
            " wallMaxMs="+(maxWall*1000/System.Diagnostics.Stopwatch.Frequency)+" maxPhysicsSteps="+maxPhysics+
            " radarMs="+(int)(worstRadar*1000)+" traffic="+(guest?(remote==null?0:remote.Planes.Length):AircraftManager.GetAircraft().Length)+
            " "+TimingSummary()+" speed="+Time.timeScale.ToString("F1")+" seq="+(guest&&remote!=null?remote.Seq:serial));
        maxWall=0;maxPhysics=0;frames=0;worstFrame=worstRadar=0;statsStart=now;flushAt=now+10;
        FlushLog();
    }
    void OpenReport(){
        if(reporting||Journal.status==1||guest&&(!FreshRadar||link==null))return;
        logQuestion=0;panel=false;placing=false;ResetGestures();CancelHold();selectedPlane=0;
        reporting=forceFocus=true;submitting=false;reportText="";category=0;scroll=Vector2.zero;Journal.status=0;
        stampId=++reportCounter;ackId=0;
        reportTime=DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff 'UTC'");
        stampSec=Stamp;
        reportHeader=Header()+"\n"+reportTime+" / host +"+stampSec.ToString("F2")+"s / frame "+(guest?remote.Seq:serial)+
            " / event "+(guest?remote.Alert.Kind:clock.Active?(int)clock.Current:-1);
        reportHeader+="\n"+Evidence();
        Record("report mark "+reportTime);FlushLog();
        Pulse(true);PauseReports();
    }
    void Pulse(bool start){
        reportPulse=Time.realtimeSinceStartup+1;
        if(!guest||link==null||!Connected)return;
        try{link.Send(Side(11,remote.Shift,remote.Seq,w=>{w.Write(stampId);w.Write(start);}),true);}
        catch(Exception){ackId=0;}
    }
    void ReportRequest(SteamLink.Peer p,int n,bool start){
        if(n<1||n<p.ReportId||n==p.ReportId&&p.Released)return;
        p.ReportId=n;p.Released=!start;
        if(start){
            if(!leases.ContainsKey(p))Record("guest report mark");
            leases[p]=Time.realtimeSinceStartup+4;
            PauseReports();
            if(link!=null)link.Send(Side(12,shift,serial,w=>w.Write(n)),true,false,p);
        }else leases.Remove(p);
    }
    void PauseReports(){
        if(guest||!TimeManager.Instance)return;
        if(ReportPaused){
            if(Time.timeScale>0){
                if(!ownsPause){ownsPause=true;previousSpeed=Time.timeScale;}
                TimeManager.Instance.Pause(false);
                Time.timeScale=0;
            }
        }else if(ownsPause){
            ownsPause=false;
            if(!level||level.ShowingPauseMenu||level.ShowingOptions||wasChoosing||TimeManager.Instance.Paused||
                (UpgradeManager.Instance&&UpgradeManager.Instance.HasShowingUpgradePanel)||
                (GameOverManager.Instance&&GameOverManager.Instance.GameOverFlag))return;
            if(Time.timeScale==0){TimeManager.Instance.Resume(false);Time.timeScale=previousSpeed;}
        }
    }
    void EndReport(){
        if(reporting)Pulse(false);
        reporting=false;submitting=false;ackId=0;reportText="";
        PauseReports();
    }
    void ReportTick(){
        if(guest){
            if(reporting&&Time.realtimeSinceStartup>=reportPulse)Pulse(true);
        }else if(leases.Count>0){
            expired.Clear();
            foreach(var v in leases)if(v.Value<Time.realtimeSinceStartup||!v.Key.Active)expired.Add(v.Key);
            foreach(var p in expired)leases.Remove(p);
        }
        if(submitting&&Journal.status==2){EndReport();toolsPage=panel=true;}
        if(submitting&&Journal.status<0)submitting=false;
        PauseReports();
    }
    void SaveReport(){
        if(!reporting||submitting)return;
        Record("report save");FlushLog();submitting=true;
        Journal.Save(reportHeader+"\n"+(category==0?"":sevenWords["en"][category+6]+"\n")+reportText.Trim()+"\n",false);
    }
    void ReportWindow(){
        var mat=GUI.matrix;
        float s=Mathf.Min(Screen.width/600f,Screen.height/415f);
        try{
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-560*s)/2,(Screen.height-354*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
            Fill(new Rect(0,0,560,354),PanelColor);Fill(new Rect(0,0,4,354),Cyan);
            Fit(new Rect(18,10,524,34),B(0)+"   /   "+(guest&&(!FreshRadar||!remote.Reporting||ackId!=stampId)?Ui.T("Waiting"):Ui.T("Paused")),title);
            Fill(new Rect(20,47,520,34),new Color(.11f,.26f,.32f));
            Fit(new Rect(26,48,508,32),reportTime+"    +"+stampSec.ToString("F2")+" s",title);
            Fit(new Rect(24,86,320,26),B(6),caption);
            if(Tile(350,82,185,(category==0?"–":V(6+category))+"   >")&&!submitting)category=(category+1)%6;
            var style=new GUIStyle(GUI.skin.textArea){font=uiFont,fontSize=16,wordWrap=true,richText=false};
            float h=Mathf.Max(124,style.CalcHeight(new GUIContent(reportText+" "),490)+18);
            var viewport=new Rect(24,114,512,128);
            // Exclude the visible field in outer coordinates, regardless of scroll.
            Handheld.Field(new Rect(viewport.x,viewport.y,490,viewport.height),"klax-note",true);
            scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,490,h));
            GUI.SetNextControlName("klax-note");
            string text=GUI.TextArea(new Rect(0,0,490,h),reportText,1600,style);
            if(!submitting)reportText=text;
            if(forceFocus&&Event.current.type==EventType.Repaint){GUI.FocusControl("klax-note");forceFocus=false;}
            GUI.EndScrollView();
            Fit(new Rect(16,249,528,25),Journal.status<0?B(8):B(13),caption);
            if(Tile(24,294,242,B(5))&&!submitting){EndReport();return;}
            if(Tile(280,294,256,submitting?Ui.T("Waiting"):B(4),true)&&!submitting){
                SaveReport();
            }
        }finally{GUI.matrix=mat;}
    }
 }
}
