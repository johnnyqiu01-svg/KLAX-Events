using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace KLAX {
 [BepInPlugin("local.klax.events","KLAX Events","1.6.2.8")]
 public sealed class Plugin : BaseUnityPlugin {
    void Awake(){
        Sector.Logger=Logger; Sector.Configure(Config);
        Sector.exitAlerts=Config.Bind("Alerts","LowDeparture",true,"Show a brief reminder for a low departure nearing its exit in Realistic mode.").Value;
        Sector.firstMin=Config.Bind("Events","FirstMin",45,"Minimum seconds of active play before the first event (5 to 3600).").Value;
        Sector.firstMax=Config.Bind("Events","FirstMax",75,"Maximum seconds of active play before the first event.").Value;
        Sector.restMin=Config.Bind("Events","BreakMin",60,"Minimum seconds of active play after an event ends (5 to 3600).").Value;
        Sector.restMax=Config.Bind("Events","BreakMax",150,"Maximum seconds of active play after an event ends.").Value;
        Sector.startSize=Mathf.Clamp(Config.Bind("Airspace","Start",9f,"Starting camera size from 7.5 to 14.").Value,7.5f,14f);
        Sector.requestedMax=Mathf.Clamp(Config.Bind("Airspace","Maximum",14f,"Maximum camera size from 11.5 to 14.").Value,11.5f,14f);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded+=Sector.Load;
        Logger.LogInfo("KLAX ready. Waiting for the extended KLAX map.");
    }
 }
 public sealed partial class Sector : MonoBehaviour {
    internal static BepInEx.Logging.ManualLogSource Logger;
    internal static float startSize, requestedMax;
    internal static bool exitAlerts;
    internal static int firstMin,firstMax,restMin,restMax;
    internal static void Load(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode){
        if(scene.name!="CreatorPlayer")ReleaseSymbols();
        Room.OnScene(scene.name);
        var target=FindObjectOfType<Level03Manager>();
        if(target && !target.GetComponent<Sector>()){
            if(Tracing)TraceInfo("Custom map scene ready.");
            target.gameObject.AddComponent<Sector>();
        }
    }
    Level03Manager level;
    Camera cam;
    Runway[] strips;
    Dispatch clock;
    readonly List<Action> undo=new List<Action>();
    readonly HashSet<Aircraft> inside=new HashSet<Aircraft>();
    bool changed;
    int inspect;
    Vector2 zone;
    float radius, nextFlight, intro, cameraLimit;
    int generated;
    bool failed,fullView;
    Func<bool> choosingPair;
    Func<int> upgraded;
    bool wasChoosing;
    string detail;
    static readonly Vector2[] location={
        new Vector2(-.285f,.8836f),new Vector2(-.2475f,.4042f),
        new Vector2(.5925f,-.3948f),new Vector2(.6375f,-.8836f)
    };
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    void Awake(){useGUILayout=false;}
    void OnDisable(){ ResetScene(); }
    void ResetScene(){
        ReleasePace();lastPosition.Clear();converging.Clear();measuredAt=0;
        RestoreFrameBudget();
        StopSix();
        lowExit=null;nextExitCheck=0;
        if(controls)Destroy(controls.gameObject);
        controls=null;
        StopStation();points=0;
        Restore(); ShutdownFive();
        level=null; strips=null; clock=null; cam=null; failed=fullView=false;
        choosingPair=null;upgraded=null;wasChoosing=false;
    }
    // Match all four centers and the expanded background. Never run on stock airports.
    void Attach(){
        if(!level.BGImage || !level.BGImage.sprite || Runway.Runways==null || Runway.Runways.Count!=4) return;
        var ordered=Runway.Runways.Where(r=>r).OrderByDescending(r=>r.transform.position.y).ToArray();
        if(ordered.Length!=4) return;
        for(int i=0;i<4;i++)
            if(Vector2.Distance(ordered[i].transform.position,location[i])>.015f) return;
        cam=Camera.main;
        if(!cam || !cam.orthographic) return;
        var bounds=level.BGImage.bounds;
        float fit=Mathf.Min(bounds.extents.x/cam.aspect,bounds.extents.y);
        if(Tracing)TraceInfo("KLAX matched. Background "+bounds.size+" camera "+cam.orthographicSize+" fit "+fit);
        if(fit<11.45f){ failed=true; Logger.LogWarning("Expanded background required."); return; }
        strips=ordered;
        cameraLimit=Mathf.Min(requestedMax,fit-.02f);
        level.maximumCameraOrthographicSize=cameraLimit;
        level.MaximumCameraSizeByInbound=cameraLimit;
        level.initialCameraOrthographicSize=Mathf.Min(startSize,cameraLimit);
        cam.orthographicSize=Mathf.Max(cam.orthographicSize,level.initialCameraOrthographicSize);
        if(Tracing)TraceInfo("Camera "+cam.orthographicSize+" to "+cameraLimit);
        foreach(var r in strips) if(Tracing)TraceInfo("Runway "+r.nominalHeading+r.LeftRright+" at "+r.transform.position+" starts "+r.PILSStart.position+" / "+r.TakeoffStart.transform.position);
        StartStation();InitFive();InitSix();
        LimitCatchUp();AdjustPace();
        StartCoroutine(WarmRadar());
        if(guest)return;
        clock=new Dispatch(Environment.TickCount,firstMin,firstMax,restMin,restMax);
        if(Tracing)TraceInfo("First event in "+clock.Remaining+" seconds of active play.");
        intro=12;
        try { LinkPairs(); } catch(Exception e){ Logger.LogWarning("Parallel approach service unavailable: "+e); }
    }
    // This build of the MOD branch does not read parallelIds. Register the pairs
    // using its bundled Base Mod for this scene only.
    void LinkPairs(){
        var asm=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>a.GetName().Name=="MiniAirwaysBaseMod");
        if(asm==null) return;
        var manager=asm.GetType("MiniAirwaysBaseMod.ParallelApproachManager",true);
        var spec=asm.GetType("MiniAirwaysBaseMod.ParallelRunwayPairSpec",true);
        var instance=manager.GetProperty("Instance",Any);
        var service=instance.GetValue(null,null) as Component;
        if(!service) {
            service=level.gameObject.AddComponent(manager);
            instance.SetValue(null,service,null);
        }
        var pairs=Array.CreateInstance(spec,2);
        for(int i=0;i<2;i++){
            var a=strips[i*2];var b=strips[i*2+1];
            pairs.SetValue(Activator.CreateInstance(spec,Any,null,new object[]{a.nominalHeading,a.LeftRright,b.nominalHeading,b.LeftRright},null),i);
        }
        manager.GetMethod("InitializePairs",Any).Invoke(service,new object[]{"KLAX",pairs});
        if(Tracing)TraceInfo("Parallel pairs "+manager.GetProperty("PairCount",Any).GetValue(service,null));
        var getter=manager.GetProperty("IsSelecting",Any).GetGetMethod(true);
        choosingPair=(Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>),getter.IsStatic?null:service,getter);
        // Observe the two installed runway pairs. No guest-side upgrade is applied.
        var type=asm.GetType("MiniAirwaysBaseMod.RunwayParallelUpgradeable");
        if(type==null)return;
        var runway=type.GetProperty("RunwayA",Any);
        var state=type.GetProperty("UpgradeState",Any);
        if(runway==null||state==null)return;
        var installed=FindObjectsOfType(type);pairObjects=installed;
        var test=manager.GetMethod("AreInParallelApproach",Any);
        if(test!=null&&test.IsStatic)parallelTest=(Func<Aircraft,Aircraft,bool>)Delegate.CreateDelegate(typeof(Func<Aircraft,Aircraft,bool>),test);
        upgraded=delegate{
            int mask=0;
            foreach(var pair in installed)if(pair&&Convert.ToInt32(state.GetValue(pair,null))==2){
                int i=Array.IndexOf(strips,runway.GetValue(pair,null) as Runway);
                if(i>=0&&i<4)mask|=1<<(i/2);
            }
            return mask;
        };
    }
    void CheckPairClock(){
        if(choosingPair==null)return;
        bool selecting=choosingPair();
        bool finished=wasChoosing && !selecting;
        wasChoosing=selecting;
        // The MOD branch stops the clock for runway selection, but the custom
        // scene lacks the campaign callback that resumes after that choice.
        if(ReportPaused||!finished || Time.timeScale>0 || level.ShowingPauseMenu || level.ShowingOptions)return;
        var tm=TimeManager.Instance;
        if(!tm || tm.Paused || !tm.Focusd || tm.IsManualTimeControlBlocked())return;
        if(!UpgradeManager.Instance || !UpgradeManager.Instance.UpgradeComplete || UpgradeManager.Instance.HasShowingUpgradePanel)return;
        tm.Resume(false);
        if(Tracing)TraceInfo("Parallel selection finished, restored clock "+Time.timeScale);
    }
    void Update(){
        try{
            var current=LevelManager.Instance as Level03Manager;
            if(!current || current!=level){
                if(guest || clock!=null || failed || level) ResetScene();
                level=current;
            }
            if(!level || failed || !level.isActiveAndEnabled) return;
            if(clock!=null && !(GameOverManager.Instance && GameOverManager.Instance.GameOverFlag))CheckPairClock();
            if(GameOverManager.Instance && GameOverManager.Instance.GameOverFlag) {
                ReleasePace();StopSix();Room.EndShift(); ShowFinal(); CloseLink(); Restore(); RestoreWind(); failed=true; if(guest)Room.CloseRoom(); return;
            }
            if(clock==null && !guest) { Attach(); return; }
            // A tween may run before Update. Cap the outgoing radar view too.
            ClampView();
            ReadWeather();
            if(guest||mode=="host")StationUpdate();
            SixUpdate();
            if(ReportPaused)return;
            FiveUpdate();
            if(guest)return;
            if(level.ShowingPauseMenu || level.ShowingOptions)return;
            if(!Room.Visible && Input.GetKeyDown(KeyCode.F8)) Expand();
            if(Time.deltaTime<=0 || !AircraftManager.Instance)return;
            if(level.state!=Level03Manager.State.S8NormalGameplay)return;
            // Track the MOD branch clock, including its 3x and 5x settings.
            float seconds=Time.deltaTime/Mathf.Max(.01f,Constants.NormalSpeedTimeScale);
            CheckExitAltitude(seconds);
            intro-=Time.unscaledDeltaTime;
            if(AdvanceClock(seconds)){
                if(clock.Active) Finish();
                else if(NextEvent()) StartIncident();
            }
            if(clock.Active) Tick();
        }catch(Exception error){
            Logger.LogError(error);
            ReleasePace();StopSix();CloseLink();Restore();failed=true;if(guest)Room.CloseRoom();
        }
    }
    // The stock airspace card also raises the inbound growth ceiling.
    // Clamp after its tween so repeated upgrades cannot expose the map edge.
    void LateUpdate(){ClampView();UpdateControls();ClipDepartures();if(ReportPaused&&!guest)PauseReports();}
    void ClampView(){
        if(failed||clock==null||guest||!level||!cam||cameraLimit<=0)return;
        if(level.MaximumCameraSizeByInbound>cameraLimit)level.MaximumCameraSizeByInbound=cameraLimit;
        if((fullView || cam.orthographicSize>=cameraLimit-.0001f) && cam.orthographicSize!=cameraLimit)
            cam.orthographicSize=cameraLimit;
    }
    void Expand(){
        fullView=true;
        cam.orthographicSize=cameraLimit;
        if(Tracing)TraceInfo("Expanded camera "+cam.orthographicSize);
    }
    void Change(Runway r,bool landStart,bool landEnd,bool takeStart,bool takeEnd){
        if(Logging)Record("restriction "+clock.Current+" strip="+Array.IndexOf(strips,r)+" land="+(landStart?"1":"0")+(landEnd?"1":"0")+" takeoff="+(takeStart?"1":"0")+(takeEnd?"1":"0"));
        bool ls=r.DisablePILSStart,le=r.DisablePILSEnd,ts=r.DisableTakeoffStart,te=r.DisableTakeoffEnd;
        undo.Add(delegate{
            if(!r)return;
            if(Logging)Record("restore strip="+Array.IndexOf(strips,r));
            if(landStart)r.DisablePILSStart=ls;
            if(landEnd)r.DisablePILSEnd=le;
            if(takeStart)r.DisableTakeoffStart=ts;
            if(takeEnd)r.DisableTakeoffEnd=te;
        });
        r.DisablePILSStart|=landStart;r.DisablePILSEnd|=landEnd;
        r.DisableTakeoffStart|=takeStart;r.DisableTakeoffEnd|=takeEnd;
    }
    void Restore(){
        for(int i=undo.Count-1;i>=0;i--){
            try{undo[i]();}catch(Exception e){Logger.LogWarning("Event cleanup "+e.GetType().Name);}
        }
        vipRelease=null;safeActivated=false;refusedEnd=-1;
        ResetExtra();
        undo.Clear(); inside.Clear(); radius=0;entered.Clear();hazardWarning=changed=false;generated=0;nextFlight=0;
    }
    void Finish(){
        EndSix();
        if(Tracing)TraceInfo("End "+clock.Current+" flights "+generated);
        Restore();clock.End();ScheduleBreak();SyncWind(false);
        if(Tracing)TraceInfo("Next event in "+clock.Remaining+" seconds of active play.");
    }
    // MiniRealisticAirways can independently reject an eastbound departure.
    // Apply a temporary offset to the live windsock while preserving natural drift.
    object windSock;
    FieldInfo bearing;
    float offset;
    void AlignWind(){
        if(windSock==null || bearing==null)return;
        float actual=(float)bearing.GetValue(windSock);
        float direction=clock.Current==Incident.Ocean?7f:74f+4*clock.Variant;
        if(offset!=0 && Mathf.Abs(Mathf.DeltaAngle(actual,direction))<(clock.Current==Incident.Ocean?1:30))return;
        offset+=Mathf.DeltaAngle(actual,direction);
        bearing.SetValue(windSock,direction);
    }
    void BeginWind(){
        SyncWind(true);
        var real=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>a.GetType("MiniRealisticAirways.Plugin")!=null);
        if(real==null)return;
        var sock=real.GetType("MiniRealisticAirways.Plugin").GetField("windsock_",Any);
        var disabled=real.GetType("MiniRealisticAirways.Settings").GetField("DISABLE_WIND",Any);
        if(sock==null || disabled==null || (bool)disabled.GetValue(null))return;
        windSock=sock.GetValue(null);
        if(windSock==null)return;
        bearing=windSock.GetType().GetField("windDirection_",Any);
        if(bearing==null || bearing.FieldType!=typeof(float)){windSock=null;return;}
        offset=0;
        undo.Add(delegate{
            float value=Mathf.Repeat((float)bearing.GetValue(windSock)-offset,360);
            bearing.SetValue(windSock,value);
            windSock=null;bearing=null;offset=0;
            if(Tracing)TraceInfo("Restored wind "+value);
        });
        AlignWind();
        if(Tracing)TraceInfo("Wind aligned for "+clock.Current+".");
    }
    static readonly string[] StripNames={"24R / 06L","24L / 06R","25R / 07L","25L / 07R"};
    bool Busy(Runway r){
        foreach(var a in AircraftManager.GetAircraft()){
            if(!a)continue;
            if((a.state==Aircraft.State.Landing||a.state==Aircraft.State.TouchedDown)&&a.LandingRunway){
                if(a.LandingRunway==r)return true;
                continue;
            }
            if((a.state==Aircraft.State.ReadyToTakeOff||a.state==Aircraft.State.LineUp||
                a.state==Aircraft.State.TakingOff)&&a.takeOffRunway){
                if(a.takeOffRunway==r)return true;
                continue;
            }
            if(Vector2.Distance(a.transform.position,r.transform.position)<1.5f)return true;
        }
        return false;
    }
    void StartIncident(){
        BeginSix();intro=0;safeActivated=false;
        if(Moving(clock.Current)&&!SafeMoving(clock.Current,9)){Record("moving entry deferred");Finish();return;}
        if((int)clock.Current>=16){StartSpecial();return;}
        if((int)clock.Current>=6){BeginExtra();return;}
        switch(clock.Current){
            case Incident.Winds: detail="Prepare for ocean-side approaches";break;
            case Incident.Fog: detail="Fog bank inbound   /   Plan inner arrivals";break;
            case Incident.Presidential: if(!Busy(strips[0]))StartFormation();else {Record("deferred Presidential runway occupied");Finish();return;}break;
            case Incident.Wildfire:
                zone=fireSites[clock.Variant];radius=1.05f;
                for(int i=1;i<4&&!CorridorClear(zone,1.9f,7);i++)zone=fireSites[(clock.Variant+i)%4];
                if(!practice&&!CorridorClear(zone,1.9f,7)){Finish();return;}
                detail="Keep clear of fire   /   Recover the tankers";break;
            case Incident.Inspection:
                inspect=clock.Runway;
                for(int i=0;i<4;i++){
                    int index=(clock.Runway+i)%4;
                    if(!Busy(strips[index])){inspect=index;break;}
                }
                detail="Clear "+StripNames[inspect]+" for inspection";break;
            default:detail="Up to four Pacific arrivals   /   Space approaches";break;
        }
        if(Tracing)TraceInfo("Begin "+clock.Current+" for "+clock.Duration+"s. "+detail+" variant="+clock.Variant);
    }
    static readonly Vector2[] fireSites={new Vector2(-7.3f,4.65f),new Vector2(-5.4f,4.72f),
        new Vector2(-9.25f,4.88f),new Vector2(-3.28f,5.7f)};
    static readonly float[] rushLanes={1.3f,-4.3f,4.1f,-1.5f};
    void Capacity(float elapsed){
        if(changed)return;
        if(elapsed<10){
            string cue=clock.Current==Incident.Winds?"Eastbound only":clock.Current==Incident.Fog?"Inner arrivals only":"Close "+StripNames[inspect];
            detail=cue+" in "+Mathf.CeilToInt(10-elapsed)+" s";return;
        }
        if((clock.Current==Incident.Winds || clock.Current==Incident.Fog) &&
           strips.Where((r,i)=>clock.Current==Incident.Winds||i==0||i==3).Any(Busy)){
            if(clock.Remaining<25)Finish();return;
        }
        if(clock.Current==Incident.Inspection && Busy(strips[inspect])){
            detail="Waiting for "+StripNames[inspect]+" to clear";
            if(clock.Remaining<15){if(Tracing)TraceInfo("Inspection deferred for traffic");Finish();}
            return;
        }
        changed=true;
        switch(clock.Current){
            case Incident.Winds:
                try{BeginWind();}catch(Exception e){Logger.LogWarning("Wind integration unavailable: "+e.Message);}
                foreach(var r in strips){
                    bool landEast=r.PILSStart.position.x>r.PILSEnd.position.x;
                    bool takeEast=r.TakeoffStart.transform.position.x>r.TakeoffEnd.transform.position.x;
                    Change(r,landEast,!landEast,takeEast,!takeEast);
                }
                detail="Eastbound only   /   Use the ocean end";break;
            case Incident.Fog:
                Change(strips[0],true,true,false,false);
                Change(strips[3],true,true,false,false);
                detail="Inner arrivals only   /   24L and 25R";break;
            case Incident.Inspection:
                Change(strips[inspect],true,true,true,true);
                detail=StripNames[inspect]+" closed for inspection";break;
        }
        if(Tracing)TraceInfo("Restriction active "+detail);
    }
    Aircraft Spawn(int side,float y,string call){
        var mgr=AircraftManager.Instance;
        var pos=new Vector3(cam.transform.position.x+side*(cam.orthographicSize*cam.aspect-.48f),y,0);
        var target=new Vector3(0,y*.18f,0);
        var traffic=AircraftManager.GetAircraft();
        if(Crowded()||traffic.Length>=(adaptive.Value?9:10)||storm.Length!=0||!EntryRoom(pos,target,traffic))return null;
        float heading=Aircraft.GetHeading(pos,target,false);
        if(mgr.NextGenVIPAircraftCount==mgr.AircraftGenCount+1||mgr.NextGenEMAircraftCount==mgr.AircraftGenCount+1)return null;
        Aircraft plane=mgr.CreateInboundAircraft(pos,heading);
        if(!plane)return null;
        if(call!=null && !plane.isVIP && !plane.isEmergency){
            plane.callsign=call;
            StartCoroutine(Identify(plane,call));
        }
        generated++;
        if(Tracing)TraceInfo("Added "+plane.callsign+" at "+pos+" heading "+heading);
        return plane;
    }
    System.Collections.IEnumerator Identify(Aircraft plane,string call){
        yield return null;
        if(!plane || !plane.callsignText)yield break;
        plane.callsign=call;
        plane.ShowCallSign(true);
        if(Tracing)TraceInfo("Identified "+plane.callsign);
    }
    void Tick(){
        float elapsed=clock.Duration-clock.Remaining;
        if((int)clock.Current>=16){SpecialTick(elapsed);return;}
        if((int)clock.Current>=6){Extra(elapsed);return;}
        switch(clock.Current){
            case Incident.Presidential: Formation(elapsed);return;
            case Incident.Winds:
            case Incident.Fog:
            case Incident.Inspection:
                Capacity(elapsed);
                if(clock.Current==Incident.Winds && changed && elapsed>=nextFlight){nextFlight=elapsed+1;AlignWind();}
                return;
            case Incident.Rush:
                if(generated<4 && elapsed>=nextFlight){
                    float y=rushLanes[(generated+clock.Variant)%4];
                    nextFlight=elapsed+(Spawn(-1,y,null)?(adaptive.Value&&picture.Count>=6?25:18):5);
                }
                detail="Pacific arrivals   /   "+generated+" of 4";
                if(generated<4 && nextFlight<clock.Duration)detail+="   /   Next check in "+Mathf.CeilToInt(nextFlight-elapsed)+" s";
                return;
            case Incident.Wildfire:
                radius=1.05f+.60f*Mathf.Clamp01(elapsed/26f)*Mathf.Clamp01(clock.Remaining/18f);
                if(generated<2 && elapsed>=nextFlight)
                    nextFlight=elapsed+(Spawn(generated==0?-1:1,generated==0?-7.1f:-2.4f,"FIR10"+(generated+1))?28:3);
                detail=(elapsed<26?"Fire spreading":clock.Remaining<18?"Fire contained":"Avoid fire zone")+"   /   Tankers "+generated+" of 2";
                CheckAirspace(elapsed,false);return;
        }
    }
 }
}
