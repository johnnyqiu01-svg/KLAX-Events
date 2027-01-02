using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    static readonly string[] warnings={"Traffic","Terrain","FlightRestriction","FailedToLand","WatchBoundary","RejectTakeoff","LandingInProgress","AngleTooSteep","Overcrowded","CanNotComply","AWE1549/a4Unable"};
    static readonly Type noticeType=Real("SafetyNotice");
    static readonly FieldInfo signalStart=noticeType==null?null:noticeType.GetField("trafficStarted",Any),
        signalPlane=noticeType==null?null:noticeType.GetField("Aircraft",Any),
        signalActive=noticeType==null?null:noticeType.GetField("trafficActive",Any),
        edges=typeof(BoundaryWarner).GetField("setUpdate",Any),
        nativeAlerts=typeof(Aircraft).GetField("TCASWarns",Any);
    static readonly MethodInfo callout=typeof(AudioManager).GetMethod("PlayWithCallsign",Any);
    int soundNumber,heardNumber;
    readonly Dictionary<int,float> blinking=new Dictionary<int,float>();
    static void Listen(Harmony h){
        Monitor(h,typeof(AudioManager),"PlayWithCallsign","SendCall",false);
        Monitor(h,typeof(AudioManager),"PlayWithCallsignEV","EventCall",false);
        Monitor(h,typeof(AudioManager),"PlayTakeOff","RunwaySound",false);
        Monitor(h,typeof(AudioManager),"PlayLand","RunwaySound",false);
        Monitor(h,safety,"PlayCautionTone","SendCaution",false);
        Monitor(h,noticeType,"UpdateCollisionIcon","NoticeTime",true);
    }
    static void NoticeTime(object __instance){
        var s=currentSector;
        if(!OurSector(s)||signalPlane==null||signalStart==null||signalActive==null)return;
        var a=signalPlane.GetValue(__instance) as Aircraft;
        if(a&&(bool)signalActive.GetValue(__instance))s.blinking[a.GetInstanceID()]=(float)signalStart.GetValue(__instance);
    }
    void ResetAlarms(){hazardSent=false;blinking.Clear();heardNumber=0;nextBell=0;}
    static void SendCall(object[] __args){
        var s=currentSector;if(!OurSector(s)||__args.Length!=6)return;
        string path=__args[0] as string;if(path==null)return;
        int cut=path.LastIndexOf("/Random_",StringComparison.Ordinal);byte variant;
        int k=cut<0?-1:Array.IndexOf(warnings,path.Substring(0,cut));
        if(k<0||!byte.TryParse(path.Substring(cut+8),out variant)){s.RelayRadio(__args,false);return;}
        if(k>=3&&k!=4)s.denialFrame=Time.frameCount;
        if(k==3)s.Record("cannot land request id="+(s.alarmFrame==Time.frameCount?s.alarmFlight:0));
        if(s.link==null||s.link.Count==0)return;
        s.SendAlarm(k,variant,Convert.ToByte(__args[2]),(float)__args[3],(bool)__args[4],(bool)__args[5]);
    }
    int denialFrame=-1;
    static void EventCall(object[] __args){
        var s=currentSector;if(OurSector(s)&&__args.Length==7)s.RelayRadio(__args,true);
    }
    static void RunwaySound(MethodBase __originalMethod){
        var s=currentSector;if(!OurSector(s)||s.link==null||s.serial<1||s.link.Count==0)return;
        s.link.Send(Side(15,s.shift,s.serial,w=>{w.Write(++s.soundNumber);w.Write(__originalMethod.Name=="PlayLand");}),true);
    }
    static bool RadioText(string v,int limit){
        if(v.Length>limit)return false;
        foreach(char c in v)if(!(c>='A'&&c<='Z'||c>='a'&&c<='z'||c>='0'&&c<='9'||c=='_'||c=='-'||c==' '))return false;
        return true;
    }
    static bool ValidRadio(string path,string call,string voice){
        if(path.Length>104||!RadioText(call,36)||!RadioText(voice,36))return false;
        string[] parts=path.Split('/');
        if(parts.Length>6)return false;
        foreach(string part in parts)if(part.Length==0||!RadioText(part,48))return false;
        return true;
    }
    void RelayRadio(object[] args,bool special){
        string path=args[0] as string??"",call=args[1] as string??"",voice=special?(args[2] as string??""):"";
        if(!ValidRadio(path,call,voice))return;
        if(path.Contains("TooSteep")||path.Contains("Unable")||path.Contains("FailedToLand"))denialFrame=Time.frameCount;
        if(serial<1||link==null||link.Count==0)return;
        link.Send(Side(14,shift,serial,w=>{
            w.Write(++soundNumber);w.Write(special);w.Write(path);w.Write(call);w.Write(voice);
            w.Write(special?(byte)0:Convert.ToByte(args[2]));w.Write((float)args[3]);
            w.Write((bool)args[4]);w.Write((bool)args[5]);w.Write(special&&(bool)args[6]);
        }),true);
    }
    void Radio(BinaryReader r,int type){
        if(!ScopeReady||!FreshRadar||remote.Paused||!AudioManager.instance)return;
        int n=r.ReadInt32();if(n<=heardNumber)return;
        var am=AudioManager.instance;
        if(type==15){
            bool land=r.ReadBoolean();heardNumber=n;
            if(land)am.PlayLand();else am.PlayTakeOff();
            if(SubtitlesManager.Instance){if(land)SubtitlesManager.Instance.SetLand();else SubtitlesManager.Instance.SetTakeOff();}
            return;
        }
        bool ev=r.ReadBoolean();string path=r.ReadString(),call=r.ReadString(),voice=r.ReadString();
        int character=r.ReadByte();float wait=r.ReadSingle();
        bool ignore=r.ReadBoolean(),noise=r.ReadBoolean(),finish=r.ReadBoolean();
        if(!ValidRadio(path,call,voice)||character>3||!(wait>=0&&wait<=30)||r.BaseStream.Position!=r.BaseStream.Length)return;
        heardNumber=n;
        if(call.Length==0)call=null;
        am.StartCoroutine(ev?am.PlayWithCallsignEV(path,call,voice,wait,ignore,noise,finish):
            am.PlayWithCallsign(path,call,(AudioManager.AudioCharacter)character,wait,ignore,noise));
        var sub=SubtitlesManager.Instance;if(!sub)return;
        if(path.Contains("AngleTooSteep"))sub.SetAngleTooSteep();
        else if(path.Contains("VectorTo/Waypoint"))sub.SetVectorToWaypoint();
        else if(path.Contains("VectorTo/Destination"))sub.SetVectorToDestination();
        else if(path.Contains("LandingProfileEstablished"))sub.SetLandingProfileEstablished();
    }
    static void SendCaution(){
        var s=currentSector;if(OurSector(s))s.SendAlarm(11,0,0,0,false,false);
    }
    float alertCrowdedUntil;
    void SendAlarm(int kind,byte variant,byte voice,float wait,bool a,bool b){
        alertCrowdedUntil=Time.unscaledTime+2;
        if(serial<1||link==null||link.Count==0)return;
        try{
            var packet=AlarmPacket(shift,serial,++soundNumber,kind,variant,voice,wait,a,b);
            if(kind==3&&alarmFrame==Time.frameCount){
                Array.Resize(ref packet,34);
                Buffer.BlockCopy(BitConverter.GetBytes(alarmFlight),0,packet,30,4);
            }
            link.Send(packet,true);
        }
        catch(Exception ex){Logger.LogWarning("Alarm relay unavailable "+ex.Message);}
    }
    static byte[] AlarmPacket(long session,int seq,int number,int kind,byte variant,byte voice,float wait,bool a,bool b){
        return Side(10,session,seq,w=>{w.Write(number);w.Write((byte)kind);w.Write(variant);w.Write(voice);w.Write(wait);w.Write(a);w.Write(b);});
    }
    void ReadAlarm(BinaryReader r){
        alertCrowdedUntil=Time.unscaledTime+2;
        int n=r.ReadInt32(),k=r.ReadByte(),v=r.ReadByte(),voice=r.ReadByte();
        float wait=r.ReadSingle();bool a=r.ReadBoolean(),b=r.ReadBoolean();
        if(n<=heardNumber||k>11||v>32||voice>3||!(wait>=0&&wait<=15)||!ScopeReady||!FreshRadar||remote.Paused)return;
        heardNumber=n;
        if(k==3){
            int id=r.BaseStream.Length==34?r.ReadInt32():0;
            Record("cannot land received id="+id+" seq="+remote.Seq);
            if(id!=0&&!NewAlert(~id,1.5f))return;
        }
        if(k==11){Bell();return;}
        var am=AudioManager.instance;
        if(!am||callout==null)return;
        var param=callout.GetParameters()[2].ParameterType;
        var it=callout.Invoke(am,new object[]{warnings[k]+"/Random_"+v,null,Enum.ToObject(param,voice),wait,a,b}) as IEnumerator;
        if(it!=null)am.StartCoroutine(it);
        var titles=SubtitlesManager.Instance;
        if(titles&&k<9){
            var sub=typeof(SubtitlesManager).GetMethod("Set"+(k==8?"WaypointCrowded":warnings[k]),Any,null,Type.EmptyTypes,null);
            if(sub!=null)sub.Invoke(titles,null);
        }
    }
    void Bell(){
        if(caution==null||Time.unscaledTime<nextBell)return;
        nextBell=Time.unscaledTime+.2f;
        try{caution.Invoke(null,new object[]{Vector3.zero});}catch(Exception){nextBell=float.MaxValue;}
    }
    void ApplyAlerts(Frame f){
        if(previousFrame==null)heardNumber=Math.Max(heardNumber,f.Alerts);
    }

    void FillSignals(Frame f){
        f.Held=heldStrips;f.Final=approachStrips;f.Occupied=occupiedStrips;f.Alerts=soundNumber;
    }
    void ReadBlink(Aircraft a,ref Track t){
        int id=a.GetInstanceID();
        if(a.boundaryWarner&&edges!=null&&(bool)edges.GetValue(a.boundaryWarner))t.Flags|=8;
        var list=nativeAlerts==null?null:nativeAlerts.GetValue(a) as IDictionary;
        if(list!=null&&list.Count!=0&&incidents==null)t.Flags|=1;
        if(t.Warning<10)t.Flags|=t.Warning;
        if(t.Flags==0&&t.Warning==0){blinking.Remove(id);return;}
        float anchor;
        if(!blinking.TryGetValue(id,out anchor))blinking[id]=anchor=Time.unscaledTime;
        t.Blink=(byte)(Mathf.Repeat(Time.unscaledTime-anchor,.8f)*300);
        if(blinking.Count>128)blinking.Clear();
    }
    bool Lit(Track t){
        return (t.Flags!=0||t.Warning!=0)&&FreshRadar&&Mathf.Repeat(t.Blink/300f+Mathf.Max(0,Time.realtimeSinceStartup-received),.8f)<.4f;
    }
    int holdingFix;
    Vector2 liftHere;
    float heldSince;
    void CancelHold(){holdingFix=0;heldSince=0;}
    bool HoldFix(float s,Vector2 point,int pick,bool bar){
        var ev=Event.current;
        if(!FreshRadar||!guestReady||remote.Paused||placing||panel||selectedPlane!=0||railMoving){
            CancelHold();return false;
        }
        if(holdingFix==0){
            if(ev.type!=EventType.MouseDown||ev.button!=0||pick!=0||bar||controls&&controls.Contains(point))return false;
            var f=details.Values.Where(x=>!x.Pending&&(x.Kind==1||x.Kind==2)&&x.Count==0)
                .OrderBy(x=>Vector2.Distance(point,ScreenPoint(x.Pos))).FirstOrDefault();
            if(f==null||Vector2.Distance(point,ScreenPoint(f.Pos))>16*s)return false;
            holdingFix=f.Id;liftHere=point;heldSince=Time.unscaledTime;ev.Use();return true;
        }
        FixInfo fix;
        if(!details.TryGetValue(holdingFix,out fix)||fix.Pending||fix.Count!=0||Vector2.Distance(point,liftHere)>14*s||ev.type==EventType.MouseDown||ev.type==EventType.MouseUp){
            CancelHold();return false;
        }
        float ftime=Time.unscaledTime-heldSince;
        if(ev.type==EventType.Repaint){
            var center=ScreenPoint(fix.Pos);
            for(int j=0;j<24*Mathf.Min(1,ftime/.6f);j++){
                float a=(j-6)*Mathf.PI/12;
                Icon(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*17*s,3*s,0,Mint);
            }
        }
        if(ftime>=.6f){
            editId=holdingFix;editMode=1;draft=fix.Name;placing=true;CancelHold();
        }
        return ev.type==EventType.MouseDrag;
    }
 }
}
