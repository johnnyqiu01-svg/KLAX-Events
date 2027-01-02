using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    float sixStart,finishUntil,nextPairRead,lastFresh,peerRetry;
    int finishCode,finishKind,pairBits,adviceStrips,lastEnd;
    Action vipRelease;
    UnityEngine.Object[] pairObjects;
    readonly Behaviour[] mirrors=new Behaviour[2];
    readonly Dictionary<int,IncomingLandingIndicator> indicators=new Dictionary<int,IncomingLandingIndicator>();
    readonly Dictionary<int,Vector2> anchors=new Dictionary<int,Vector2>();

    readonly Dictionary<int,Vector2> drawn=new Dictionary<int,Vector2>();
    readonly HashSet<int> shownArrivals=new HashSet<int>();
    readonly Dictionary<int,float> notices=new Dictionary<int,float>();
    int alarmFlight,alarmFrame,controllerId;
    float claimUntil;
    bool NewAlert(int key,float seconds){
        float expiry;
        if(notices.TryGetValue(key,out expiry)&&Time.unscaledTime<expiry)return false;
        if(notices.Count>192)notices.Clear();
        notices[key]=Time.unscaledTime+seconds;
        return true;
    }
    void GoCall(int id,int reason){
        alarmFlight=id;alarmFrame=Time.frameCount;
        if(!guest||!FreshRadar||!NewAlert(id,3))return;
        var t=Array.Find(remote.Planes,a=>a.Id==id);
        if(t.Id!=0)History(AlertText(10+reason)+"  "+t.Call);
    }
    void NoticeChanges(Frame f){
        if(previousFrame==null)return;
        foreach(var t in f.Planes){
            if(t.Warning>=10)GoCall(t.Id,t.Warning-10);
            else if(t.Warning>0&&NewAlert(t.Id*31+t.Warning,6))
                History(AlertText(t.Warning)+"  "+t.Call);
        }
    }
    float sixTime;
    void InitSix(){
        ResetSeven();sixStart=statsStart=lastFresh=Time.realtimeSinceStartup;
        flushAt=sixStart+10;Journal.root=Path.Combine(BepInEx.Paths.BepInExRootPath,"KLAX");
        if(!guest){if(mode=="solo")shift=DateTime.UtcNow.Ticks;Record(Header());}
        else HideLocal();
    }
    void StopSix(){
        awaitingLogTag=false;leases.Clear();EndReport();FlushLog();
        for(int i=0;i<2;i++)if(mirrors[i]){Destroy(mirrors[i].gameObject);mirrors[i]=null;}
        mirrored=-1;skipPairVisual=false;
        parallelTest=null;protectedPlanes.Clear();pairCandidates.Clear();
        pairObjects=null;vipRelease=null;pairBits=adviceStrips=0;
        nextPairRead=finishUntil=peerRetry=0;lastEnd=finishCode=0;
        indicators.Clear();recent.Clear();notices.Clear();controllerId=0;shownArrivals.Clear();anchors.Clear();drawn.Clear();
        logQuestion=0;verboseUntil=0;ResetWindow();corners.Clear();plotted.Clear();eventTitle=null;toolsPage=false;frames=0;worstFrame=worstRadar=0;
    }
    void SixUpdate(){
        ReportTick();Sample();
        if(guest){
            if(awaitingLogTag&&remote!=null)CompleteLogTag(Room.SessionCode);
            LinkHealth();RequestDetails();
            if(FreshRadar){lastFresh=Time.realtimeSinceStartup;}
            else if(Time.realtimeSinceStartup-lastFresh>3.5f&&Time.realtimeSinceStartup>peerRetry&&!string.IsNullOrEmpty(Room.Peers))Reconnect();
        }
    }
    void Reconnect(){
        if(failed)return;
        peerRetry=Time.realtimeSinceStartup+7;
        SyncNote("resync requested");Record("reconnect");CloseLink();peers=null;networkError=false;RefreshLink();
    }
    void HideLocal(){
        if(!guest)return;
        var mgr=TakeoffTaskManager.Instance;
        if(mgr&&mgr.Aprons!=null)foreach(var a in mgr.Aprons)if(a&&a.takeoffTask&&a.takeoffTask.gameObject.activeSelf)a.takeoffTask.gameObject.SetActive(false);
        if(level.GuiRT&&!localHud){
            localHud=level.GuiRT.GetComponent<CanvasGroup>();
            if(!localHud)localHud=level.GuiRT.gameObject.AddComponent<CanvasGroup>();
            oldAlpha=localHud.alpha;oldRaycasts=localHud.blocksRaycasts;
        }
        if(localHud){localHud.alpha=0;localHud.blocksRaycasts=false;}
    }
    bool BeforeEntry(Aircraft a){
        if(a.direction!=Aircraft.Direction.Inbound||a.state==Aircraft.State.TouchedDown)return false;
        int id=a.GetInstanceID();
        if(shownArrivals.Contains(id))return false;
        var v=cam.WorldToViewportPoint(a.transform.position);
        if(v.x<0||v.y<0||v.x>1||v.y>1)return true;
        shownArrivals.Add(id);
        if(Detailed)Record("entry id="+id);
        return false;
    }
    static void TrackInbound(IncomingLandingIndicator __instance){
        var s=currentSector;
        if(!OurSector(s)||!__instance.aircraft)return;
        if(s.indicators.Count>128)s.indicators.Clear();
        s.indicators[__instance.aircraft.GetInstanceID()]=__instance;
    }
    void ArrivalCue(Track t,float s){
        var vp=cam.pixelRect;
        var p=new Vector2(Mathf.Clamp(vp.x+t.X*vp.width,vp.x+24*s,vp.xMax-24*s),Mathf.Clamp(Screen.height-vp.y-t.Y*vp.height,Screen.height-vp.yMax+24*s,Screen.height-vp.y-24*s));
        if(remote.Alert.Kind>=0&&Mathf.Abs(p.x-Screen.width*.5f)<245*s)p.y=Mathf.Max(94*s,p.y);
        Icon(p,26*s,1,new Color(.6f,.6f,.6f,.7f),45);Icon(p,19*s,1,Slate,45);
        Fit(Centered(p,23*s,15*s),t.Call??"",caption);
    }
    readonly Dictionary<int,float> startAngles=new Dictionary<int,float>(),drawnAngles=new Dictionary<int,float>();
    readonly Dictionary<int,int> drawnState=new Dictionary<int,int>();
    readonly List<int> staleKeys=new List<int>(192);
    float cadence=.1f;
    int batchFrame=-1;
    static bool CanBlend(int a,int b){
        return a==b&&a!=4&&a!=7 || (a==1&&b==2)||(a==2&&b==1)||(a==5&&b==3);
    }
    // Preserve the last displayed pose across a burst received in one poll.
    // Blend for about one host interval. Never project beyond a host endpoint.
    void Smooth(Frame f){
        if(drawn.Count>192){
            // Prune departed tracks without discarding live interpolation state.
            staleKeys.Clear();
            foreach(var id in drawn.Keys){bool live=false;foreach(var t in f.Planes)if(t.Id==id){live=true;break;}if(!live)staleKeys.Add(id);}
            foreach(var id in staleKeys){drawn.Remove(id);drawnState.Remove(id);drawnAngles.Remove(id);}
        }
        float now=Time.realtimeSinceStartup;
        bool blend=previousFrame!=null&&!f.Paused&&!previousFrame.Paused&&now-received<.55f;
        bool burst=blend&&batchFrame==Time.frameCount;
        if(!blend){
            samplePeriod=cadence=.1f;variation=0;
            drawn.Clear();drawnState.Clear();drawnAngles.Clear();
        }else{
            float span=f.Seconds-previousFrame.Seconds;
            int steps=Math.Max(1,f.Seq-previousFrame.Seq);
            float interval=span>0?span/steps:(now-received)/steps;
            if(interval>.045f&&interval<.23f)cadence=Mathf.Lerp(cadence,interval,.22f);
            if(!burst){
                float deviation=Mathf.Abs(now-received-(span>.01f?span:cadence*steps));
                variation=Mathf.Lerp(variation,Mathf.Min(.15f,deviation),.18f);
            }
            samplePeriod=Mathf.Clamp(cadence+Mathf.Min(.032f,variation*.68f),.075f,.15f);
        }
        anchors.Clear();startAngles.Clear();
        if(blend)foreach(var t in f.Planes){
            Vector2 p;int state;float angle;
            if(t.State==1)foreach(var prev in previousFrame.Planes){
                if(prev.Id!=t.Id||prev.State!=7)continue;
                var source=new Vector2(previousFrame.X+(prev.X-.5f)*2*previousFrame.HalfWidth,previousFrame.Y+(prev.Y-.5f)*2*previousFrame.HalfHeight);
                var dest=new Vector2(t.X,t.Y);
                anchors[t.Id]=dest+Vector2.ClampMagnitude(source-dest,1.2f);
                break;
            }
            if(!drawn.TryGetValue(t.Id,out p)||!drawnState.TryGetValue(t.Id,out state)||!CanBlend(state,t.State))continue;
            float jump=(p-new Vector2(t.X,t.Y)).sqrMagnitude;
            if(jump>4){SyncNote("position reset");continue;}
            anchors[t.Id]=p;
            if(drawnAngles.TryGetValue(t.Id,out angle))startAngles[t.Id]=angle;
        }
        batchFrame=Time.frameCount;sixTime=Time.unscaledTime;
    }
    float Fraction {get{return Mathf.Clamp01((Time.unscaledTime-sixTime)/samplePeriod);}}
    Vector2 Smoothed(Track t){
        var dest=new Vector2(t.X,t.Y);Vector2 origin;
        if(remote!=null&&!remote.Paused&&anchors.TryGetValue(t.Id,out origin))dest=Vector2.Lerp(origin,dest,Fraction);
        drawn[t.Id]=dest;drawnState[t.Id]=t.State;return dest;
    }
    float SmoothedAngle(Track t){
        float a;
        a=remote!=null&&!remote.Paused&&startAngles.TryGetValue(t.Id,out a)?Mathf.LerpAngle(a,t.Angle,Fraction):t.Angle;
        drawnAngles[t.Id]=a;return a;
    }
    bool BusySector(){
        var tasks=TakeoffTaskManager.Instance;
        return AircraftManager.Instance&&(AircraftManager.GetAircraft().Length>=10||
            tasks&&tasks.Aprons!=null&&tasks.Aprons.Count>0&&tasks.Aprons.All(a=>a&&a.isOccupied));
    }
    static bool CapacityEvent(Incident k){
        return k==Incident.Debris||k==Incident.Winds||k==Incident.Fog||k==Incident.Ocean||k==Incident.Inspection||k==Incident.Quake||
            k==Incident.Rush||k==Incident.Bank||k==Incident.Evening||k==Incident.Presidential||k==Incident.PresidentialOut;
    }
    void DepartureBank(float elapsed){
        if(elapsed<nextFlight||generated>=3+clock.Variant%2)return;
        nextFlight=elapsed+3;
        var mgr=TakeoffTaskManager.Instance;
        if(!mgr||mgr.Aprons==null||!CanAddTraffic()||AircraftManager.GetAircraft().Length>=11)return;
        // Never create a hanging job. Use a real, currently free bay only.
        // Interactable identifies the front of a queue, not the available capacity.
        // The manager assigns the first vacant bay and then advances the queue.
        if(mgr.Aprons.Count(a=>a&&!a.isOccupied&&!a.takeoffTask)<2)return;
        if(mgr.Aprons.Any(a=>a&&a.takeoffTask&&a.takeoffTask.isHanging))return;
        var task=mgr.CreateNewTakeoffTask();
        if(!task)return;
        generated++;nextFlight=elapsed+(adaptive.Value&&picture.Count>=6?22:14)+((generated+clock.Variant)%4)*2;
        Record("bank added="+generated);
    }
    void BeginSix(){
        finishUntil=0;vipRelease=null;
        if(clock.Current==Incident.Bank)nextFlight=5;
        Record("begin "+clock.Current+" duration="+clock.Duration+" variant="+clock.Variant);
    }
    void EndSix(){
        finishKind=(int)clock.Current;finishUntil=Time.unscaledTime+3.2f;
        bool pending=CapacityEvent(clock.Current)&&!changed&&clock.Current!=Incident.Presidential&&
            clock.Current!=Incident.Rush&&clock.Current!=Incident.Evening&&clock.Current!=Incident.Bank&&completedChecks<2;
        finishCode=manualEnd?2:pending?3:clock.Remaining>1&&phase<2&&priority==null&&
            (clock.Current==Incident.Wake||clock.Current==Incident.Medical||clock.Current==Incident.Fuel||clock.Current==Incident.Radio||clock.Current==Incident.Engine||clock.Current==Incident.Missed)?4:1;
        manualEnd=false;
        vipRelease=null;
        Record("end "+clock.Current+" code="+finishCode+" remaining="+clock.Remaining.ToString("F1")+" phase="+phase);
        History(EventText(finishKind,finishCode));
    }
    bool manualEnd;
    string EventText(int k,int c){
        return Local(Words.Heading(Words.Rows[Ui.Language],new Notice{Kind=k})).Replace("00:00","").Trim()+"  /  "+B(c==3?18:c==2?15:c==4?19:14);
    }
    int PairBits(bool force=false){
        if(upgraded!=null&&(force||Time.unscaledTime>=nextPairRead)){pairBits=upgraded();nextPairRead=Time.unscaledTime+.08f;}
        return pairBits;
    }
    void CaptureSix(Frame f){
        f.Advice=adviceStrips;f.Seconds=Stamp;f.Reporting=ReportPaused;
        f.EndKind=finishKind;f.EndCode=Time.unscaledTime<finishUntil?finishCode:0;
        f.Selecting=wasChoosing;
        if(!f.Selecting||pairObjects==null)return;
        ReadFocus(out f.PairFocus,out f.PairProgress);
    }
    void ReadFocus(out int focus,out float progress){
        focus=0;progress=0;
        if(pairObjects==null)return;
        foreach(var o in pairObjects)if(o){
            var t=o.GetType();
            var idx=t.GetField("_activeHandleIndex",Any);var timer=t.GetField("_upgradeTimer",Any);
            if(idx==null||timer==null)continue;
            int j=(int)idx.GetValue(o);
            if(j<0){
                // The native hover changes scale before a hold begins.
                var a=t.GetField("_handleStart",Any);var b=t.GetField("_handleEnd",Any);
                if(a!=null&&Hovered(a.GetValue(o) as SpriteRenderer))j=0;
                else if(b!=null&&Hovered(b.GetValue(o) as SpriteRenderer))j=1;
            }
            if(j<0||j>1)continue;
            int k=Array.IndexOf(strips,t.GetProperty("RunwayA",Any).GetValue(o,null) as Runway);
            if(k<0)continue;
            focus=1+(k/2)*2+j;progress=Mathf.Clamp01((float)timer.GetValue(o));return;
        }
    }
    // Let the installed Base Mod build its native geometry and hold-progress animation.
    // The replicas never receive Update, input or upgrade callbacks.
    bool skipPairVisual;
    int mirrored=-1;
    // A local preview may have run before the first authoritative snapshot.
    // Retire only that manager's own overlays, never the passive replicas.
    void SilenceLocalPairs(){
        try{
            var t=Type.GetType("MiniAirwaysBaseMod.ParallelApproachManager, MiniAirwaysBaseMod",false);
            if(t==null)return;
            var manager=t.GetProperty("Instance",Any).GetValue(null,null) as UnityEngine.Behaviour;
            if(!manager||manager.gameObject.scene!=gameObject.scene)return;
            if(manager.enabled){
                manager.enabled=false;
                undo.Add(delegate{if(manager)manager.enabled=true;});
            }
            t.GetMethod("CleanupIndicators",Any).Invoke(manager,null);
            var local=t.GetField("_upgradeables",Any).GetValue(manager) as System.Collections.IEnumerable;
            if(local==null)return;
            foreach(Component pair in local)if(pair&&pair.gameObject.activeSelf&&pair.gameObject!=manager.gameObject){
                var go=pair.gameObject;go.SetActive(false);
                undo.Add(delegate{if(go)go.SetActive(true);});
            }
        }catch(Exception ex){Logger.LogWarning("Local parallel overlay "+ex.GetType().Name);}
    }
    void MirrorPairs(Frame f){
        int code=f.Pairs+(f.Selecting?4:0);
        if(skipPairVisual||!guest||!f.Selecting&&mirrored==code)return;
        try{
            var type=Type.GetType("MiniAirwaysBaseMod.RunwayParallelUpgradeable, MiniAirwaysBaseMod",false);
            if(type==null){skipPairVisual=true;return;}
            for(int i=0;i<2;i++){
                if(!mirrors[i]){
                    var obj=new GameObject("KLAX pair display");
                    obj.transform.SetParent(transform,false);
                    var v=mirrors[i]=(Behaviour)obj.AddComponent(type);v.enabled=false;
                    type.GetMethod("Initialize",Any).Invoke(v,new object[]{strips[2*i],strips[2*i+1]});
                }
                int state=(f.Pairs&(1<<i))!=0?2:f.Selecting?1:0;
                var prop=type.GetProperty("UpgradeState",Any);
                prop.SetValue(mirrors[i],Enum.ToObject(prop.PropertyType,state),null);
                int handle=f.PairFocus-1-i*2;
                if(handle<0||handle>1)handle=-1;
                type.GetMethod("ApplyVisualState",Any).Invoke(mirrors[i],new object[]{handle<0?0f:f.PairProgress,handle});
            }
            mirrored=code;
        }catch(Exception ex){
            skipPairVisual=true;
            for(int i=0;i<2;i++)if(mirrors[i])mirrors[i].gameObject.SetActive(false);
            Logger.LogWarning("Parallel indicator fallback "+ex.GetType().Name);
        }
    }
    // A pair upgrade alone is never evidence of active protection. Ask the
    // installed manager about the actual arriving aircraft, including rollout.
    Func<Aircraft,Aircraft,bool> parallelTest;
    readonly List<Aircraft> pairCandidates=new List<Aircraft>(12);
    readonly Dictionary<int,byte> protectedPlanes=new Dictionary<int,byte>();
    static readonly Color PairInk=new Color(.32f,.92f,.72f);
    bool PairSelection {get{return guest?FreshRadar&&remote.Selecting:wasChoosing;}}
    static bool Hovered(SpriteRenderer r){return r&&r.gameObject.activeInHierarchy&&r.transform.localScale.x>.32f;}
    void TrackPairs(List<Aircraft> all){
        protectedPlanes.Clear();pairCandidates.Clear();
        if(parallelTest==null||pairBits==0)return;
        foreach(var a in all){
            if(!a||(a.state!=Aircraft.State.Landing&&a.state!=Aircraft.State.TouchedDown)||!a.LandingRunway)continue;
            int i=Array.IndexOf(strips,a.LandingRunway);
            if(i<0||(pairBits&(1<<(i/2)))==0)continue;
            foreach(var b in pairCandidates){
                if(b.LandingRunway!=strips[i^1]||!parallelTest(a,b))continue;
                protectedPlanes[a.GetInstanceID()]=(byte)(1+i);
                protectedPlanes[b.GetInstanceID()]=(byte)(1+(i^1));
            }
            pairCandidates.Add(a);
        }
    }
    void PairLabels(float s){
        int mask=guest?remote.Pairs:PairBits();
        int focus;float progress;
        if(guest){focus=remote.PairFocus;progress=remote.PairProgress;}
        else ReadFocus(out focus,out progress);
        for(int i=0;i<4;i++){
            if((mask&(1<<(i/2)))!=0)continue;
            int j=(i/2)*4+(i%2);
            var center=(EndPoint(j,false)+EndPoint(j+2,false))*.5f;
            bool hot=focus==i+1;
            var box=Centered(center-AlongEnd(j)*s*57,76*s,19*s);
            Fill(box,PanelColor);GUI.color=hot?PairInk:Color.white;
            Fit(box,EndName(j)+" / "+EndName(j+2),caption);GUI.color=Color.white;
            if(hot&&progress>0)Fill(new Rect(box.x,box.yMax-2*s,box.width*progress,2*s),PairInk);
        }
    }
    // Keep the native mint connecting line on the host. Mirror it behind
    // the moving guest symbols, using the same interpolated positions.
    // A dozen samples along the host's current landing path suffice for
    // the white direction arrows. Omit missing paths instead of guessing.
    static short[] FinalPath(Aircraft a){
        var points=cachedPath==null?null:cachedPath.GetValue(a) as List<Vector3>;
        if(points==null||points.Count<2)return null;
        Vector2 origin=a.transform.position;float best=1;int at=-1;
        for(int k=0;k<points.Count;k++){
            float d=((Vector2)points[k]-origin).sqrMagnitude;
            if(d<best){best=d;at=k;}
        }
        if(at<0||at>=points.Count-1)return null;
        int count=Math.Min(12,points.Count-at-1);
        var xy=new short[count*2];
        for(int i=0;i<count;i++){
            var p=points[at+(i+1)*(points.Count-at-1)/count];
            if(!(Mathf.Abs(p.x)<=128&&Mathf.Abs(p.y)<=128))return null;
            xy[2*i]=(short)Mathf.RoundToInt(p.x*100);xy[2*i+1]=(short)Mathf.RoundToInt(p.y*100);
        }
        return xy;
    }
    void FinalArrows(Track t,float s){
        if(t.FinalPath==null)return;
        var p=Plot(t);float gap=Mathf.Max(11*s,.50f*PixelsPerUnit),next=24*s;
        for(int i=0;i<t.FinalPath.Length;i+=2){
            var q=ScreenPoint(new Vector2(t.FinalPath[i]*.01f,t.FinalPath[i+1]*.01f));
            var delta=q-p;float d=delta.magnitude;
            if(d>Screen.width*.35f)return;
            while(next<d){
                Icon(p+delta*(next/d),8*s,5,new Color(1,1,1,.88f*Mathf.Clamp01((clickEnd-Time.realtimeSinceStartup)*5)),Bearing(delta));next+=gap;
            }
            next-=d;p=q;
        }
    }
    void GuestPairs(float s){
        if(!FreshRadar)return;
        var planes=remote.Planes;
        for(int i=0;i<planes.Length;i++){
            var a=planes[i];int strip=a.ProtectedStrip;
            if(a.Id==PreviewTarget&&!ShowingRoute(a.Id))FinalArrows(a,s);
            if(strip==0||strip%2==0)continue;
            var p=Plot(a);
            foreach(var b in planes)if(b.ProtectedStrip==strip+1&&(p-Plot(b)).sqrMagnitude<9*PixelsPerUnit*PixelsPerUnit)
                Stroke(p,Plot(b),Mathf.Clamp(.03f*PixelsPerUnit,Mathf.Max(1.5f,1.8f*s),2.8f*s),new Color(.32f,.92f,.72f,.78f));
        }
    }
    void HostPairs(float s){
        if(protectedPlanes.Count==0)return;
        foreach(var a in pairCandidates)if(a&&protectedPlanes.ContainsKey(a.GetInstanceID()))
            ParallelMark(ScreenPoint(a.transform.position),s,a.state==Aircraft.State.TouchedDown);
    }
    // A small pair of bars stays readable even when the line is covered
    // by the two aircraft on close, adjacent finals. Leave alarms visible.
    void ParallelMark(Vector2 p,float s,bool rolled){
        var at=p+new Vector2(-1,-1)*(rolled?10:16)*s;
        Fill(Centered(at,11*s,12*s),PanelColor);
        for(int i=-1;i<=1;i+=2)Fill(Centered(at+Vector2.right*(i*2.5f*s),Mathf.Max(2f,2.2f*s),8*s),PairInk);
    }
    void DrawSix(float s){
        if(guest&&!Connected){
            float x=Screen.width*.5f,y=Screen.height-48*s;
            Fill(new Rect(x-105*s,y-4*s,210*s,8*s),Slate);return;
        }
        string line=null;
        if(ReportPaused)line=B(0)+"  /  "+Ui.T("Paused");
        else if(guest&&Time.realtimeSinceStartup-received>.36f)line=B(17)+"   "+(int)((Time.realtimeSinceStartup-received)*1000)+" ms";
        else if(guest&&Time.realtimeSinceStartup<recoveredUntil)line=B(17)+"  ✓";
        else if(guest&&remote.EndCode!=0)line=EventText(remote.EndKind,remote.EndCode);
        else if(!guest&&Time.unscaledTime<finishUntil)line=EventText(finishKind,finishCode);
        if(line!=null){
            var r=Centered(new Vector2(Screen.width/2,(weatherPhase!=0?131:106)*s),Mathf.Min(408*s,Screen.width*.77f),23*s);
            Fill(r,PanelColor);Fit(r,line,caption);
        }
    }
 }
}
