using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    int heldStrips,occupiedStrips,approachStrips,briefMiss,nativeMiss,scriptedMiss;
    float nextReject;
    readonly HashSet<int> established=new HashSet<int>();
    readonly HashSet<int> liveApproaches=new HashSet<int>();
    readonly Dictionary<int,float> offered=new Dictionary<int,float>();
    readonly HashSet<long> loggedLosses=new HashSet<long>();
    static bool OurSector(Sector s){
        return s&&s.isActiveAndEnabled&&!s.guest&&!s.failed&&s.strips!=null&&s.level==LevelManager.Instance&&s.clock!=null;
    }
    static void Monitor(Harmony h,Type t,string method,string hook,bool after){
        if(t==null)return;
        try{
            var m=AccessTools.Method(t,method);
            if(m==null)return;
            var cb=new HarmonyMethod(typeof(Sector),hook);
            if(after)h.Patch(m,postfix:cb);else h.Patch(m,prefix:cb);
        }catch(Exception ex){Logger.LogWarning(method+" monitor unavailable "+ex.Message);}
    }
    static void Protect(Harmony h){
        Monitor(h,typeof(TakeoffTask),"HasConflictLandingAircraft","DepartureCheck",true);
        Monitor(h,typeof(Aircraft),"TrySetupLanding","ClearanceCheck",false);

        Monitor(h,typeof(LevelManager),"CrashGameOver","ReportLoss",false);
        Monitor(h,typeof(Aircraft),"TrySetupLanding","CheckEstablished",true);
        Monitor(h,typeof(Aircraft),"AircraftCollideGameOver","ParallelGroundContact",false);
        Listen(h);
        PrepareForecasts(h);
        Monitor(h,typeof(Aircraft),"ShowPath","ObserveOrderPath",true);
        try{
            var it=Array.Find(typeof(Aircraft).GetNestedTypes(Any),x=>x.Name.StartsWith("<LandCoroutine>"));
            if(it==null)throw new MissingMethodException("LandCoroutine");
            h.Patch(AccessTools.Method(it,"MoveNext"),transpiler:new HarmonyMethod(typeof(Sector),"FinalSteering"));
        }catch(Exception e){Logger.LogWarning("Using native final guidance. "+e.Message);}
    }
    // Adjust only the input to the existing turn limiter. Fail closed if a
    // game update moves or duplicates the guidance block.
    static IEnumerable<CodeInstruction> FinalSteering(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod){
        var code=new List<CodeInstruction>(instructions);
        var type=__originalMethod.DeclaringType;
        var owner=type.GetField("<>4__this",Any);
        var vector=Array.Find(type.GetFields(Any),x=>x.Name.StartsWith("<targetVector>"));
        var limit=AccessTools.Field(typeof(Aircraft),"TurnSpeed");
        int pos=-1;
        for(int i=1;i+4<code.Count;i++){
            if(code[i].opcode!=OpCodes.Ldsfld||!Equals(code[i].operand,limit)||code[i+1].opcode!=OpCodes.Neg||
               code[i+2].opcode!=OpCodes.Ldsfld||!Equals(code[i+2].operand,limit)||
               !code[i+3].Calls(AccessTools.Method(typeof(Mathf),"Clamp",new[]{typeof(float),typeof(float),typeof(float)})))continue;
            if(pos>=0){pos=-1;break;}
            pos=i;
        }
        if(pos<0||owner==null||owner.FieldType!=typeof(Aircraft)||vector==null||vector.FieldType!=typeof(Vector2)){
            Logger.LogWarning("Unrecognized steering block. Using native final guidance.");return code;
        }
        code.InsertRange(pos,new[]{
            new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldfld,owner),
            new CodeInstruction(OpCodes.Ldarg_0),new CodeInstruction(OpCodes.Ldfld,vector),
            new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Sector),"FinalTurn"))});
        return code;
    }
    static float FinalTurn(float original,Aircraft a,Vector2 axis){
        var s=currentSector;
        if(!OurSector(s)||a.state!=Aircraft.State.Landing||a.direction!=Aircraft.Direction.Inbound||
           a.isVIP||a.isEmergency||!a.LandingRunway||axis.sqrMagnitude<.25f)return original;
        Vector2 delta=a.landingStartPoint-(Vector2)a.transform.position;
        if(delta.sqrMagnitude>6.25f||Array.IndexOf(s.strips,a.LandingRunway)<0)return original;
        axis.Normalize();
        float along=Vector2.Dot(delta,axis),cross=delta.x*axis.y-delta.y*axis.x;
        if(along<.12f||Mathf.Abs(cross)>.24f*along)return original;
        float angle=Mathf.DeltaAngle(Mathf.Atan2(axis.x,axis.y)*Mathf.Rad2Deg,a.heading);
        if(Mathf.Abs(angle)>24||Mathf.Abs(angle)>along*40)return original;
        // Cubic intercept ending tangent to the centerline just before
        // the native distance gate. Heading is clockwise, the sim subtracts
        // the turn. Only engage if the remaining curve fits the turn budget.
        float distance=Mathf.Max(.08f,along-.11f);
        float step=a.speed*Aircraft.SpeedScale/distance;
        float offset=6*cross*Mathf.Rad2Deg/distance;
        float turn=(4*angle-offset)*step;
        if(!(Mathf.Abs(turn)<=Aircraft.TurnSpeed&&Mathf.Abs((offset-2*angle)*step)<=Aircraft.TurnSpeed))return original;
        return turn;
    }
    static bool OnStrip(Aircraft a,Runway strip){
        Vector2 p=strip.PILSStart.position,axis=(Vector2)strip.PILSEnd.position-p;
        if(axis.sqrMagnitude<.25f)return false;
        Vector2 offset=(Vector2)a.transform.position-p;
        float t=Vector2.Dot(axis,offset)/axis.sqrMagnitude;
        return t>=-.06f&&t<=1.06f&&(offset-t*axis).sqrMagnitude<.0121f;
    }
    // At KLAX the native collision circles overlap even on separate strips.
    // Keep the native outcome unless both aircraft are demonstrably on their own pavement.
    static bool ParallelGroundContact(Aircraft __0,Aircraft __1){
        var s=currentSector;
        if(!OurSector(s)||!__0||!__1)return true;
        var a=__0.state==Aircraft.State.TouchedDown?__0:__1;
        var b=a==__0?__1:__0;
        if(a.state!=Aircraft.State.TouchedDown||b.state!=Aircraft.State.TakingOff||
           !a.LandingRunway||!b.takeOffRunway||!a.OnTheGround||!b.OnTheGround)return true;
        int i=Array.IndexOf(s.strips,a.LandingRunway),j=Array.IndexOf(s.strips,b.takeOffRunway);
        // 24L and 25R are adjacent too. Neither pilot gets airborne
        // parallel protection across that gap. This check is for rolls only.
        if(i<0||j<0||Math.Abs(i-j)!=1)return true;
        // GroundAirRaito is tweened while the native state is still on the
        // ground. Measure across the strip so fore/aft spacing cannot grant immunity.
        Vector2 axis=(Vector2)a.LandingRunway.PILSStart.position-(Vector2)a.LandingRunway.PILSEnd.position;
        Vector2 delta=(Vector2)a.transform.position-(Vector2)b.transform.position;
        float lateral=axis.x*delta.y-axis.y*delta.x;
        if(!(lateral*lateral>=.1225f*axis.sqrMagnitude))return true;
        if(!OnStrip(a,a.LandingRunway)||!OnStrip(b,b.takeOffRunway))return true;
        long key=((long)a.GetInstanceID()<<32)|(uint)b.GetInstanceID();
        if(s.loggedRolls.Count<256&&s.loggedRolls.Add(key))s.Record("separate ground rolls "+i+" "+j);
        return false;
    }
    readonly HashSet<long> loggedRolls=new HashSet<long>();
    static void ReportLoss(Aircraft __0,Aircraft __1){
        var s=currentSector;if(!OurSector(s)||!__0||!__1||__0==__1)return;
        int a=__0.GetInstanceID(),b=__1.GetInstanceID();
        long key=((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        if(s.loggedLosses.Count<128&&s.loggedLosses.Add(key))
            if(Tracing)TraceInfo("Aircraft collision "+DescribeConflict(__0)+" vs "+DescribeConflict(__1));
    }
    static bool ShortFinal(Aircraft a){
        if(a.state!=Aircraft.State.Landing||!a.LandingRunway)return false;
        return ((Vector2)a.transform.position-a.landingStartPoint).sqrMagnitude<=4.41f;
    }
    // Only same-strip holds are mandatory here. Native conflict checks still run.
    // Preserve native inbound/outbound order without the three temporary
    // arrays in GetAircraft. Clearance checks use a separate live snapshot.
    readonly List<Aircraft> picture=new List<Aircraft>(32),releaseCheck=new List<Aircraft>(32);
    static void ReadPlanes(List<Aircraft> all){
        var mgr=AircraftManager.Instance;
        all.Clear();
        if(!mgr)return;
        all.AddRange(mgr.inboundAircraft);
        all.AddRange(mgr.outboundAircraft);
    }
    void RefreshTraffic(){
        ReadPlanes(picture);
        TrafficPicture(picture);
        TrackPairs(picture);
    }
    void TrafficPicture(List<Aircraft> all){
        int hold=0,used=0,landing=0,advice=0;int mask=PairBits();
        foreach(var a in all){
            if(!a)continue;
            bool roll=a.state==Aircraft.State.TouchedDown;
            bool final=ShortFinal(a);
            if(!roll&&!final){
                if(a.state==Aircraft.State.TakingOff||a.state==Aircraft.State.LineUp){
                    int k=Array.IndexOf(strips,a.takeOffRunway);
                    if(k>=0)used|=1<<k;
                }
                continue;
            }
            Runway r=a.LandingRunway;if(!r)continue;
            int j=Array.IndexOf(strips,r);if(j<0)continue;
            if(roll)used|=1<<j;
            landing|=1<<j;
            hold|=1<<j;
            if(final&&((Vector2)a.transform.position-a.landingStartPoint).sqrMagnitude<.64f){
                for(int i=Math.Max(0,j-1);i<=Math.Min(3,j+1);i++){
                    if(i==j||i/2==j/2&&(mask&(1<<(j/2)))!=0)continue;
                    advice|=1<<i;
                }
            }
        }
        if(hold!=heldStrips)Record("traffic hold="+hold);
        adviceStrips=advice&~hold;
        heldStrips=hold;occupiedStrips=used;approachStrips=landing;
    }
    bool UnsafeRelease(Runway runway){
        if(!OurSector(this)||!runway)return false;
        int i=Array.IndexOf(strips,runway);if(i<0)return false;
        ReadPlanes(releaseCheck);TrafficPicture(releaseCheck);
        if((heldStrips&(1<<i))==0)return false;
        if(Time.unscaledTime>=nextReject){
            nextReject=Time.unscaledTime+1;
            if(Tracing)TraceInfo("Departure held "+i+" final or rollout");
        }
        return true;
    }
    static void DepartureCheck(ref bool __result){
        var s=currentSector;
        if(__result||!OurSector(s))return;
        var p=TakeoffTask.CurrentCommandingTakeoffPoint;
        var rr=p?p.GetComponent<RunwayRef>():null;
        if(s.UnsafeRelease(rr?rr.runway:TakeoffTask.CurrentCommandingRunway))__result=true;
    }
    static bool ClearanceCheck(Aircraft __instance,Runway __0,bool __1){
        var s=currentSector;var a=__instance;
        if(!__0)__0=Aircraft.CurrentCommandingRunway;
        if(!__1||!OurSector(s)||!a||!__0||a.isVIP||a.isEmergency||a.direction!=Aircraft.Direction.Inbound||a.state!=Aircraft.State.Flying)return true;
        // Refuse only a duplicate short-final slot. Forecast conflicts
        // further out stay with the game's own path and speed model.
        var end=a.GetClosestRunwayPoint(__0);
        float d=Vector2.Distance(a.transform.position,end);
        if(d<5f){
            foreach(var b in AircraftManager.GetAircraft()){
                if(!b||b==a||b.LandingRunway!=__0||b.state!=Aircraft.State.Landing)continue;
                if((b.landingStartPoint-end).sqrMagnitude>.05f)continue;
                float lead=Vector2.Distance(b.transform.position,end);
                if(lead<5f&&Mathf.Abs(d-lead)<1.34f){
                    s.recentDenial=Time.unscaledTime+1.3f;s.deniedStrip=Array.IndexOf(s.strips,__0);
                    if(AudioManager.instance)AudioManager.instance.PlayLandingInProgress();
                    return false;
                }
            }
        }
        s.offered[a.GetInstanceID()]=Time.unscaledTime;return true;
    }
    float recentDenial;int deniedStrip;
    static void CheckEstablished(Aircraft __instance){
        var s=currentSector;var a=__instance;
        if(OurSector(s)&&a&&a.state==Aircraft.State.Landing)s.BeginApproach(a);
    }
    readonly Dictionary<int,int> approachBaseline=new Dictionary<int,int>();
    void BeginApproach(Aircraft a){
        int id=a.GetInstanceID();if(!established.Add(id))return;
        approachBaseline[id]=a.statistics?a.statistics.GoArounds:0;
        acceptedLandings++;
    }
    void WatchTraffic(){
        if(captureFrame!=Time.frameCount)RefreshTraffic();
        var all=picture;
        liveApproaches.Clear();
        foreach(var a in all){
            if(!a)continue;
            int id=a.GetInstanceID();
            if(a.state==Aircraft.State.Landing){
                liveApproaches.Add(id);BeginApproach(a);continue;
            }
            // The native coroutine can switch directly to Flying between
            // frames. Its tiny AddGoAround method may be inlined by Mono.
            int before;
            if(established.Contains(id)&&approachBaseline.TryGetValue(id,out before)&&
               ((a.statistics&&a.statistics.GoArounds>before)||a.state==Aircraft.State.GoingAround)){
                RecordMiss(a,6);
            }
        }
        if(established.Count!=liveApproaches.Count)established.RemoveWhere(MissingApproach);
        if(offered.Count>96)offered.Clear();
    }
    bool MissingApproach(int id){
        if(liveApproaches.Contains(id))return false;
        approachBaseline.Remove(id);return true;
    }
    void RecordMiss(Aircraft a,int reason){
        int id=a.GetInstanceID();GoCall(id,reason);float now=Time.unscaledTime,until,start;
        if(goTime.TryGetValue(id,out until)&&until>now+3.87f&&!established.Contains(id))return;
        bool immediate=reason==5&&offered.TryGetValue(id,out start)&&now-start<.08f&&!established.Contains(id);
        established.Remove(id);approachBaseline.Remove(id);offered.Remove(id);
        if(immediate)briefMiss++;
        else {misses++;if(reason==6)nativeMiss++;if(reason==0&&clock.Active&&clock.Current==Incident.Missed)scriptedMiss++;}
        goTime[id]=now+4;goReason[id]=immediate?7:reason;
        Record("GA id="+id+" reason="+reason+" distance="+Vector2.Distance(a.transform.position,a.landingStartPoint).ToString("F1"));
        if(NewAlert(id,2))History(AlertText(10+reason)+"  "+a.callsign);
        var report=DescribePlane(a);
        Record("levels id="+id+" alt="+report.Alt+"/"+report.Goal+" speed="+report.Speed+"/"+report.SpeedGoal+" runway="+Array.IndexOf(strips,a.LandingRunway));
        if(Tracing)TraceInfo((immediate?"Early conflict ":"Go-around ")+new[]{"None","Wind","Altitude","Speed","RunwayClosed","RunwayTraffic","Alignment"}[Mathf.Clamp(reason,0,6)]+" "+DescribeConflict(a)+" wind="+windOn+" "+LiveWind());
    }
    void ResetTraffic(){
        heldStrips=occupiedStrips=approachStrips=briefMiss=nativeMiss=scriptedMiss=0;recentDenial=nextReject=0;
        picture.Clear();releaseCheck.Clear();captureFrame=-1;
        approachBaseline.Clear();established.Clear();liveApproaches.Clear();offered.Clear();loggedRolls.Clear();loggedLosses.Clear();ResetAlarms();CancelHold();
    }
 }
}
