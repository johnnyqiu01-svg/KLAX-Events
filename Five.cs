using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using HarmonyLib;
using BepInEx.Configuration;
namespace KLAX {
 public sealed partial class Sector {
    static ConfigEntry<int> windMode,pace,enabledEvents;
    static ConfigEntry<bool> adaptive,pointers;
    static void Patch(Harmony h,Type t,string name,string prefix){
        if(t==null)return;
        try{
            var m=AccessTools.Method(t,name);
            if(m!=null)h.Patch(m,prefix:new HarmonyMethod(typeof(Sector),prefix));
        }catch(Exception ex){Logger.LogWarning(name+" monitor unavailable "+ex.Message);}
    }
    internal static void Configure(ConfigFile c){
        windMode=c.Bind("Shift","Wind",1,"0 off, 1 event-only, 2 on");
        pace=c.Bind("Shift","Pace",1,"0 relaxed, 1 configured (standard), 2 busy, 3 challenge, 4 off");
        adaptive=c.Bind("Shift","Adaptive",true,"Wait briefly during heavy traffic");
        pointers=c.Bind("Shift","Pointers",true,"Show other controllers");
        enabledEvents=c.Bind("Shift","Events",0x1ffffff,"Enabled event bits in dispatch order");
        var generation=c.Bind("Shift","EventCount",24,"Last migrated event list");
        if(generation.Value<27){
            if(enabledEvents.Value==0xffffff)enabledEvents.Value=0x1ffffff;
            if(enabledEvents.Value==0x1ffffff)enabledEvents.Value=0x7ffffff;
            generation.Value=27;
        }
        compact=c.Bind("Display","Compact",false,"Compact event banner");
        chosen=c.Bind("Diagnostics","ChoiceRecorded",false,"A local logging choice was made on this installation.");
        diagMode=c.Bind("Diagnostics","Mode",0,"Off by default. Choose logging with Logs or F6. 0 off, 1 basic.");
        // Previous builds defaulted to 1. Never infer permission from this old setting.
        if(!Decided||diagMode.Value!=1)diagMode.Value=0;
        var h=new Harmony("local.klax.monitor");
        Patch(h,realLand,"GoAround","MissedLog");
        Protect(h);PrepareSeven(h);PrepareEight(h,c);
        Monitor(h,typeof(IncomingLandingIndicator),"Start","TrackInbound",true);
    }
    static readonly Type realLand=Real("PatchLandCoroutine"),settings5=Real("Settings"),realPlugin=Real("Plugin"),safety=Real("SafetyDirector");
    static Type Real(string n){return Type.GetType("MiniRealisticAirways."+n+", MiniRealisticAirways",false);}
    static Sector currentSector;
    static readonly FieldInfo disabledWind=settings5==null?null:settings5.GetField("DISABLE_WIND",Any);
    static readonly FieldInfo incidents=safety==null?null:safety.GetField("incidents",Any);
    static readonly MethodInfo caution=safety==null?null:safety.GetMethod("PlayCautionTone",Any);
    bool windSaved,windBefore,windOn,finalShown,practice;
    float loadDelay,nextBell;
    int arrivals,releases,misses,totalEvents,lastQueue,acceptedLandings;
    float began;
    readonly Dictionary<int,float> goTime=new Dictionary<int,float>();
    readonly Dictionary<int,int> goReason=new Dictionary<int,int>();
    
    static string DescribeConflict(Aircraft a){
        return !a?"-":a.callsign+" "+a.state+" "+a.transform.position+" g="+a.GroundAirRaito+" runway="+(a.LandingRunway?a.LandingRunway.name:"-");
    }
    static void MissedLog(Aircraft __0,object __2){
        var self=currentSector;
        if(OurSector(self)&&__0&&__0.state==Aircraft.State.Landing)self.RecordMiss(__0,Convert.ToInt32(__2));
    }
    void InitFive(){
        flowIn=Rate(demandIn);flowOut=Rate(demandOut);flowPace=Mathf.Clamp(pace.Value,0,4);ResetEight();if(mode=="host")Room.RefreshRates();
        currentSector=this;windSaved=disabledWind!=null;
        if(windSaved)windBefore=!(bool)disabledWind.GetValue(null);
        windOn=windBefore;began=Time.unscaledTime;
        if(!guest)SyncWind(false);
        SubscribeStats();
    }
    AircraftManager observed;
    void SubscribeStats(){
        var mgr=AircraftManager.Instance;
        if(!mgr||observed==mgr||guest)return;
        observed=mgr;mgr.AircraftLandEvent.AddListener(CountLand);
        mgr.AircraftTakeOffEvent.AddListener(CountTakeoff);

    }

    void CountLand(Vector2 p,Runway r){arrivals++;}
    void CountTakeoff(Vector2 p){releases++;}
    void ShutdownFive(){
        if(observed){
            observed.AircraftLandEvent.RemoveListener(CountLand);observed.AircraftTakeOffEvent.RemoveListener(CountTakeoff);

        }
        if(currentSector==this)currentSector=null;
        observed=null;ResetShared();ResetTraffic();panel=false;finalShown=false;practice=false;RestoreWind();
        arrivals=releases=misses=totalEvents=acceptedLandings=0;goTime.Clear();goReason.Clear();
    }
    void ShowFinal(){
        finalShown=true;panel=false;
        if(Tracing)TraceInfo("Shift totals approaches="+acceptedLandings+" landed="+arrivals+" departures="+releases+" missed="+misses+" alignment="+nativeMiss+" scripted="+scriptedMiss+" early="+briefMiss);
    }
    void SetWind(bool enabled){
        if(!windSaved||disabledWind==null)return;
        windOn=enabled;
        if((bool)disabledWind.GetValue(null)!=enabled)return;
        disabledWind.SetValue(null,!enabled);
        var sock=realPlugin.GetField("windsock_",Any).GetValue(null);
        if(sock!=null)sock.GetType().GetMethod("ApplySetting",Any).Invoke(sock,null);
    }
    void SyncWind(bool special){SetWind(windMode.Value==2||windMode.Value==1&&special);}
    void RestoreWind(){if(windSaved){SetWind(windBefore);windSaved=false;}}
    bool hazardSent;
    void FiveUpdate(){
        TickEight();CheckConvergence();
        if(!guest){if(hazardWarning&&!hazardSent)Bell();hazardSent=hazardWarning;}
        if(Input.GetKeyDown(KeyCode.F6)&&!Room.Visible&&!level.ShowingPauseMenu&&!level.ShowingOptions){panel=!panel;editId=0;placing=false;logQuestion=0;toolsPage=false;}
        if(guest)return;
        SubscribeStats();
        if(AircraftManager.Instance)WatchTraffic();
        if(goTime.Count>48){
            foreach(var old in goTime.Where(entry=>entry.Value<=Time.unscaledTime).Select(entry=>entry.Key).ToArray()){
                goTime.Remove(old);goReason.Remove(old);
            }
        }
        if(!clock.Active||!changed || windMode.Value==0)SyncWind(false);
        else SyncWind(clock.Current==Incident.Winds||clock.Current==Incident.Ocean);
    }
    bool AdvanceClock(float dt){
        if(clock.Active)return clock.Due(dt);
        if(flowPace==4||(enabledEvents.Value&0x7ffffff)==0)return false;
        if(adaptive.Value&&clock.Remaining<=1&&loadDelay<35&&(BusySector()||Crowded())){
            loadDelay+=dt;return false;
        }
        return clock.Due(dt);
    }
    bool NextEvent(){
        loadDelay=0;
        for(int j=0;j<Dispatch.Names.Length*2;j++){
            clock.Begin();
            if((enabledEvents.Value&(1<<(int)clock.Current))!=0 && CanSchedule(clock.Current) && (j>=Dispatch.Names.Length || !adaptive.Value || !CapacityEvent(clock.Current) || !BusySector())){totalEvents++;return true;}
            clock.End();
        }
        return false;
    }
    void ScheduleBreak(){
        practice=false;
        switch(flowPace){
            case 0:clock.Wait(120,240);break;
            case 2:clock.Wait(45,105);break;
            case 3:clock.Wait(25,75);break;
        }
    }
    void Practice(int index){
        if(guest||!Running||index<0||index>=Dispatch.Names.Length)return;
        if(clock.Active)Finish();
        clock.Force((Incident)index);practice=true;totalEvents++;StartIncident();panel=false;
    }
    byte WarningFor(Aircraft a){
        int id=a.GetInstanceID();float until;
        if(goTime.TryGetValue(id,out until)&&until>Time.unscaledTime)return (byte)(10+goReason[id]);
        var all=incidents==null?null:incidents.GetValue(null) as IDictionary;
        var entries=all==null?null:all[a] as IDictionary;
        byte value=0;
        if(entries!=null)foreach(var item in entries.Values){
            var key=item.GetType().GetField("Kind",Any);
            var kind=key==null?"":key.GetValue(item) as string;
            value|=(byte)(kind=="TCAS"?1:kind=="GPWS"?2:4);
        }
        return value;
    }
    void FillFive(Frame f){
        var mgr=TakeoffTaskManager.Instance;
        f.Slots=mgr&&mgr.Aprons!=null?Mathf.Clamp(mgr.Aprons.Count(x=>x&&x.Interactable&&x.gameObject.activeInHierarchy),1,64):4;
        f.WindMode=Mathf.Clamp(windMode.Value,0,2);f.WindOn=windOn;
        f.Landings=arrivals;f.Departures=releases;f.Misses=misses;f.Events=totalEvents;
        FillSignals(f);
    }
 }
}
