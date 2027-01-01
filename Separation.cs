using System;
using System.Collections.Generic;
using System.Reflection;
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
        Listen(h);
    }
    static void ReportLoss(Aircraft __0,Aircraft __1){
        var s=currentSector;if(!OurSector(s)||!__0||!__1||__0==__1)return;
        int a=__0.GetInstanceID(),b=__1.GetInstanceID();
        long key=((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        if(s.loggedLosses.Count<128&&s.loggedLosses.Add(key))
            Logger.LogInfo("Aircraft collision "+DescribeConflict(__0)+" vs "+DescribeConflict(__1));
    }
    static bool ShortFinal(Aircraft a){
        if(a.state!=Aircraft.State.Landing||!a.LandingRunway)return false;
        return ((Vector2)a.transform.position-a.landingStartPoint).sqrMagnitude<=4.41f;
    }
    // A rollout on either side can overlap the departure envelope. Include
    // the two inner runways, which do not share a parallel upgrade.
    void TrafficPicture(Aircraft[] all){
        int hold=0,used=0,landing=0;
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
            for(int i=Math.Max(0,j-1);i<=Math.Min(3,j+1);i++)hold|=1<<i;
        }
        heldStrips=hold;occupiedStrips=used;approachStrips=landing;
    }
    bool UnsafeRelease(Runway runway){
        if(!OurSector(this)||!runway)return false;
        int i=Array.IndexOf(strips,runway);if(i<0)return false;
        TrafficPicture(AircraftManager.GetAircraft());
        if((heldStrips&(1<<i))==0)return false;
        if(Time.unscaledTime>=nextReject){
            nextReject=Time.unscaledTime+1;
            Logger.LogInfo("Departure held "+i+" final or rollout");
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
        var all=AircraftManager.GetAircraft();
        TrafficPicture(all);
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
        established.RemoveWhere(MissingApproach);
        if(offered.Count>96)offered.Clear();
    }
    bool MissingApproach(int id){
        if(liveApproaches.Contains(id))return false;
        approachBaseline.Remove(id);return true;
    }
    void RecordMiss(Aircraft a,int reason){
        int id=a.GetInstanceID();float now=Time.unscaledTime,until,start;
        if(goTime.TryGetValue(id,out until)&&until>now+3.87f&&!established.Contains(id))return;
        bool immediate=reason==5&&offered.TryGetValue(id,out start)&&now-start<.08f&&!established.Contains(id);
        established.Remove(id);approachBaseline.Remove(id);offered.Remove(id);
        if(immediate)briefMiss++;
        else {misses++;if(reason==6)nativeMiss++;if(reason==0&&clock.Active&&clock.Current==Incident.Missed)scriptedMiss++;}
        goTime[id]=now+4;goReason[id]=immediate?7:reason;
        Logger.LogInfo((immediate?"Early conflict ":"Go-around ")+new[]{"None","Wind","Altitude","Speed","RunwayClosed","RunwayTraffic","Alignment"}[Mathf.Clamp(reason,0,6)]+" "+DescribeConflict(a)+" wind="+windOn+" "+LiveWind());
    }
    void ResetTraffic(){
        heldStrips=occupiedStrips=approachStrips=briefMiss=nativeMiss=scriptedMiss=0;recentDenial=nextReject=0;
        approachBaseline.Clear();established.Clear();liveApproaches.Clear();offered.Clear();loggedLosses.Clear();ResetAlarms();CancelHold();
    }
 }
}
