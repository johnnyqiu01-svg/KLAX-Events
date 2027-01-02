using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Steamworks;

namespace KLAX {
 // Use the Steam keyboard only on a deliberate tap, never during focus changes.
 internal static class Handheld {
    static float retry;
    internal static bool Available(){
        try{return SteamManager.Initialized&&(SteamUtils.IsSteamRunningOnSteamDeck()||SteamUtils.IsSteamInBigPictureMode());}
        catch(Exception){return false;}
    }
    internal static void Field(Rect box,string control,bool multiline){
        var e=Event.current;
        if(e.type!=EventType.MouseDown||e.button!=0||!box.Contains(e.mousePosition))return;
        if(!Available())return;
        Open(box,control,multiline);
    }
    static Rect KeyboardArea(Vector2 p,Vector2 q,int width,int height){
        // Steam expects game-window pixels. Clip both corners before computing size.
        return Rect.MinMaxRect(Mathf.Clamp(Mathf.FloorToInt(p.x),0,width),Mathf.Clamp(Mathf.FloorToInt(p.y),0,height),
            Mathf.Clamp(Mathf.CeilToInt(q.x),0,width),Mathf.Clamp(Mathf.CeilToInt(q.y),0,height));
    }
    internal static void Open(Rect box,string control,bool multiline){
        if(Time.realtimeSinceStartup<retry)return;
        retry=Time.realtimeSinceStartup+.4f;
        GUI.FocusControl(control);
        try{
            var p=GUIUtility.GUIToScreenPoint(box.min);
            var q=GUIUtility.GUIToScreenPoint(box.max);
            var area=KeyboardArea(p,q,Screen.width,Screen.height);
            if(area.width<1||area.height<1)return;
            var kind=multiline?EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeMultipleLines:
                EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeSingleLine;
            if(SteamManager.Initialized&&SteamUtils.IsOverlayEnabled()&&SteamUtils.ShowFloatingGamepadTextInput(kind,
                (int)area.x,(int)area.y,(int)area.width,(int)area.height))return;
        }catch(Exception){}
        Sector.Logger.LogInfo("Steam keyboard unavailable. Use Steam + X or the local keypad.");
    }
 }
 public sealed partial class Sector {
    // A bounded time history is independent of the asynchronous file queue.
    struct Window {
        internal int Second,Frames,Slow,Updates,Skipped,Stale;
        internal float Worst,MaxGap;
    }
    readonly Window[] timing=new Window[15];
    readonly Queue<string> syncHistory=new Queue<string>(8);
    float lastAckMs=-1,sentAt=-1,variation;
    int lastSecond=-1;
    bool MetricsOn {get{return Logging;}}
    void ResetWindow(){
        Array.Clear(timing,0,timing.Length);lastSecond=-1;lastAckMs=sentAt=-1;syncHistory.Clear();
    }
    int Bucket(){
        int sec=(int)Time.unscaledTime;
        int i=sec%timing.Length;
        if(sec!=lastSecond){timing[i]=new Window{Second=sec};lastSecond=sec;}
        return i;
    }
    void FrameSample(){
        if(!MetricsOn)return;
        int i=Bucket();float ms=Time.unscaledDeltaTime*1000;
        timing[i].Frames++;
        if(ms>16.67f)timing[i].Slow++;
        timing[i].Worst=Mathf.Max(timing[i].Worst,ms);
    }
    void SyncNote(string msg){
        if(!MetricsOn)return;
        if(syncHistory.Count>=8)syncHistory.Dequeue();
        syncHistory.Enqueue(Stamp.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+" "+msg);
    }
    void RadarSample(Frame f,float now,bool stale){
        if(!MetricsOn)return;
        int i=Bucket();
        if(stale){timing[i].Stale++;return;}
        timing[i].Updates++;
        if(remote==null||remote.Shift!=f.Shift){SyncNote("first radar");return;}
        int skipped=Math.Max(0,f.Seq-remote.Seq-1);
        timing[i].Skipped+=skipped;
        float gap=now-received;
        worstRadar=Mathf.Max(worstRadar,gap);
        timing[i].MaxGap=Mathf.Max(timing[i].MaxGap,gap*1000);
        if(skipped>0||gap>.35f)SyncNote("radar seq="+f.Seq+" gapMs="+Mathf.RoundToInt(gap*1000)+" skipped="+skipped);
    }
    string TimingSummary(){
        if(!MetricsOn)return "Diagnostics off";
        int n=0,slow=0,count=0,lost=0,stale=0;float peak=0,gap=0;
        foreach(var w in timing){
            if((int)Time.unscaledTime-w.Second>=timing.Length)continue;
            n+=w.Frames;slow+=w.Slow;peak=Mathf.Max(peak,w.Worst);count+=w.Updates;
            gap=Mathf.Max(gap,w.MaxGap);lost+=w.Skipped;stale+=w.Stale;
        }
        return "recent<=15s frames="+n+" over16.67ms="+slow+" peakMs="+Mathf.RoundToInt(peak)+
            (guest?" updates="+count+" seqGaps="+lost+" stale="+stale+" maxGapMs="+Mathf.RoundToInt(gap)+
            " ageMs="+(remote==null?-1:Mathf.RoundToInt(1000*(Time.realtimeSinceStartup-received)))+
            " jitterMs="+Mathf.RoundToInt(variation*1000)+" lastAckMs="+Mathf.RoundToInt(lastAckMs):
            " peers="+(link==null?0:link.Count))+" pending="+buffered.Count;
    }
    string Evidence(){
        var text=new StringBuilder(TimingSummary());
        if(MetricsOn)text.Append(" orders=").Append(commandCount).Append(" refused=").Append(commandRefused).Append(" retries=").Append(commandRetries).Append(" details=").Append(hasDetails);
        if(MetricsOn)foreach(string s in syncHistory)text.Append("\n").Append(s);
        return text.ToString();
    }

    // Reserve symbols first. Stable, symmetric candidate order prevents
    // one aircraft from permanently masking an adjacent flight or escort.
    readonly List<Rect> exclusions=new List<Rect>(64);
    readonly Dictionary<int,int> corners=new Dictionary<int,int>();
    readonly Dictionary<int,Vector2> plotted=new Dictionary<int,Vector2>();
    void Reserve(Vector2 p,float radiusPx){
        exclusions.Add(Centered(p,radiusPx*2,radiusPx*2));
    }
    void BeginLabels(float s){
        tags.Clear();exclusions.Clear();plotted.Clear();
        if(corners.Count>160)corners.Clear();
        exclusions.Add(new Rect(Screen.width-190*s,0,190*s,95*s));
        exclusions.Add(new Rect(0,0,100*s,90*s));
        float px=PixelsPerUnit;
        exclusions.Add(Centered(ScreenPoint(new Vector2(5.18f,4.11f)),2.15f*px,.94f*px));
        exclusions.Add(new Rect(0,Screen.height-239*s,154*s,239*s));
        if(guest){
            exclusions.Add(railBox);exclusions.Add(tapBox);
            foreach(var w in remote.Fixes)Reserve(ScreenPoint(new Vector2(w.X,w.Y)),9*s);
            foreach(var t in remote.Planes){
                if(t.State==4||t.State==7)continue;
                Vector2 p=Plot(t);plotted[t.Id]=p;
                if(t.Warning!=0||t.Flags!=0)exclusions.Add(Centered(p+Vector2.up*(t.Native!=0||t.Id==remote.Alert.Target?53:30)*s,88*s,19*s));
                if(t.Native!=0)exclusions.Add(Centered(p+new Vector2(0,32*s),70*s,19*s));
                Reserve(p,(t.ProtectedStrip!=0?22:19)*s);
            }
        }else foreach(var a in picture){
            if(!a||a.state==Aircraft.State.Crashed)continue;
            Vector2 p=ScreenPoint(a.transform.position);
            plotted[a.GetInstanceID()]=p;Reserve(p,19*s);
        }
        int kind=guest?remote.Alert.Kind:clock!=null&&clock.Active?(int)clock.Current:-1;
        if(kind>=0||!guest&&intro>0)exclusions.Add(new Rect(Screen.width*.135f,0,Screen.width*.73f,79*s));
        if(kind==2||kind==18){
            if(guest?remote.Marks.Length==3:kind==2||generated>0)
                for(int i=0;i<3;i++)Reserve(ScreenPoint(tracks[i]),Mathf.Max((i==0?31:21)*s,protectedRadius[i]*PixelsPerUnit));
        }else if(kind>=0&&radius>0)Reserve(ScreenPoint(zone),Mathf.Max(19*s,radius*PixelsPerUnit));
    }
    Rect PlaceTag(int id,Vector2 p,float width,float s){
        int preferred;
        corners.TryGetValue(id,out preferred);
        Rect best=new Rect();float cost=float.MaxValue;
        for(int i=-1;i<12;i++){
            int k=i<0?preferred:i;
            if(i==preferred)continue;
            float x=(k&2)==0?p.x+21*s:p.x-21*s-width;
            float y=p.y+((k&1)==0?-36:18)*s;
            if(k>=4){
                x=p.x-width*.5f+((k&2)==0?0:width*.42f);
                y=p.y+((k&1)==0?-50:32)*s;
            }
            if(k>=8){
                x=(k&2)==0?p.x+25*s:p.x-width-25*s;
                y=p.y+((k&1)==0?-11:39)*s;
            }
            Rect r=new Rect(Mathf.Clamp(x,0,Screen.width-width),Mathf.Clamp(y,0,Screen.height-18*s),width,18*s);
            float penalty=0;
            for(int j=0;j<exclusions.Count;j++)if(exclusions[j].Overlaps(r))penalty+=3;
            for(int j=0;j<tags.Count;j++)if(tags[j].Overlaps(r))penalty++;
            if(penalty>=cost)continue;
            best=r;cost=penalty;corners[id]=k;
            if(cost==0)break;
        }
        return best;
    }
    // A separate, fixed-width time column survives long localized hints.
    string eventTitle,eventClock,eventHint;
    Notice bannerState;
    string bannerLang;
    int bannerFont;
    float bannerWidth,headingWidth;
    bool compactRow;
    void Banner(float s,Notice n){
        bool shortRow=compact.Value||Time.unscaledTime<alertCrowdedUntil;
        if(eventTitle==null||bannerLang!=language||bannerFont!=caption.fontSize||compactRow!=shortRow||
           n.Kind!=bannerState.Kind||n.Stage!=bannerState.Stage||n.Warn!=bannerState.Warn||n.Delay!=bannerState.Delay||
           n.Count!=bannerState.Count||n.Strip!=bannerState.Strip||n.Variant!=bannerState.Variant||
           n.Target!=bannerState.Target||n.Seconds!=bannerState.Seconds||n.Departures!=bannerState.Departures){
            bannerState=n;bannerLang=language;bannerFont=caption.fontSize;compactRow=shortRow;
            eventClock=n.Kind<0?"":Words.Timer(n.Seconds);
            var name=Words.Heading(words,n);
            if(eventClock.Length>0&&name.EndsWith(eventClock,StringComparison.Ordinal))name=name.Substring(0,name.Length-eventClock.Length).TrimEnd();
            eventTitle=Local(name);eventHint=FlightHint(n,Local(Words.Hint(words,n,guest)));
            if(shortRow)eventHint=eventTitle+"   /   "+eventHint;
            headingWidth=title.CalcSize(new GUIContent(eventTitle)).x;
            bannerWidth=caption.CalcSize(new GUIContent(eventHint)).x;
        }
        float w=Mathf.Min(Screen.width*.71f,Mathf.Max(Mathf.Max(444*s,shortRow?0:headingWidth+180*s),bannerWidth+(shortRow?112:34)*s));
        float x=(Screen.width-w)*.5f,h=(shortRow?33:61)*s;
        var ink=n.Warn?ClosedInk:Cyan;
        Fill(new Rect(x,10*s,w,h),PanelColor);
        Fill(new Rect(x,10*s,3*s,h),ink);
        if(!shortRow)Fit(new Rect(x+86*s,13*s,w-172*s,25*s),eventTitle,title);
        if(eventClock.Length>0){
            Fill(new Rect(x+w-83*s,14*s,75*s,24*s),new Color(.105f,.17f,.21f));
            GUI.color=n.Warn||n.Seconds<=10?Gold:Cyan;
            Fit(new Rect(x+w-83*s,14*s,75*s,24*s),eventClock,title);GUI.color=Color.white;
        }
        Fit(new Rect(x+12*s,(shortRow?13:40)*s,w-(shortRow?104:24)*s,26*s),eventHint,caption);
    }
 }
}
