using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    bool hasDetails;
    bool ScopeReady {get{return guestReady&&Connected&&hasDetails;}}
    float hideControlsUntil,orbitSeconds;
    bool YieldControls(){
        float s=Mathf.Clamp(Mathf.Min(Screen.width/1280f,Screen.height/720f),.85f,3f);
        foreach(var t in remote.Planes){
            if(t.State==4||t.State==7)continue;
            var p=Plot(t);
            if(p.x<160*s&&p.y>Screen.height-238*s){hideControlsUntil=Time.unscaledTime+.4f;return true;}
        }
        return dragId!=0||Time.unscaledTime<hideControlsUntil;
    }
    static bool VisibleFix(Waypoint w){
        // MRA can hide the source marker while using a separate visual.
        if(w is PlaceableWaypoint||w is WaypointAutoHover||w is WaypointAutoLanding)
            return w.Interactable&&!w.Invisible;
        Waypoint destination;
        return w.Interactable&&!w.Invisible||WaypointManager.Instance&&
            WaypointManager.Instance.TryGetWaypoint(w.colorCode,w.shapeCode,out destination)&&destination==w;
    }
    static bool CanTransition(int from,int to,int order){
        return from==to||from==5&&to==3&&(order==0||order==2||order==3||order==6);
    }
    static int RefuseTurn(Aircraft a){
        if(a.aircraftVoiceAndSubtitles)a.aircraftVoiceAndSubtitles.PlayAngleTooSteep();
        return 15;
    }
    static readonly FieldInfo actionField=Optional("AircraftAltitude","tcasAction_");
    static object directLevel;
    static void ManualBegin(object __instance,out object __state){
        __state=directLevel;directLevel=__instance;
    }
    static void ManualEnd(object __state){directLevel=__state;}
    static bool AllowLevel(object __instance){
        if(!OurSector(currentSector)||actionField==null||ReferenceEquals(directLevel,__instance))return true;
        int action=Convert.ToInt32(actionField.GetValue(__instance));
        return action!=1&&action!=2;
    }
    static readonly FieldInfo manualField=Optional("SafetyDirector+Incident","Manual");
    static byte AdvisoryCode(Aircraft plane,int action){
        if(action==1||action==2)return (byte)action;
        if(manualField==null||incidents==null||!plane)return 0;
        var map=incidents.GetValue(null) as System.Collections.IDictionary;
        if(map==null||map.Count==0)return 0;
        var own=map[plane] as System.Collections.IDictionary;
        if(own==null)return 0;
        foreach(System.Collections.DictionaryEntry e in own){
            var key=e.Key as string;
            if(key==null||!key.StartsWith("TCAS:",StringComparison.Ordinal))continue;
            if((bool)manualField.GetValue(e.Value))return 3;
            int other;
            if(!int.TryParse(key.Substring(5),out other))continue;
            foreach(Aircraft peer in map.Keys)if(peer&&peer.GetInstanceID()==other){
                var pair=map[peer] as System.Collections.IDictionary;
                var opposite=pair==null?null:pair["TCAS:"+plane.GetInstanceID()];
                if(opposite!=null&&(bool)manualField.GetValue(opposite))return 3;
            }
        }
        return 0;
    }
    static int DeliveredCount(){
        var s=currentSector;
        return s&&s.guest?(s.ScopeReady?s.remote.Delivered:0):GameDataWhiteBoard.GetAircraftNumber();
    }
    static IEnumerable<CodeInstruction> GuestCount(IEnumerable<CodeInstruction> instructions){
        var m=AccessTools.Method(typeof(GameDataWhiteBoard),"GetAircraftNumber");
        foreach(var op in instructions){
            if(op.Calls(m))op.operand=AccessTools.Method(typeof(Sector),"DeliveredCount");
            yield return op;
        }
    }
    static ConfigEntry<int> demandIn,demandOut;
    static ConfigEntry<bool> eventTones;
    bool difficultyPage;
    int flowIn=100,flowOut=100,flowPace=1;
    static int LowGap(int n){return n==0?120:n==2?45:n==3?25:n==4?0:Mathf.Clamp(restMin,5,3600);}
    static int HighGap(int n){return n==0?240:n==2?105:n==3?75:n==4?0:Mathf.Clamp(restMax,LowGap(n),3600);}
    static int Rate(ConfigEntry<int> demand){return Mathf.Clamp(demand.Value,50,150);}
    static string Rates(int arr,int dep,int min,int max){
        return "ARR "+arr+"%    DEP "+dep+"%    /    "+(max==0?"OFF":min+"–"+max+" s");
    }
    internal static string Profile(){return Rates(Rate(demandIn),Rate(demandOut),LowGap(pace.Value),HighGap(pace.Value));}
    static float DemandIn(float seconds){return OurSector(currentSector)?seconds*(100f/currentSector.flowIn):seconds;}
    static float DemandOut(float seconds){return OurSector(currentSector)?seconds*(100f/currentSector.flowOut):seconds;}
    static IEnumerable<CodeInstruction> Demand(IEnumerable<CodeInstruction> instructions){
        var ops=new List<CodeInstruction>(instructions);
        var calls=new Dictionary<int,MethodInfo>();
        for(int i=1;i<ops.Count;i++){
            var field=ops[i].operand as FieldInfo;
            if(ops[i].opcode!=OpCodes.Stfld||field==null||!ops[i-1].Calls(AccessTools.Method(typeof(AnimationCurve),"Evaluate")))continue;
            if(field.Name=="generateInboundAircraftInterval"||field.Name=="generateOutboundAircraftInterval")
                calls[i]=AccessTools.Method(typeof(Sector),field.Name.Contains("Inbound")?"DemandIn":"DemandOut");
        }
        if(calls.Count!=2)throw new InvalidOperationException("Unknown KLAX generation profile");
        for(int i=0;i<ops.Count;i++){
            if(calls.ContainsKey(i))yield return new CodeInstruction(OpCodes.Call,calls[i]);
            yield return ops[i];
        }
    }
    static void PrepareEight(Harmony h,ConfigFile c){
        SetupPace(c);
        demandIn=c.Bind("Shift","Arrivals",100,"Scheduled arrival demand in percent, 50 to 150.");
        demandOut=c.Bind("Shift","Departures",100,"Scheduled waiting flights in percent, 50 to 150.");
        eventTones=c.Bind("Display","EventCues",true,"Local event notifications.");
        try{
            var iterator=AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(Level03Manager),"S8Coroutine"));
            h.Patch(iterator,transpiler:new HarmonyMethod(typeof(Sector),"Demand"));
        }catch(Exception e){Logger.LogWarning("Demand rates unavailable "+e.Message);}
        try{
            h.Patch(AccessTools.Method(typeof(AircraftCountUI),"Update"),transpiler:new HarmonyMethod(typeof(Sector),"GuestCount"));
            if(actionField==null)return;
            h.Patch(AccessTools.Method(actionField.DeclaringType,"SetManualTarget"),prefix:new HarmonyMethod(typeof(Sector),"ManualBegin"),finalizer:new HarmonyMethod(typeof(Sector),"ManualEnd"));
            Patch(h,actionField.DeclaringType,"SetTargetAltitude","AllowLevel");
            h.Patch(AccessTools.Method(actionField.DeclaringType,"ReplaceAltitudeCommand"),postfix:new HarmonyMethod(typeof(Sector),"ChangedLevel"));
        }catch(Exception e){Logger.LogWarning("Level or count integration unavailable "+e.Message);}
    }
    static readonly int[] demandRates={75,100,115,125};
    internal static void CyclePreset(){
        int i=Array.IndexOf(demandRates,Rate(demandIn));
        if(demandIn.Value!=demandOut.Value||i!=pace.Value)i=0;
        ChooseRate((i+1)%4);
    }
    static void ChooseRate(int i){demandIn.Value=demandOut.Value=demandRates[i];pace.Value=i;}
    void Difficulty(){
        Fit(new Rect(18,76,630,28),E(0)+"   /   "+(guest?Rates(remote.Inbound,remote.Outbound,remote.GapMin,remote.GapMax):Rates(flowIn,flowOut,LowGap(flowPace),HighGap(flowPace))),title);
        if(!guest){
            Fit(new Rect(18,112,630,24),E(1)+"   /   "+Profile(),caption);
            for(int i=0;i<4;i++)
                if(Tile(18+158*i,146,154,E(i+2)+"  "+demandRates[i]+"%",Rate(demandIn)==demandRates[i]&&Rate(demandOut)==demandRates[i]&&pace.Value==i))ChooseRate(i);
            for(int i=0;i<2;i++){
                var entry=i==0?demandIn:demandOut;int x=18+316*i;
                if(Tile(x,194,55,"−"))entry.Value=Math.Max(50,Rate(entry)-5);
                Fit(new Rect(x+55,194,198,31),(i==0?"ARR ":"DEP ")+Rate(entry)+"%",title);
                if(Tile(x+253,194,55,"+"))entry.Value=Math.Min(150,Rate(entry)+5);
            }
            if(Tile(18,242,625,L(14)+"     "+(pace.Value==4?L(11):LowGap(pace.Value)+"–"+HighGap(pace.Value)+" s")))pace.Value=(Mathf.Clamp(pace.Value,0,4)+1)%5;
        }
        PaceButtons();
        if(Tile(18,288,309,E(6)+"   "+L(eventTones.Value?13:11),eventTones.Value))eventTones.Value=!eventTones.Value;
        if(Tile(18,371,625,Ui.T("Back")))difficultyPage=false;
    }
    void FillEight(Frame f){
        f.Delivered=GameDataWhiteBoard.GetAircraftNumber();f.Inbound=flowIn;f.Outbound=flowOut;
        f.GapMin=LowGap(flowPace);f.GapMax=HighGap(flowPace);f.WX=weatherPhase;f.Engine=returnId;
    }
    void DrawOrbit(FixInfo f,Vector2 p,float s){
        float direction=f.Heading==1?1:-1;
        float phase=orbitSeconds*direction*1.7f;
        for(int i=0;i<24;i++){
            float a=i*Mathf.PI/12;
            Vector2 unit=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var c=new Color(1,1,1,.35f);
            if(i<8*f.Inside)c=Color.white;
            else if(i<8*f.Count)c=Cyan;
            Stroke(p+unit*14*s,p+new Vector2(Mathf.Cos(a+.25f),Mathf.Sin(a+.25f))*14*s,1.7f*s,c);
            if(i%12==0){
                Vector2 v=new Vector2(Mathf.Cos(a+phase),Mathf.Sin(a+phase));
                Icon(p+v*14*s,8*s,5,Color.white,Bearing(direction*new Vector2(-v.y,v.x)));
            }
        }
    }
    // Extend only a truncated prediction which converges on a known next leg.
    // Preserve actual predictor samples when it already contains the turn.
    static List<Vector3> ExtendIntercept(Aircraft a,List<Vector3> line){
        var w=a.HARWNxtWP as Waypoint;
        if(!w&&a.NextWayPoint)w=a.NextWayPoint.GetComponent<Waypoint>();
        if(!w)return line;
        Vector2 fix=w.transform.position,target;
        var leg=w as PlaceableWaypoint;
        if(w is WaypointAutoLanding&&landingThreshold!=null&&landingStrip!=null&&landingStrip.GetValue(w)!=null)
            target=(Vector3)landingThreshold.GetValue(w);
        else if(leg&&leg.HasNextHop()&&leg.GetNextHop())target=leg.GetNextHop().transform.position;
        else return line;
        Vector2 end=line[line.Count-1],prev=line[Mathf.Max(0,line.Count-5)];
        float d=Vector2.Distance(end,fix);
        if(d>2.6f||Vector2.Distance(target,fix)<.3f||d>.06f&&Vector2.Dot((end-prev).normalized,(fix-end).normalized)<.85f)return line;
        var result=new List<Vector3>(line);
        var dir=(end-prev).normalized;
        var next=(target-fix).normalized;
        if(dir.sqrMagnitude<.5f||Vector2.Dot(next,dir)<-.75f)return line;
        float r=Mathf.Min(Mathf.Clamp(a.TurningRadius,.25f,1.6f),Vector2.Distance(fix,target)*.4f);
        var reach=fix+next*(2*r);
        var ctrl=end+dir*(d+r)*.66f;
        for(int j=1;j<=24;j++){
            float t=j/24f,u=1-t;
            result.Add(u*u*u*end+3*t*u*u*ctrl+3*u*t*t*(fix+next*r)+t*t*t*reach);
        }
        return result;
    }
 }
}
