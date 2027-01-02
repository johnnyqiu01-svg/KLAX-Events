using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

namespace KLAX {
 public sealed partial class Sector {
    long latestShift;
    int latestFrame,refusedEnd=-1;
    float flashUntil,detailRequest,recoveredUntil;
    bool waitingDetails,linkWasSlow;
    readonly Dictionary<int,int> pointerOrder=new Dictionary<int,int>();
    static readonly string[] causes={
        "accepted","busy","command unavailable","stale task or frame","paused","timeout","closed",
        "approach declined","climb first","radio","editing","invalid","traffic","altitude","speed","turn too tight"
    };
    void ResetCandidate(){
        latestShift=0;latestFrame=0;refusedEnd=-1;
        flashUntil=detailRequest=recoveredUntil=0;
        waitingDetails=linkWasSlow=false;pointerOrder.Clear();
    }
    void RequestDetails(){
        if(!waitingDetails||!guest||link==null||!FreshRadar||Time.realtimeSinceStartup<detailRequest)return;
        detailRequest=Time.realtimeSinceStartup+.55f;
        link.Send(Side(13,remote.Shift,remote.Seq,w=>{}),true);
    }
    void ResendDetails(SteamLink.Peer p){
        if(Time.realtimeSinceStartup<p.NextDetails)return;
        p.NextDetails=Time.realtimeSinceStartup+.4f;
        nextMeta=0;lastMeta=null;metaDue=true;
    }
    void LinkHealth(){
        if(!guest)return;
        float now=Time.realtimeSinceStartup;
        if(now-lastFresh>.72f&&!linkWasSlow){
            linkWasSlow=true;
            if(Logging)Record("radar gap after="+latestFrame);
        }
        if(linkWasSlow&&FreshRadar){
            linkWasSlow=false;recoveredUntil=now+1.4f;
            waitingDetails=true;detailRequest=0;
            if(Logging)Record("radar recovered seq="+remote.Seq);
        }
    }
    static Vector2 PointerAt(CursorState c,float now){
        if(c.Duration<=0)return c.Point;
        return Vector2.Lerp(c.From,c.Point,Mathf.Clamp01((now-c.Arrived)/c.Duration));
    }
    void RejectEnd(int end){
        if(end<0||end>7)return;
        refusedEnd=end;flashUntil=Time.unscaledTime+1.05f;
    }
    void RefusalCue(float s){
        if(refusedEnd<0||Time.unscaledTime>=flashUntil)return;
        var p=EndPoint(refusedEnd,true);
        var a=AlongEnd(refusedEnd);
        Vector2 v=new Vector2(-a.y,a.x);
        Color color=Gold;color.a=Mathf.Clamp01((flashUntil-Time.unscaledTime)*3);
        var center=p-a*12*s;
        for(int i=-1;i<=1;i+=2)Stroke(center+v*(10*s*i)-a*6*s,center+v*(10*s*i)+a*6*s,2*s,color);
        var label=Centered(center-a*29*s,40*s,16*s);
        Fill(label,PanelColor);GUI.color=color;Fit(label,EndName(refusedEnd),caption);GUI.color=Color.white;
    }
    // A short second tap should never produce a vector through the control tray.
    static bool Deliberate(Vector2 from,Vector2 to,float scale){
        float pixels=Mathf.Clamp(9*scale,7,22);
        return (from-to).sqrMagnitude>pixels*pixels;
    }
    bool Crowded(){
        if(!adaptive.Value||practice)return false;
        int n=picture.Count;
        if(n>=9)return true;
        int queued=0,free=0;
        var mgr=TakeoffTaskManager.Instance;
        if(mgr&&mgr.Aprons!=null)foreach(var bay in mgr.Aprons)if(bay){
            if(bay.isOccupied||bay.takeoffTask)queued++;else free++;
        }
        return n+queued>=11||queued>=2&&free<2||n>=7&&(heldStrips|occupiedStrips)==15;
    }
    bool CorridorClear(Vector2 center,float radius,float seconds){
        foreach(var a in picture){
            if(!a||a.OnTheGround||a.state==Aircraft.State.Crashed)continue;
            Vector2 p=a.transform.position;
            if((p-center).sqrMagnitude<radius*radius)return false;
            float rad=a.heading*Mathf.Deg2Rad;
            var v=new Vector2(Mathf.Sin(rad),Mathf.Cos(rad))*a.speed*Aircraft.SpeedScale;
            if((p+v*seconds-center).sqrMagnitude<radius*radius)return false;
        }
        return true;
    }
    bool SafeFormation(float advance){
        // Same eased flight and escort offsets as Formation(), sampled through entry.
        for(int j=0;j<=12;j++){
            float t=Mathf.Min(peel*.9f,j);
            float v=1-t/peel,w=v*(1-v);
            Vector2 p=threshold-axis*(startDistance*(1-t/travel))+side*(entryOffset*v*v*v*(10+v*(6*v-15)));
            var h=(axis*(startDistance/travel)-side*(30*entryOffset*w*w/peel)).normalized;
            var wing=p-h*1.03f;var normal=new Vector2(-h.y,h.x)*1.35f;
            if(!CorridorClear(p,1.54f,t+advance)||!CorridorClear(wing+normal,1.12f,t+advance)||!CorridorClear(wing-normal,1.12f,t+advance))return false;
        }
        return true;
    }
    bool SafeMoving(Incident k,float warning){
        if(practice||k==Incident.Crossing)return true;
        for(int j=0;j<=6;j++){
            var p=Route(k,clock.Variant,j/(clock.Duration-9f));
            if(!CorridorClear(p,k==Incident.Rescue?1.65f:1.13f,warning+j))return false;
        }
        return true;
    }
    bool safeActivated;
    bool BeginHazard(bool clear){
        if(safeActivated||practice)return true;
        if(!clear){Record("deferred "+clock.Current+" entry occupied");Finish();return false;}
        safeActivated=true;return true;
    }
    // Use the game's own trajectory and rollout times. Do not waive crossing,
    // uncertain, opposite-direction or catching-up traffic.
    static FieldInfo forecastPlane,forecastTouch,forecastClear,forecastLands,forecastVelocity;
    static void WatchForecast(Harmony h){
        var type=Real("ApproachConflictProtection");
        if(type==null)return;
        var row=type.GetNestedType("Forecast",Any);
        if(row==null)return;
        forecastPlane=row.GetField("Aircraft",Any);forecastTouch=row.GetField("TouchAt",Any);
        forecastClear=row.GetField("ClearAt",Any);forecastLands=row.GetField("WillTouchdown",Any);
        forecastVelocity=row.GetField("Velocity",Any);
        if(forecastPlane!=null&&forecastPlane.FieldType==typeof(Aircraft)&&forecastTouch!=null&&forecastTouch.FieldType==typeof(float)&&
           forecastClear!=null&&forecastClear.FieldType==typeof(float)&&forecastLands!=null&&forecastLands.FieldType==typeof(bool)&&
           forecastVelocity!=null&&forecastVelocity.FieldType==typeof(float))
            Monitor(h,type,"Conflict","ReviewSpacing",true);
    }
    static bool ClearInTrail(float separation,float cross,float leadSpeed,float followSpeed,float leadClear,float followTouch){
        return separation>=1.64f&&cross<.13f&&followSpeed>0&&leadSpeed>=followSpeed&&
            leadClear>0&&followTouch>leadClear+1.5f&&followTouch<120;
    }
    static void ReviewSpacing(object[] __args,ref bool __result){
        var s=currentSector;
        if(!__result||!OurSector(s)||__args.Length!=2)return;
        object x=__args[0],y=__args[1];
        if(!forecastPlane.DeclaringType.IsInstanceOfType(x)||!forecastPlane.DeclaringType.IsInstanceOfType(y))return;
        if(!(bool)forecastLands.GetValue(x)||!(bool)forecastLands.GetValue(y))return;
        if((float)forecastTouch.GetValue(x)>(float)forecastTouch.GetValue(y)){var z=x;x=y;y=z;}
        var a=(Aircraft)forecastPlane.GetValue(x);var b=(Aircraft)forecastPlane.GetValue(y);
        if(!a||!b||a==b||!a.LandingRunway||a.LandingRunway!=b.LandingRunway||
           a.state!=Aircraft.State.Landing||b.state!=Aircraft.State.Landing||
           (a.landingStartPoint-b.landingStartPoint).sqrMagnitude>.01f||a.isVIP||b.isVIP||a.isEmergency||b.isEmergency)return;
        Vector2 start=a.landingStartPoint,dir=((Vector2)a.LandingRunway.transform.position-start).normalized;
        Vector2 side=new Vector2(dir.y,-dir.x),lead=start-(Vector2)a.transform.position,trail=start-(Vector2)b.transform.position;
        float heading=Mathf.Atan2(dir.x,dir.y)*Mathf.Rad2Deg;
        if(Mathf.Abs(Mathf.DeltaAngle(a.heading,heading))>3||Mathf.Abs(Mathf.DeltaAngle(b.heading,heading))>3||
           Vector2.Dot(lead,dir)<=0||b.targetSpeed>a.targetSpeed)return;
        float sep=Vector2.Dot(trail-lead,dir);
        float cross=Mathf.Max(Mathf.Abs(Vector2.Dot(lead,side)),Mathf.Abs(Vector2.Dot(trail,side)));
        float clear=(float)forecastClear.GetValue(x),touch=(float)forecastTouch.GetValue(y);
        if(!ClearInTrail(sep,cross,(float)forecastVelocity.GetValue(x),(float)forecastVelocity.GetValue(y),clear,touch))return;
        __result=false;
        if(Logging&&Time.unscaledTime>s.lastForecastNote){s.lastForecastNote=Time.unscaledTime+1;s.Record("in trail spacing="+sep.ToString("F2")+" time margin="+(touch-clear).ToString("F2"));}
    }
    float lastForecastNote;
 }
}