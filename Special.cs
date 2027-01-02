using System;
using System.Linq;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    bool SilentFlight(Aircraft a){
        return clock!=null&&clock.Active&&clock.Current==Incident.Radio&&priority==a&&phase==1;
    }
    void StartSpecial(){
        Incident k=clock.Current;
        inspect=clock.Runway;if(Tracing)TraceInfo("KLAX special "+k+" variant "+clock.Variant);
        if(k==Incident.Debris){SelectDebris();return;}
        if(k==Incident.Birds){
            zone=new Vector2(-2.4f-.4f*(clock.Variant%2),clock.Variant<2?1.95f:-2.15f);radius=.48f;
            if(!practice&&!CorridorClear(zone,1.3f,6)){zone.y=-zone.y;if(!CorridorClear(zone,1.3f,6)){Finish();return;}}
        }else if(k==Incident.PresidentialOut){
            inspect=0;split=secured=touchdown=false;
        }else if(Moving(k))MoveSpecial(0);
        else if(k==Incident.Fuel||k==Incident.Engine){
            var mgr=AircraftManager.Instance;mgr.AircraftLandEvent.AddListener(Arrival);
            undo.Add(delegate{if(mgr)mgr.AircraftLandEvent.RemoveListener(Arrival);});
        }
    }
    void SpecialTick(float e){
        var k=clock.Current;
        if(k==Incident.Debris){Debris(e);return;}
        if(k==Incident.Bank){DepartureBank(e);return;}
        if(k==Incident.Birds){
            zone.y+=Mathf.Sin(e*.16f)*Time.deltaTime*.045f/Mathf.Max(.01f,Constants.NormalSpeedTimeScale);
            radius=.48f+.35f*Mathf.Sin(e/clock.Duration*Mathf.PI);
            CheckAirspace(e,false);return;
        }
        if(k==Incident.PresidentialOut){DepartVIP(e);return;}
        if(Moving(k)){MoveSpecial(e);return;}
        if(phase>=2){if(e>=releaseAt)Finish();return;}
        if(phase==1){
            if(!priority){Finish();return;}
            if(k==Incident.Radio&&e>=releaseAt)Finish();
            if(k==Incident.Missed){
                if(priority.state!=Aircraft.State.Landing){Finish();return;}
                if(Vector2.Distance(priority.transform.position,priority.landingStartPoint)<2.9f){
                    var go=realLand==null?null:realLand.GetMethod("GoAround",Any);
                    if(go!=null)go.Invoke(null,new object[]{priority,true,Enum.ToObject(go.GetParameters()[2].ParameterType,0)});
                    else priority.SetFlyHeading(priority.heading);
                    phase=2;releaseAt=e+6;
                }
            }
            return;
        }
        if(e<nextFlight)return;
        nextFlight=e+1;
        var options=AircraftManager.GetAircraft().Where(a=>a&&!a.isVIP&&!a.isEmergency&&!a.inCommand&&a!=Aircraft.CurrentCommandingAircraft&&
            a.commandBehaviour==CommandBehaviour.ReceiveAndFollow&&
            (k==Incident.Engine?a.direction==Aircraft.Direction.Outbound&&a.state==Aircraft.State.Flying&&a.transform.position.magnitude>2.5f&&a.transform.position.magnitude<7:
             k==Incident.Missed?a.state==Aircraft.State.Landing&&a.LandingRunway&&Vector2.Distance(a.transform.position,a.landingStartPoint)>1.7f:
             CanDirect(a)&&a.transform.position.magnitude<(k==Incident.Radio?8:12))).ToArray();
        if(options.Length==0){if(e>30)Finish();return;}
        var flight=options[clock.Variant%options.Length];
        if(k==Incident.Engine){
            var mgr=AircraftManager.Instance;
            if(!mgr.outboundAircraft.Remove(flight))return;
            if(!mgr.inboundAircraft.Contains(flight))mgr.inboundAircraft.Add(flight);
            returnFlight=flight;returnId=flight.GetInstanceID();
            flight.direction=Aircraft.Direction.Inbound;
            flight.HARWCurWP=null;flight.SetFlyHeading(flight.heading);
            // The aircraft remains inbound if the bonus expires in the circuit.
        }
        if(k==Incident.Radio){
            flight.commandBehaviour=CommandBehaviour.Reject;
            undo.Add(delegate{if(flight&&flight.commandBehaviour==CommandBehaviour.Reject)flight.commandBehaviour=CommandBehaviour.ReceiveAndFollow;});
            releaseAt=e+9+clock.Variant;clock.EnsureTime(14);
        }
        priority=flight;targetId=flight.GetInstanceID();phase=1;
        if(Tracing)TraceInfo(k+" assigned "+flight.callsign);
    }
    void DepartVIP(float e){
        if(!changed){
            if(e<9||Busy(strips[0])){if(e>30)Finish();return;}
            var r=strips[0];bool west=Mathf.Abs(Mathf.DeltaAngle(LiveWind(),277))<=90;
            Vector2 a=r.TakeoffStart.transform.position,b=r.TakeoffEnd.transform.position;
            threshold=(a.x>b.x)==west?a:b;
            roll=Vector2.Distance(a,b);axis=((Vector2)r.transform.position-threshold).normalized;
            side=new Vector2(-axis.y,axis.x);
            if(!practice){
                for(int j=-1;j<=1;j++)if(!CorridorClear(threshold-axis*(j==0?0:5.51f)+side*(j*3.31f),1.44f,3)){
                    if(e>30)Finish();return;
                }
            }
            Change(r,true,true,true,true);vipRelease=undo[undo.Count-1];changed=true;departAt=e;
            phase=1;generated=3;clock.EnsureTime(85);
        }
        float t=e-departAt;
        float dist=t<10?roll*t*t/100:roll+(t-10)*.29f;
        tracks[0]=threshold+axis*dist;
        headings[0]=axis;protectedRadius[0]=Mathf.Lerp(.48f,1.13f,t/14);
        for(int j=1;j<3;j++){
            float sign=j==1?1:-1;
            float gap=1.15f+Mathf.Max(0,12-t)*.18f+Mathf.Max(0,t-34)*.06f;
            tracks[j]=tracks[0]-axis*(.95f+Mathf.Max(0,12-t)*.38f)+side*gap*sign;
            headings[j]=t<12?(axis-side*.4f*sign).normalized:(axis+side*sign*(t>34?.21f:0)).normalized;
            protectedRadius[j]=.72f;
        }
        CheckAirspace(t,true);
        if(vipRelease!=null && t>=10){
            bool clear=true;
            for(int j=0;j<3;j++)if(Vector2.Dot(tracks[j]-threshold,axis)-protectedRadius[j]<roll+1.5f)clear=false;
            if(clear){undo.Remove(vipRelease);vipRelease();vipRelease=null;Record("vip runway clear");}
        }
        if(Mathf.Abs(tracks[0].x)>26)Finish();
    }
 }
}
