using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    int category,rejections,previewFocus,lastSnap=-1;
    float expireFocus;
    Pending sentOrder;
    void ResetSeven(){
        ResetCandidate();category=rejections=previewFocus=0;lastSnap=-1;expireFocus=0;
        nextStorm=0;storm=new byte[0];bridgeFailed=false;shades.Clear();
    }
    static void PrepareSeven(Harmony h){
        WatchForecast(h);
        foreach(string name in new[]{"RunwayClose","BadWeather","EngineOut","LowFuelArrival"})
            Monitor(h,Real(name),"Trigger","NativeAllowed",false);
        Monitor(h,typeof(AircraftManager),"HasSameColorShapeOutboundAircraft","PinExit",true);
        var pairManager=Type.GetType("MiniAirwaysBaseMod.ParallelApproachManager, MiniAirwaysBaseMod",false);
        if(pairManager!=null){
            pairLines=pairManager.GetField("_activePairLines",Any);
            if(pairLines!=null)Monitor(h,pairManager,"UpdateOrCreatePairLine","PairSpan",true);
        }
        try{h.Patch(AccessTools.Method(typeof(TakeoffTask),"OnPointUp"),transpiler:new HarmonyMethod(typeof(Sector),"TakeoffFilter"));}
        catch(Exception e){Logger.LogWarning("Native takeoff check retained "+e.Message);}
        try{h.Patch(AccessTools.Method(typeof(Aircraft),"OnPointUp",new[]{typeof(bool)}),prefix:new HarmonyMethod(typeof(Sector),"CheckTurn"));}
        catch(Exception e){Logger.LogWarning("Native vector check retained "+e.Message);}
    }
    // Only random triggers are gated. Direct calls and the original restoration
    // path remain available, and unrelated maps retain their default rules.
    static bool NativeAllowed(MethodBase __originalMethod){
        var s=currentSector;
        if(!s||!s.isActiveAndEnabled||s.strips==null||s.failed||s.level!=LevelManager.Instance)return true;
        if(s.guest)return false;
        if(s.clock==null||!s.clock.Active)return true;
        var k=s.clock.Current;
        switch(__originalMethod.DeclaringType.Name){
            case "BadWeather":case "RunwayClose":
                return !CapacityEvent(k)&&!Urgent(k)&&k!=Incident.Wake&&k!=Incident.Birds&&k!=Incident.Wildfire;
            default:return !Urgent(k)&&!CapacityEvent(k);
        }
    }
    static bool Urgent(Incident k){
        return k==Incident.Medical||k==Incident.Engine||k==Incident.Fuel||k==Incident.Missed||k==Incident.Radio;
    }
    // Keep native rotation of genuinely unused gates. Count queued and rolling flights as users.
    static void PinExit(ColorCode.Option __0,ShapeCode.Option __1,ref bool __result){
        var s=currentSector;
        if(__result||!OurSector(s))return;
        foreach(var a in AircraftManager.GetAircraft())
            if(a&&a.direction==Aircraft.Direction.Outbound&&a.colorCode==__0&&a.shapeCode==__1&&
                (a.state==Aircraft.State.TakingOff||a.state==Aircraft.State.LineUp||!a.OnTheGround)){__result=true;return;}
        var mgr=TakeoffTaskManager.Instance;
        if(!mgr||mgr.Aprons==null)return;
        foreach(var slot in mgr.Aprons){
            var t=slot?slot.takeoffTask:null;
            if(t&&t.colorCode==__0&&t.shapeCode==__1){__result=true;return;}
        }
    }
    const float DeparturePreview=4.5f;
    bool NearDeparture(Vector2 at){
        for(int i=0;i<strips.Length;i++)
            if(strips[i]&&(at-(Vector2)strips[i].transform.position).sqrMagnitude<25)return true;
        return false;
    }
    // Only shorten the visible guide near takeoff. Do not edit flight vectors,
    // PathCache, the pilot's drag target, approach tracks or waypoint links.
    void ClipDepartures(){
        if(guest||failed||strips==null||picture.Count==0)return;
        foreach(var a in picture){
            if(!a||a.direction!=Aircraft.Direction.Outbound||a.inCommand||!NearDeparture(a.transform.position))continue;
            var line=a.LandingGuideLine;
            if(!line||!line.enabled||line.positionCount<2)continue;
            int n=line.positionCount;
            Vector3 p=line.GetPosition(0),end=line.GetPosition(n-1);
            if((end-p).sqrMagnitude<=DeparturePreview*DeparturePreview+.01f)continue;
            // Native departure previews maintain four control points on updates.
            if(n==4){
                end=p+(end-p).normalized*DeparturePreview;
                line.SetPosition(1,Vector3.Lerp(p,end,.06f));
                line.SetPosition(2,Vector3.Lerp(p,end,.8f));
                line.SetPosition(3,end);continue;
            }
            float remaining=DeparturePreview;
            for(int i=1;i<n;i++){
                Vector3 q=line.GetPosition(i);float d=(q-p).magnitude;
                if(d>remaining){
                    line.SetPosition(i,p+(q-p)*(remaining/d));line.positionCount=i+1;break;
                }
                remaining-=d;p=q;
            }
        }
    }
    static FieldInfo pairLines;
    static void PairSpan(object __instance,object[] __args){
        if(!OurSector(currentSector))return;
        var a=__args[1] as Aircraft;var b=__args[2] as Aircraft;
        var lines=pairLines.GetValue(__instance) as IDictionary;
        var line=lines==null?null:lines[__args[0]] as LineRenderer;
        if(line&&a&&b)line.enabled=(a.transform.position-b.transform.position).sqrMagnitude<9;
    }
    static IEnumerable<CodeInstruction> TakeoffFilter(IEnumerable<CodeInstruction> code){
        var method=AccessTools.Method(typeof(AircraftManager),"GetAircraft",Type.EmptyTypes);
        foreach(var op in code){
            if(method!=null&&method.IsStatic&&method.ReturnType==typeof(Aircraft[])&&op.Calls(method))
                op.operand=AccessTools.Method(typeof(Sector),"DepartureTraffic");
            yield return op;
        }
    }
    static Aircraft[] DepartureTraffic(){
        var all=AircraftManager.GetAircraft();var s=currentSector;
        if(!OurSector(s))return all;
        var point=TakeoffTask.CurrentCommandingTakeoffPoint;
        if(!point)return all;
        var rr=point.GetComponent<RunwayRef>();
        int i=Array.IndexOf(s.strips,rr?rr.runway:TakeoffTask.CurrentCommandingRunway);
        if(i<0||(s.PairBits(true)&(1<<(i/2)))==0)return all;
        var other=s.strips[i^1];
        var direction=((Vector2)s.strips[i].transform.position-(Vector2)point.transform.position).normalized;
        return Array.FindAll(all,a=>{
            if(!a||a.LandingRunway!=other||(a.state!=Aircraft.State.Landing&&a.state!=Aircraft.State.TouchedDown))return true;
            var along=((Vector2)other.transform.position-a.landingStartPoint).normalized;
            Vector2 offset=(Vector2)a.transform.position-a.landingStartPoint;
            return Vector2.Dot(direction,along)<.98f||Mathf.Abs(offset.x*along.y-offset.y*along.x)>.20f;
        });
    }
    static bool TooTight(Vector2 delta,Vector2 dir,float radius){
        float d=delta.magnitude;
        if(d<.20f||radius<=.2f)return false;
        float lateral=Mathf.Abs(delta.x*dir.y-delta.y*dir.x);
        return d*d+.04f<2*(radius-.20f)*lateral||d<.6f*radius&&Vector2.Dot(delta,dir)<-.5f*d;
    }
    static bool Feasible(Aircraft a,Waypoint w){
        if(!a||!w||a.OnTheGround||w is WaypointAutoHover||w is WaypointAutoLanding)return true;
        float angle=a.heading*Mathf.Deg2Rad;
        return !TooTight(w.transform.position-a.transform.position,new Vector2(Mathf.Sin(angle),Mathf.Cos(angle)),
            a.speed*Aircraft.SpeedScale/Mathf.Max(.1f,Aircraft.TurnSpeed*Mathf.Deg2Rad));
    }
    static void CheckTurn(Aircraft __instance,ref bool __0){
        var s=currentSector;var a=__instance;
        if(!OurSector(s)||Aircraft.CurrentCommandingAircraft!=a||Aircraft.CurrentCommandingRunway||
            (!__0&&!a.Arrow.activeSelf)||!Aircraft.CurrentCommandingWaypoint||Feasible(a,Aircraft.CurrentCommandingWaypoint))return;
        s.rejections++;s.Record("turn refused");
        __0=false;Aircraft.CurrentCommandingWaypoint=null;
        a.Arrow.SetActive(false);
        if(a.aircraftVoiceAndSubtitles)a.aircraftVoiceAndSubtitles.PlayAngleTooSteep();
    }
    void SelectDebris(){
        phase=0;inspect=clock.Runway;
        for(int j=0;j<4;j++){
            var i=(j+clock.Runway)%4;
            if(!Busy(strips[i])&&((occupiedStrips>>i)&1)==0){inspect=i;return;}
        }
        Finish();
    }
    void Debris(float e){
        if(changed||e<8)return;
        phase=1;
        if(clock.Remaining<15){Finish();return;}
        if(Busy(strips[inspect])||((occupiedStrips>>inspect)&1)!=0||ExternalClosure())return;
        Change(strips[inspect],true,true,true,true);changed=true;phase=2;
    }
    void FormationPreview(){
        float requested=entryOffset;
        for(int j=0;j<5;j++){
            if(j>0)entryOffset=(j==1?0:j==2?-requested:j==3?requested*.5f:-requested*.5f);
            tracks[0]=threshold-axis*startDistance+side*entryOffset;
            bool clear=true;
            for(int i=0;i<3;i++){
                if(i>0)tracks[i]=tracks[0]-axis*1.03f+side*(i==1?1.35f:-1.35f);
                headings[i]=axis;protectedRadius[i]=i==0?1.16f:.78f;
                clear&=ClearEntry(tracks[i],protectedRadius[i]+1.1f);
            }
            if(practice||clear&&SafeFormation(10))return;
        }
        Record("deferred Presidential all entry paths occupied");Finish();
    }
    void DrawSeven(float s,Notice n){
        if(Event.current.type!=EventType.Repaint)return;
        if(n.Kind==(int)Incident.Presidential&&n.Stage==0){
            for(int i=0;i<3;i++){
                DrawZone(tracks[i],protectedRadius[i],Gold);
                var p=ScreenPoint(tracks[i]);
                p.x=Mathf.Clamp(p.x,18*s,Screen.width-18*s);p.y=Mathf.Clamp(p.y,22*s,Screen.height-22*s);
                Icon(p,(i==0?17:11)*s,2,Gold,n.Strip==0?270:90);
            }
        }
        if(!guest){
            var a=Aircraft.CurrentCommandingAircraft;
            if(a&&a.direction==Aircraft.Direction.Outbound){
                var w=Destination(a);if(w)DrawZone(w.transform.position,14*s/PixelsPerUnit,Color.white);
            }
        }
    }
 }
}