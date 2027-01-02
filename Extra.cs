using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    // Local commendations are intentionally independent of the game's leaderboard.
    int points,phase,awards,completedChecks;
    float releaseAt,gateAt,alertUntil,markBearing;
    Aircraft priority;
    int targetId;
    readonly Dictionary<int,float> straight=new Dictionary<int,float>();
    readonly HashSet<int> tracked=new HashSet<int>();
    readonly HashSet<int> bank=new HashSet<int>();
    bool Moving(Incident k){return k==Incident.Coastal||k==Incident.Rescue||k==Incident.Stadium||k==Incident.Crossing||k==Incident.Catalina||k==Incident.SantaMonica;}
    void ResetExtra(){
        priority=null;targetId=phase=awards=completedChecks=0;
        gateAt=releaseAt=alertUntil=markBearing=0;
        straight.Clear();tracked.Clear();bank.Clear();
    }
    float Elapsed {get{return clock.Duration-clock.Remaining;}}
    void Reward(int count){
        points+=count;awards+=count;
        if(Tracing)TraceInfo("Commendation "+clock.Current+" +"+count+" shift="+points);
    }
    void BeginExtra(){
        if(Tracing)TraceInfo("Begin "+clock.Current+" for "+clock.Duration+"s variant="+clock.Variant);
        var mgr=AircraftManager.Instance;
        inspect=clock.Runway;
        if(clock.Current==Incident.Shore||clock.Current==Incident.Preference){
            foreach(var a in AircraftManager.GetAircraft())if(a&&a.direction==Aircraft.Direction.Outbound)
                tracked.Add(a.GetInstanceID());
        }
        if(clock.Current==Incident.Preference || clock.Current==Incident.Wake ||
            clock.Current==Incident.Medical || clock.Current==Incident.Evening){
            mgr.AircraftLandEvent.AddListener(Arrival);
            undo.Add(delegate{if(mgr)mgr.AircraftLandEvent.RemoveListener(Arrival);});
        }
        if(clock.Current==Incident.Quake){
            inspect=clock.Runway%2;
            if(Busy(strips[inspect])&&!Busy(strips[inspect^1]))inspect^=1;
        }
        if(Moving(clock.Current))MoveSpecial(0);
    }
    void Arrival(Vector2 p,Runway r){
        if(!r||clock==null||!clock.Active)return;
        int index=Array.IndexOf(strips,r);
        if(index<0)return;
        if(clock.Current==Incident.Preference){
            if(index==0||index==3)Reward(1);
            return;
        }
        if(clock.Current==Incident.Evening){
            var plane=AircraftManager.GetAircraft().FirstOrDefault(a=>a&&a.state==Aircraft.State.TouchedDown&&
                a.LandingRunway==r&&Vector2.Distance(a.transform.position,p)<.12f&&bank.Contains(a.GetInstanceID()));
            if(plane&&bank.Remove(plane.GetInstanceID())){
                Reward(1);
                if(plane==priority){priority=null;targetId=0;}
            }
            return;
        }
        if(phase!=1||!priority||priority.state!=Aircraft.State.TouchedDown||
           priority.LandingRunway!=r||Vector2.Distance(priority.transform.position,p)>.15f)return;
        targetId=0;inspect=index;
        if(clock.Current==Incident.Medical||clock.Current==Incident.Fuel||clock.Current==Incident.Engine){
            Reward(3);phase=3;clock.EnsureTime(5);releaseAt=Elapsed+5;
        }else{
            // Do not interrupt aircraft already cleared. Block only new arrivals.
            Change(r,true,true,false,false);
            clock.EnsureTime(18);releaseAt=Elapsed+18;phase=2;
            if(Tracing)TraceInfo("Wake active "+StripNames[index]);
        }
    }
    void ChooseInbound(float elapsed){
        if(phase>=2){if(elapsed>=releaseAt)Finish();return;}
        if(phase==1 && (!priority||strips.All(r=>r.DisablePILSStart&&r.DisablePILSEnd))){Finish();return;}
        if(phase!=0||elapsed<nextFlight)return;
        nextFlight=elapsed+2;
        var candidates=AircraftManager.GetAircraft().Where(a=>CanDirect(a)&&!a.isVIP&&!a.isEmergency&&
            Vector2.Distance(a.transform.position,Vector2.zero)<cam.orthographicSize*cam.aspect)
            .OrderBy(a=>a.transform.position.sqrMagnitude).Take(2).ToArray();
        // Pick a second target only if the trip is comparable to the nearest one.
        bool alternate=candidates.Length==2 && clock.Variant>=2 &&
            candidates[1].transform.position.magnitude<candidates[0].transform.position.magnitude+2;
        priority=candidates.Length==0?null:candidates[alternate?1:0];
        if(priority){targetId=priority.GetInstanceID();phase=1;
            if(Tracing)TraceInfo(clock.Current+" designated "+priority.callsign);}
        else if(elapsed>=30)Finish();
    }
    void DepartureChallenge(float elapsed){
        foreach(var a in AircraftManager.GetAircraft()){
            if(!a||a.direction!=Aircraft.Direction.Outbound||!a.takeOffRunway)continue;
            int id=a.GetInstanceID();
            if(a.state!=Aircraft.State.TakingOff && a.state!=Aircraft.State.Flying)continue;
            if(clock.Current==Incident.Preference){
                if(tracked.Add(id)&&(a.takeOffRunway==strips[1]||a.takeOffRunway==strips[2]))Reward(1);
                continue;
            }
            if(tracked.Contains(id))continue;
            float initial;
            if(!straight.TryGetValue(id,out initial)){
                if(a.takeOffStartPoint.x<=a.takeOffRunway.transform.position.x){tracked.Add(id);continue;}
                straight[id]=initial=a.takeOffRunway.heading;
                if(Mathf.Sin(initial*Mathf.Deg2Rad)>0)straight[id]=initial=(initial+180)%360;
            }
            if(a.state!=Aircraft.State.Flying && a.transform.position.x> -2.85f)continue;
            if(Mathf.Abs(Mathf.DeltaAngle(a.heading,initial))>18){
                tracked.Add(id);alertUntil=elapsed+4;
            }else if(a.transform.position.x<=-2.85f && tracked.Add(id))Reward(1);
        }
        phase=elapsed<alertUntil?2:1;
    }
    void Ocean(float e){
        if(changed){AlignWind();return;}
        if(e<12)return;
        if(strips.Any(Busy) || AircraftManager.GetAircraft().Any(a=>a && (a.state==Aircraft.State.LineUp||a.state==Aircraft.State.TakingOff))){
            phase=1;if(clock.Remaining<35)Finish();return;
        }
        // Two northern strips receive arrivals from the west. Southern
        // departures travel toward the Pacific, on a separate complex.
        for(int i=0;i<4;i++){
            var r=strips[i];
            bool startFromEast=r.PILSStart.position.x>r.PILSEnd.position.x;
            bool departFromEast=r.TakeoffStart.transform.position.x>r.TakeoffEnd.transform.position.x;
            Change(r,i>=2||startFromEast,i>=2||!startFromEast,i<2||!departFromEast,i<2||departFromEast);
        }
        try{BeginWind();}catch(Exception error){Logger.LogWarning(error.Message);}
        changed=true;phase=2;if(Tracing)TraceInfo("Ocean flow active");
    }
    void Quake(float e){
        if(e<9)return;
        if(changed && e>=releaseAt){
            // This incident owns only the current closure.
            undo[undo.Count-1]();undo.RemoveAt(undo.Count-1);
            completedChecks++;changed=false;phase=3;
            gateAt=e+7;
            if(Tracing)TraceInfo("Inspection reopened "+completedChecks);
        }
        if(completedChecks>=2){Finish();return;}
        if(changed || e<gateAt)return;
        if(clock.Remaining<20){Finish();return;}
        if(phase==3){
            inspect=(inspect+2)%4;
            if(Busy(strips[inspect])&&!Busy(strips[inspect^1]))inspect^=1;
        }
        phase=1;
        if(Busy(strips[inspect]))return;
        Change(strips[inspect],true,true,true,true);
        changed=true;phase=2;releaseAt=e+19;
    }
    void Evening(float e){
        // At full zoom a west arrival can need more than 100 seconds
        // just to cross the sector. Keep the entry window short, then
        // allow time for a downwind leg, turn and final approach.
        if(generated<3 && e<64 && e>=nextFlight){
            var traffic=AircraftManager.GetAircraft();
            Aircraft a=null;
            if(Crowded()||traffic.Length>=(adaptive.Value?9:10)){
                a=traffic.Where(p=>CanDirect(p)&&!p.isVIP&&!p.isEmergency&&
                    p.transform.position.x< -3 && !bank.Contains(p.GetInstanceID()) &&
                    Mathf.Abs(p.transform.position.x)<cam.orthographicSize*cam.aspect &&
                    Mathf.Abs(p.transform.position.y)<cam.orthographicSize)
                    .OrderBy(p=>p.transform.position.sqrMagnitude).FirstOrDefault();
                if(a){generated++;if(Tracing)TraceInfo("Evening assigned existing arrival "+a.callsign);}
            }else{
                float y=bankLanes[(generated+clock.Variant)%4];
                a=Spawn(-1,y,null);
            }
            if(a){
                bank.Add(a.GetInstanceID());
                if(generated==1)clock.EnsureTime(Mathf.CeilToInt(cam.orthographicSize*cam.aspect/.25f)+55);
            }
            nextFlight=e+(a?24:4);
        }
        if(!priority && bank.Count>0){
            priority=AircraftManager.GetAircraft().FirstOrDefault(p=>p&&bank.Contains(p.GetInstanceID())&&
                p.state!=Aircraft.State.TouchedDown&&p.state!=Aircraft.State.Crashed);
            targetId=priority?priority.GetInstanceID():0;
        }
        if(e>=64&&!priority&&clock.Remaining>5)Finish();
    }
    void Extra(float e){
        switch(clock.Current){
            case Incident.Evening:Evening(e);break;
            case Incident.Shore:case Incident.Preference:DepartureChallenge(e);break;
            case Incident.Ocean:Ocean(e);break;
            case Incident.Medical:case Incident.Wake:ChooseInbound(e);break;
            case Incident.Quake:Quake(e);break;
            default:MoveSpecial(e);break;
        }
    }
    void ExtraNotice(ref Notice n,float e){
        n.Target=targetId;n.Stage=phase;n.Strip=inspect;
        if(clock.Current==Incident.Preference||clock.Current==Incident.Shore)n.Count=Math.Min(64,awards);
        if(clock.Current==Incident.Quake)n.Count=completedChecks;
        if(clock.Current==Incident.Quake&&phase==3&&completedChecks<2)n.Delay=Mathf.CeilToInt(Mathf.Max(0,gateAt-e));
        else if(releaseAt>e && (clock.Current==Incident.Wake||clock.Current==Incident.Medical||clock.Current==Incident.Quake))
            n.Delay=Mathf.CeilToInt(releaseAt-e);
        else if(phase==0 && (Moving(clock.Current)||clock.Current==Incident.Quake||clock.Current==Incident.Ocean))
            n.Delay=Mathf.CeilToInt(Mathf.Max(0,(clock.Current==Incident.Ocean?12:9)-e));
        if(clock.Current==Incident.Wake && phase==2)n.Seconds=n.Delay;
        if(releaseAt>e&&(clock.Current==Incident.Radio||phase==3&&clock.Current!=Incident.Quake||clock.Current==Incident.Missed&&phase==2))
            n.Seconds=Mathf.CeilToInt(releaseAt-e);
        if(clock.Current==Incident.Quake){
            if(phase==2)n.Seconds=n.Delay;
            else if(phase==3)n.Seconds=n.Delay;
            else if(phase==0)n.Seconds=n.Delay;
        }
        if(clock.Current==Incident.Bank)n.Count=generated;
        if(clock.Current==Incident.Debris&&phase==0)n.Delay=Mathf.CeilToInt(Mathf.Max(0,8-e));
        if(clock.Current==Incident.PresidentialOut&&phase==0)n.Delay=Mathf.CeilToInt(Mathf.Max(0,9-e));
    }

    static readonly float[] bankLanes={-5.4f,3.9f,-1.35f,1.6f};
    static readonly Vector2[] searchSites={new Vector2(-7,-4),new Vector2(-9.4f,1.1f),
        new Vector2(-5.05f,-5.55f),new Vector2(-9.8f,-5.2f)};
    // The host sends the route number with every snapshot, including the preview.
    static Vector2 Route(Incident k,int variant,float t){
        if(variant>=4)t=1-t;
        int lane=variant&3;
        if(k==Incident.Coastal){
            float y=Mathf.Lerp(-8.5f,4.75f,t);
            float x=-2.95f-.36f*lane-.15f*y-.58f*Mathf.Sin(t*5.8f);
            return new Vector2(x,y);
        }
        if(k==Incident.Catalina)return new Vector2(Mathf.Lerp(-2+lane,-6+lane*2,t),Mathf.Lerp(-12,-3,t));
        if(k==Incident.SantaMonica)return new Vector2(Mathf.Lerp(-11,10,t),3.4f+lane*.55f+1.1f*Mathf.Sin(t*6));
        if(k==Incident.Crossing){
            float x=lane<2?1:-1, offset=(lane%2==0?-1.6f:1.6f);
            return Vector2.Lerp(new Vector2(-6.7f*x+offset,7.1f),new Vector2(6.4f*x+offset,-7.5f),t);
        }
        if(k==Incident.Stadium){
            float d=t-.5f;
            return new Vector2(2.7f+(lane<2?5f:2f)*d*d+(lane%2==0?2.8f:-2.8f)*d,Mathf.Lerp(-7.3f,7.3f,t));
        }
        Vector2 center=searchSites[lane];
        if(t<.24f)return Vector2.Lerp(new Vector2(-12.6f,center.y+1.05f),center+Vector2.up*1.05f,t/.24f);
        if(t>.76f)return Vector2.Lerp(center-Vector2.up*1.05f,new Vector2(-12.6f,center.y-1.05f),(t-.76f)/.24f);
        float angle=(t-.24f)/.52f*3*Mathf.PI;
        return center+1.05f*new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
    }
    void MoveSpecial(float e){
        var k=clock.Current;
        float t=Mathf.Clamp01((e-9)/(clock.Duration-9));
        zone=Route(k,clock.Variant,t);
        var delta=Route(k,clock.Variant,t+.002f)-Route(k,clock.Variant,t-.002f);
        markBearing=Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg;
        if(e<9)return;
        if(!safeActivated&&!BeginHazard(SafeMoving(k,0)))return;
        phase=1;
        if(k==Incident.Crossing)return;
        radius=k==Incident.Rescue?Mathf.Lerp(1.3f,.62f,t):.78f;
        CheckAirspace(e-9,false);
    }
    void DrawSpecial(float s,Notice n){
        var k=(Incident)n.Kind;
        if(n.Target!=0){
            Vector2 pos;
            if(guest){
                var a=remote.Planes.FirstOrDefault(x=>x.Id==n.Target);if(a.Id==0)return;
                var mapped=Plot(a);pos=cam.ScreenToWorldPoint(new Vector3(mapped.x,Screen.height-mapped.y,0));
            }else{if(!priority)return;pos=priority.transform.position;}
            var center=ScreenPoint(pos);
            DrawZone(pos,36*s*cam.orthographicSize/Screen.height,k==Incident.Evening?Cyan:Color.yellow);
            bool badge=k==Incident.Medical||k==Incident.Missed||k==Incident.Radio||k==Incident.Fuel;
            Fill(new Rect(center.x-(badge?46:30)*s,center.y+19*s,(badge?76:60)*s,20*s),PanelColor);
            if(badge)MissionIcon(k,center+new Vector2(-36,29)*s,s,n.Stage);
            Fit(new Rect(center.x-30*s,center.y+19*s,60*s,20*s),k==Incident.Wake?"HEAVY":k==Incident.Evening?"PAC":k==Incident.Engine?"ENG":k==Incident.Fuel?"FUEL":k==Incident.Radio?"NORDO":k==Incident.Missed?"GA":"MED",caption);
        }
        if(k==Incident.Shore){
            var gate=ScreenPoint(new Vector2(-2.85f,-2.05f));
            GUI.color=Cyan;Fit(new Rect(gate.x-38*s,gate.y,76*s,22*s),"SHORE",caption);
            GUI.color=Color.white;
        }
        if(k==Incident.Birds){DrawZone(zone,radius,n.Warn?ClosedInk:Gold);Fit(Centered(ScreenPoint(zone),62*s,20*s),"BIRD",caption);return;}
        if(!Moving(k))return;
        var color=n.Warn?new Color(1,.32f,.18f):k==Incident.Crossing?Cyan:new Color(1,.77f,.24f);
        for(int i=0;i<=40;i++){
            var q=ScreenPoint(Route(k,n.Variant,i/40f));
            Fill(new Rect(q.x-s,q.y-s,2*s,2*s),color);
        }
        if(radius>0)DrawZone(zone,radius,color);
        var p=ScreenPoint(zone);
        if(n.Stage==0)Icon(p+new Vector2(Mathf.Sin(markBearing*Mathf.Deg2Rad),-Mathf.Cos(markBearing*Mathf.Deg2Rad))*20*s,12*s,5,color,markBearing);
        var old=GUI.matrix;GUIUtility.RotateAroundPivot(markBearing,p);
        if(k==Incident.Stadium){
            if(!falcon)falcon=Mark(1);
            GUI.color=color;GUI.DrawTexture(new Rect(p.x-13*s,p.y-13*s,26*s,26*s),falcon);
        }else{
            Fill(new Rect(p.x-1*s,p.y-9*s,2*s,20*s),color);
            Fill(new Rect(p.x-4*s,p.y+8*s,8*s,2*s),color);
            if(k==Incident.Rescue||k==Incident.Coastal){
                Fill(new Rect(p.x-3*s,p.y-7*s,6*s,10*s),color);
                GUIUtility.RotateAroundPivot(Time.unscaledTime*400,p);
            }
            Fill(new Rect(p.x-11*s,p.y-2*s,22*s,3*s),color);
        }
        GUI.matrix=old;
        var label=new Rect(p.x-24*s,p.y+15*s,48*s,18*s);
        Fill(label,PanelColor);Fit(label,k==Incident.Coastal?"HELI":k==Incident.Rescue?"SAR":k==Incident.Crossing?"VFR":k==Incident.Catalina?"AVX":k==Incident.SantaMonica?"SMO":"SHOW",caption);
    }
 }
}
