using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    Type speedType;
    FieldInfo advisory,speedDisabled;
    MethodInfo canChange,climb,descend,speedNow,speedGoal,speedLimit,faster,slower;
    readonly Dictionary<int,SteamLink.Peer> controllers=new Dictionary<int,SteamLink.Peer>();
    // Optional Mini Realistic Airways integration. Use its public gameplay
    // actions so transition times, flight restrictions and TCAS still apply.
    void BindCommands(Assembly real){
        if(altitudeType!=null){
            advisory=altitudeType.GetField("tcasAction_",Any);
            canChange=altitudeType.GetMethod("get_CanReceiveAltitudeCommand",Any);
            climb=altitudeType.GetMethod("AircraftClimb",Any);
            descend=altitudeType.GetMethod("AircraftDescend",Any);
        }
        var t=real.GetType("MiniRealisticAirways.AircraftSpeed");
        if(t==null)return;
        speedDisabled=t.GetField("speedDisabled_",Any);
        speedNow=t.GetMethod("GetSpeed",Any);
        speedGoal=t.GetMethod("get_RequestedSpeed",Any);
        speedLimit=t.GetMethod("MaxSpeed",Any);
        faster=t.GetMethod("AircraftSpeedUp",Any);
        slower=t.GetMethod("AircraftSlowDown",Any);
        if(speedDisabled!=null&&speedNow!=null&&speedGoal!=null&&speedLimit!=null&&faster!=null&&slower!=null)speedType=t;
    }
    static int Step(object value){int v=Convert.ToInt32(value);return v>=1&&v<=3?v:0;}
    static Waypoint Destination(Aircraft a){
        Waypoint w;
        return WaypointManager.Instance && WaypointManager.Instance.TryGetWaypoint(a.colorCode,a.shapeCode,out w)?w:null;
    }
    static Track Symbol(int id,Color32 color,int shape,Vector2 pos){
        return new Track{Id=id,R=color.r,G=color.g,B=color.b,Shape=(byte)Mathf.Clamp(shape,0,3),X=pos.x,Y=pos.y};
    }
    static Track DescribeFix(Waypoint w){return Symbol(w.GetInstanceID(),w.color,(int)w.shapeCode,w.transform.position);}
    static IEnumerable<Waypoint> Waypoints(){
        if(!WaypointManager.Instance)return Enumerable.Empty<Waypoint>();
        return WaypointManager.Instance.GetAllWaypoints().Where(w=>w&&w.gameObject.activeInHierarchy&&VisibleFix(w)).Take(96);
    }
    static bool WaitingTask(TakeoffTask task){
        return task && task.isActiveAndEnabled && task.apron && task.apron.Interactable && task.apron.isOccupied &&
               task.apron.takeoffTask==task && !task.isHanging && !task.inCommand &&
               task!=TakeoffTask.CurrentCommandingTakeoffTask;
    }
    static IEnumerable<Track> Queued(){
        // Waiting flights have no world coordinates. Carry their actual slot and
        // apron count in X/Y. Older clients ignore these fields for state 4.
        var manager=TakeoffTaskManager.Instance;
        var slots=manager&&manager.Aprons!=null?manager.Aprons.Where(a=>a&&a.Interactable&&a.gameObject.activeInHierarchy)
            .OrderBy(a=>a.transform.position.x).ToArray():new Apron[0];
        int i=0;
        foreach(var task in slots.Select(a=>a.takeoffTask).Where(WaitingTask).OrderBy(t=>t.apron.transform.position.x).ThenBy(t=>t.apron.GetInstanceID())){
            int index=Array.IndexOf(slots,task.apron);
            bool fixedSlot=index>=0&&slots.Length<=64;
            var t=Symbol(task.GetInstanceID(),task.color,(int)task.shapeCode,
                         fixedSlot?new Vector2(index+1,slots.Length):Vector2.zero);
            ++i;t.State=4;t.Call="T"+(fixedSlot?index+1:i);yield return t;
        }
    }
    // A task is resolved again on the host. The guest never supplies a
    // position or mutates a runway. Use the same release handler as a drag.
    int ClearTakeoff(Request q){
        int index=q.Value/2;
        bool start=q.Value%2==0;
        var r=strips[index];
        if(!r||r==ExternalClosure()||(start?r.DisableTakeoffStart:r.DisableTakeoffEnd))return 6;
        var hostTask=TakeoffTask.CurrentCommandingTakeoffTask;
        if(hostTask&&(hostTask.GetInstanceID()==q.Id||TakeoffTask.CurrentCommandingRunway==r))return 1;
        var props=WaypointPropsManager.Instance;
        bool placingLocal=props&&props.HasPlacingProps;
        var hostPoint=TakeoffTask.CurrentCommandingTakeoffPoint;
        var hostRunway=TakeoffTask.CurrentCommandingRunway;
        var task=TakeoffTaskManager.Instance.Aprons.Where(v=>v).Select(v=>v.takeoffTask).FirstOrDefault(x=>WaitingTask(x)&&x.GetInstanceID()==q.Id);
        if(!task)return 3;
        if(UnsafeRelease(r))return 12;
        var point=start?r.TakeoffStart:r.TakeoffEnd;
        if(!point)return 2;
        // The apron can be refilled synchronously before OnPointUp returns.
        // Acknowledge creation of this flight even if another task took its spot.
        var created=task.AircraftCreateEvent;
        bool accepted=false;
        UnityEngine.Events.UnityAction<Aircraft> confirm=delegate(Aircraft a){
            accepted=a!=null;
            // Remote down/up share a frame. Stop only the departing task's
            // two scale tweens before the game destroys their targets.
            if(!accepted||!task)return;
            if(task.Panel)DG.Tweening.ShortcutExtensions.DOKill(task.Panel.transform,false);
            if(task.AP)DG.Tweening.ShortcutExtensions.DOKill(task.AP.transform,false);
        };
        if(created!=null)created.AddListener(confirm);
        var apron=task.apron;
        try{
            TakeoffTask.CurrentCommandingTakeoffTask=null;
            TakeoffTask.CurrentCommandingRunway=null;
            TakeoffTask.CurrentCommandingTakeoffPoint=null;
            if(placingLocal)props.HasPlacingProps=false;
            task.OnPointDown();
            if(!task.inCommand)return 1;
            TakeoffTask.CurrentCommandingTakeoffTask=task;
            TakeoffTask.CurrentCommandingRunway=r;
            TakeoffTask.CurrentCommandingTakeoffPoint=point.gameObject;
            task.OnPointUp();
            return accepted||(apron&&!apron.isOccupied&&apron.takeoffTask!=task)?0:2;
        }finally{
            if(created!=null)created.RemoveListener(confirm);
            if(task)task.inCommand=false;
            TakeoffTask.CurrentCommandingTakeoffPoint=hostPoint;
            TakeoffTask.CurrentCommandingRunway=hostRunway;
            TakeoffTask.CurrentCommandingTakeoffTask=hostTask;
            if(placingLocal&&props)props.HasPlacingProps=true;
            if(hostTask&&hostTask.inCommand)foreach(var strip in strips)if(strip)strip.ShowTakeoffPoints();
        }
    }
    // During the roll queue a heading or waypoint through the realism mod. It
    // applies the preset itself when the aircraft actually leaves the runway.
    static readonly Type presets=Type.GetType("MiniRealisticAirways.TakeoffOrders, MiniRealisticAirways",false);
    static readonly MethodInfo pendingRoll=presets==null?null:presets.GetMethod("Pending",Any);
    static bool Rolling(Aircraft a){
        return a.state==Aircraft.State.TakingOff && pendingRoll!=null && (bool)pendingRoll.Invoke(null,new object[]{a});
    }
    static bool AfterRoll(Aircraft a,int heading,Waypoint fix){
        if(!Rolling(a))return false;
        object preset=presets.GetMethod("Get",Any).Invoke(null,new object[]{a});
        presets.GetField("Waypoint",Any).SetValue(preset,fix);
        presets.GetField("Heading",Any).SetValue(preset,(float)heading);
        presets.GetField("HasRoute",Any).SetValue(preset,true);
        return true;
    }
    static int FlightMode(Aircraft a){
        if(a.inCommand||a==Aircraft.CurrentCommandingAircraft||a.commandBehaviour!=CommandBehaviour.ReceiveAndFollow)return 0;
        if(a.state==Aircraft.State.Landing)return a.OnTheGround?0:2;
        if(Rolling(a))return 5;
        if(a.state!=Aircraft.State.Flying&&a.state!=Aircraft.State.GoingAround&&
           a.state!=Aircraft.State.AutoHover&&a.state!=Aircraft.State.HeadingAfterReachingWaypoint)return 0;
        return a.direction==Aircraft.Direction.Inbound?1:3;
    }
    Track DescribePlane(Aircraft a){
        var t=Symbol(a.GetInstanceID(),a.color,(int)a.shapeCode,a.transform.position);
        if(BeforeEntry(a)){
            t.State=7;t.Call="";var p=cam.WorldToViewportPoint(a.transform.position);
            t.X=Mathf.Clamp01(p.x);t.Y=Mathf.Clamp01(p.y);
            IncomingLandingIndicator marker;
            if(indicators.TryGetValue(t.Id,out marker)&&marker&&marker.timeText){
                t.Call=marker.timeText.text??"";

            }
            return t;
        }
        t.Native=NativeKind(a);if(t.Native!=0)t.Reward=(byte)Mathf.Clamp(a.regularEventRewardRemaining,0,255);
        protectedPlanes.TryGetValue(t.Id,out t.ProtectedStrip);
        if(a.state==Aircraft.State.Landing)t.FinalPath=FinalPath(a);
        t.Warning=WarningFor(a);ReadBlink(a,ref t);
        if(a.state==Aircraft.State.TouchedDown){t.State=6;t.Angle=a.heading;t.Call=a.callsign;return t;}
        t.Call=a.callsign;t.Angle=a.heading;t.State=FlightMode(a);
        // The realism mod also accepts speed presets during the roll.
        t.Crossing=converging.Contains(t.Id);
        if(t.State==3){
            var w=Destination(a);
            if(w){t.HasExit=true;t.ExitX=w.transform.position.x;t.ExitY=w.transform.position.y;}
        }
        try{
            BindLevels();
            var alt=altitudeType==null?null:a.GetComponent(altitudeType);
            if(alt && !(bool)altitudeDisabled.GetValue(alt)){
                t.Alt=Step(altitude.GetValue(alt));
                int action=advisory!=null?Convert.ToInt32(advisory.GetValue(alt)):0;
                t.Tcas=AdvisoryCode(a,action);
                if(action==1||action==2)t.Maneuver=Maneuver(alt);
                if(!t.Selectable||advisory!=null&&canChange!=null&&climb!=null&&descend!=null&&((bool)canChange.Invoke(alt,null)||Rolling(a))){
                    t.Goal=Step(goalAltitude.GetValue(alt));
                    if(t.State==5&&t.Goal==0)t.Goal=1;
                }
            }
            var sp=speedType==null?null:a.GetComponent(speedType);
            if(sp && !(bool)speedDisabled.GetValue(sp)){
                t.Speed=Step(speedNow.Invoke(sp,null));
                t.SpeedGoal=Step(speedGoal.Invoke(sp,null));
                t.MaxSpeed=Step(speedLimit.Invoke(sp,null));
            }
        }catch(Exception ex){
            altitudeType=speedType=null;
            Logger.LogWarning("Guest level controls unavailable. "+ex.Message);
        }
        return t;
    }
    int Handle(SteamLink.Peer p,Request q){
        if(!Wire.Fresh(q,shift,serial,p.Last))return 3;
        p.Last=q.Seq;
        if(!Running)return 4;
        float now=Time.realtimeSinceStartup;
        if(now<p.NextOrder)return 1;
        p.NextOrder=now+.07f;
        if(q.Order==5){
            try{return ClearTakeoff(q);}
            catch(Exception e){Logger.LogWarning("Takeoff declined. "+e.Message);return 2;}
        }
        var a=AircraftManager.GetAircraft().FirstOrDefault(v=>v && v.GetInstanceID()==q.Id);
        if(!a||BeforeEntry(a))return 3;
        float until;
        if(SilentFlight(a))return 9;
        if(a.inCommand||a==Aircraft.CurrentCommandingAircraft||
            (orders.TryGetValue(q.Id,out until)&&until>now&&controllers[q.Id]!=p))return 1;
        try{
            commandAircraft=a;
            var t=DescribePlane(a);
            if(!t.Selectable)return 2;
            switch(q.Order){
              case 0:case 8:
                if((q.Order==8)!=(t.State==2))return 2;
                if(t.State==5){
                    if(!AfterRoll(a,q.Value,null))return 2;
                    break;
                }
                if(a.LandingRunway)typeof(Aircraft).GetProperty("LandingRunway",Any).SetValue(a,null,null);
                a.HARWCurWP=null;
                a.SetFlyHeading(q.Value);
                if(a.IsHovering)a.IsHovering=false;
                break;
              case 1:case 7:
                if(t.State!=1&&t.State!=2)return 2;
                if(q.Order==7 && ((Closed()>>q.Value)&1)!=0)return 6;
                if(!Approach(a,strips[q.Order==1?q.Value:q.Value/2],q.Order==1?-1:q.Value%2)){
                    int why;
                    if(goTime.ContainsKey(q.Id)&&goTime[q.Id]>now+3.7f&&goReason.TryGetValue(q.Id,out why))
                        return why==2?13:why==3?14:why==4?6:why==5||why==7?12:7;
                    return 7;
                }
                break;
              case 6:case 9:
                if((q.Order==9)!=(t.State==2))return 2;
                var fix=Waypoints().FirstOrDefault(v=>v.GetInstanceID()==q.Value);
                if(!fix)return 3;
                if(t.State==3&&t.Alt==1&&fix==Destination(a))return 8;
                if(t.State==5){
                    if(!Feasible(a,fix))return RefuseTurn(a);
                    if(!AfterRoll(a,Mathf.RoundToInt(a.heading),fix))return 2;
                }else if(!Feasible(a,fix))return RefuseTurn(a);else if(!Route(a,fix))return 2;
                break;
              case 10:case 11:case 2:
                if(q.Order!=(t.Tcas==1?10:t.Tcas==2?11:2)||q.Maneuver!=t.Maneuver)return 13;
                if(t.Goal==0||Math.Abs(q.Value-t.Goal)!=1)return 13;
                (q.Value>t.Goal?climb:descend).Invoke(a.GetComponent(altitudeType),null);
                if(Step(goalAltitude.GetValue(a.GetComponent(altitudeType)))!=q.Value)return 2;
                break;
              case 3:
                if(t.SpeedGoal==0||Math.Abs(q.Value-t.SpeedGoal)!=1||q.Value>t.MaxSpeed)return 14;
                (q.Value>t.SpeedGoal?faster:slower).Invoke(a.GetComponent(speedType),null);
                if(Step(speedGoal.Invoke(a.GetComponent(speedType),null))!=q.Value)return 2;
                break;
              case 4:
                if(!t.HasExit)return 2;if(t.Alt==1)return 8;
                var w=Destination(a);
                if(!w)return 2;
                if(!Feasible(a,w))return RefuseTurn(a);
                if(!Route(a,w))return 2;
                break;
              default:return 2;
            }
            if(orders.Count>=64){
                foreach(var key in orders.Where(x=>x.Value<=now).Select(x=>x.Key).ToArray()){orders.Remove(key);controllers.Remove(key);}
            }
            orders[q.Id]=now+.75f;controllers[q.Id]=p;
            return 0;
        }catch(Exception ex){Logger.LogWarning("Order declined. "+ex.Message);return 2;}
    }
    static bool Route(Aircraft a,Waypoint w){
        // OnPointUp handles ordinary, user-placed and holding waypoints,
        // including cancelling an established approach. Preserve host input.
        var plane=Aircraft.CurrentCommandingAircraft;
        var runway=Aircraft.CurrentCommandingRunway;
        var waypoint=Aircraft.CurrentCommandingWaypoint;
        try{
            Aircraft.CurrentCommandingAircraft=a;
            Aircraft.CurrentCommandingRunway=null;
            Aircraft.CurrentCommandingWaypoint=w;
            a.OnPointUp(true);
            return a.NextWayPoint==w.transform || (w is PlaceableWaypoint && a.HARWNxtWP==w) ||
                   (w is WaypointAutoHover && a.state==Aircraft.State.AutoHover);
        }finally{
            Aircraft.CurrentCommandingAircraft=plane;
            Aircraft.CurrentCommandingRunway=runway;
            Aircraft.CurrentCommandingWaypoint=waypoint;
        }
    }
    static bool Approach(Aircraft a,Runway runway,int end){
        var mouse=typeof(Aircraft).GetField("MousePos",Any);
        if(mouse==null||!runway)return false;
        var prev=mouse.GetValue(a);
        try{
            mouse.SetValue(a,end<0?a.transform.position:(end==0?runway.PILSStart:runway.PILSEnd).position);
            bool start=a.GetClosestRunwayPoint(runway)==(Vector2)runway.PILSStart.position;
            if(end>=0&&start!=(end==0))return false;
            if(runway==ExternalClosure()||(start?runway.DisablePILSStart:runway.DisablePILSEnd))return false;
            if(a.state==Aircraft.State.Landing&&a.LandingRunway==runway&&
               (a.landingStartPoint-(Vector2)(start?runway.PILSStart:runway.PILSEnd).position).sqrMagnitude<.01f)return true;
            var old=Aircraft.CurrentCommandingRunway;
            try{Aircraft.CurrentCommandingRunway=runway;a.TrySetupLanding(runway,true);}
            finally{Aircraft.CurrentCommandingRunway=old;}
            return a.LandingRunway==runway;
        }finally{mouse.SetValue(a,prev);}
    }
 }
}
