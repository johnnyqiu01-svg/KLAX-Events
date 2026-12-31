using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    string mode,peers;
    float retry;
    SteamLink link;
    bool guest,networkError,guestReady;
    long shift;
    int serial,selectedPlane;
    float nextFrame,received=-100;
    Frame remote;
    CanvasGroup localHud;
    float oldAlpha;
    bool oldRaycasts;
    readonly Dictionary<int,float> orders=new Dictionary<int,float>();
    bool Running {get{return !level.ShowingPauseMenu && !level.ShowingOptions && Time.timeScale>0 && AircraftManager.Instance &&
        level.state==Level03Manager.State.S8NormalGameplay && !wasChoosing && !(UpgradeManager.Instance && UpgradeManager.Instance.HasShowingUpgradePanel);}}
    bool windChecked;
    void FindGuestWind(){
        windChecked=true;
        try{
            var real=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>a.GetType("MiniRealisticAirways.Plugin")!=null);
            if(real==null)return;
            var sock=real.GetType("MiniRealisticAirways.Plugin").GetField("windsock_",Any);
            if(sock==null)return;
            var obj=sock.GetValue(null);if(obj==null)return;
            var field=obj.GetType().GetField("windDirection_",Any);
            if(field==null||field.FieldType!=typeof(float))return;
            var prev=field.GetValue(obj);
            windSock=obj;bearing=field;
            undo.Add(delegate{field.SetValue(obj,prev);windSock=null;bearing=null;});
        }catch(Exception e){Logger.LogWarning(e.Message);}
    }
    void StartStation(){
        mode=Room.Mode;peers=null;
        if(mode=="solo")return;
        guest=mode=="guest";
        if(!guest && mode!="host"){networkError=true;return;}
        shift=DateTime.UtcNow.Ticks;
        RefreshLink();
    }
    void RefreshLink(){
        string next=Room.Peers;
        if(next==peers && !networkError)return;
        if(networkError && Time.realtimeSinceStartup<retry)return;
        retry=Time.realtimeSinceStartup+3;
        CloseLink();peers=next;
        networkError=guest && string.IsNullOrEmpty(peers);
        if(string.IsNullOrEmpty(peers))return;
        try{link=new SteamLink(peers,guest);networkError=false;Logger.LogInfo("Steam station "+mode+" ready.");}
        catch(Exception e){NetworkFailed(e);}
    }
    void NetworkFailed(Exception e){
        Logger.LogWarning("Steam station unavailable. "+e.Message);
        networkError=true;
        CloseLink();
    }
    void CloseLink(){
        if(link!=null){var old=link;link=null;try{old.Dispose();}catch(Exception e){Logger.LogWarning(e.Message);}}
        remote=null;selectedPlane=0;
    }
    void StopStation(){
        CloseLink();orders.Clear();
        if(localHud){localHud.alpha=oldAlpha;localHud.blocksRaycasts=oldRaycasts;localHud=null;}
        windChecked=guest=guestReady=networkError=false;received=-100;serial=0;nextFrame=0;
    }
    void StationUpdate(){
        RefreshLink();
        if(guest){
            if(level.state!=Level03Manager.State.S8NormalGameplay)return;
            // Use the native KLAX terrain and strips as the radar background.
            // This seat has no independent event clock or simulated traffic.
            if(!guestReady && !AircraftManager.Instance)return;
            if(!guestReady){
                guestReady=true;
                // The introduction may have placed local traffic before the
                // shift started. Keep those aircraft out of the passive scope.
                foreach(var a in AircraftManager.GetAircraft())if(a)a.gameObject.SetActive(false);
                foreach(var w in FindObjectsOfType<Waypoint>())if(w)w.gameObject.SetActive(false);
                foreach(var arrow in FindObjectsOfType<IncomingLandingIndicator>())if(arrow)arrow.gameObject.SetActive(false);
                if(level.GuiRT){
                    localHud=level.GuiRT.GetComponent<CanvasGroup>();
                    if(!localHud)localHud=level.GuiRT.gameObject.AddComponent<CanvasGroup>();
                    oldAlpha=localHud.alpha;oldRaycasts=localHud.blocksRaycasts;
                }
            }
            if(!level.ShowingPauseMenu && !level.ShowingOptions){
                if(Time.timeScale!=0)TimeManager.Instance.Pause(false);
                if(localHud){localHud.alpha=0;localHud.blocksRaycasts=false;}
            }else if(localHud){localHud.alpha=oldAlpha;localHud.blocksRaycasts=oldRaycasts;}
        }
        if(link==null)return;
        try{
            link.Poll(guest,Receive);
            if(guest){
                if(remote!=null && !Connected)selectedPlane=0;
                if(Connected){
                    cam.orthographicSize=Mathf.Max(remote.HalfHeight,remote.HalfWidth/cam.aspect);
                    cam.transform.position=new Vector3(remote.X,remote.Y,cam.transform.position.z);
                }
            }else if(AircraftManager.Instance && level.state==Level03Manager.State.S8NormalGameplay && link.Count>0 && Time.realtimeSinceStartup>=nextFrame){
                nextFrame=Time.realtimeSinceStartup+.1f;
                link.Send(Wire.Encode(Capture()));
            }
        }catch(Exception e){NetworkFailed(e);}
    }
    bool Connected {get{return remote!=null && Time.realtimeSinceStartup-received<3;}}
    Notice LocalNotice(){
        var n=new Notice{Kind=clock.Active?(int)clock.Current:(intro>0?-1:-2),Points=points,Warn=hazardWarning,Count=generated};
        for(int i=0;i<4;i++){
            if(strips[i].DisableTakeoffStart)n.Departures|=1<<(2*i);
            if(strips[i].DisableTakeoffEnd)n.Departures|=2<<(2*i);
        }
        if(!clock.Active)return n;
        n.Variant=clock.Variant;
        float e=clock.Duration-clock.Remaining;
        n.Seconds=Mathf.CeilToInt(clock.Remaining);
        if(n.Kind>=6){ExtraNotice(ref n,e);return n;}
        switch(clock.Current){
          case Incident.Presidential:
            n.Strip=operation=="24R"?0:1;
            n.Seconds=Mathf.CeilToInt(Mathf.Max(0,departAt+travel+2*roll*travel/startDistance+2-e));
            n.Stage=secured?4:touchdown?3:split?2:generated==3?1:0;
            n.Delay=Mathf.CeilToInt(Mathf.Max(0,departAt-e));break;
          case Incident.Rush:
            if(generated<4 && nextFlight<clock.Duration)n.Delay=Mathf.CeilToInt(Mathf.Max(0,nextFlight-e));break;
          case Incident.Wildfire:n.Stage=e<26?0:clock.Remaining<18?2:1;break;
          default:
            n.Strip=inspect;n.Delay=Mathf.CeilToInt(Mathf.Max(0,10-e));n.Stage=changed?2:e<10?0:1;break;
        }
        return n;
    }
    int Closed(){
        int bits=0;
        for(int i=0;i<4;i++){
            if(strips[i].DisablePILSStart)bits|=1<<(2*i);
            if(strips[i].DisablePILSEnd)bits|=2<<(2*i);
        }
        return bits;
    }
    static bool CanDirect(Aircraft a){return a && a.direction==Aircraft.Direction.Inbound &&
        a.state==Aircraft.State.Flying && !a.inCommand && a!=Aircraft.CurrentCommandingAircraft;}
    Frame Capture(){
        var f=new Frame{Shift=shift,Seq=++serial,Closed=Closed(),Paused=!Running,Alert=LocalNotice(),
            Wind=Mathf.RoundToInt(Mathf.Repeat(LiveWind(),360)),X=cam.transform.position.x,Y=cam.transform.position.y,HalfHeight=cam.orthographicSize,HalfWidth=cam.orthographicSize*cam.aspect};
        if(f.Alert.Kind==2 && generated==3){
            f.Marks=new Track[3];
            for(int i=0;i<3;i++)f.Marks[i]=new Track{X=tracks[i].x,Y=tracks[i].y,
              Angle=Mathf.Atan2(headings[i].x,headings[i].y)*Mathf.Rad2Deg,Radius=protectedRadius[i]};
        }else if(radius>0||Moving((Incident)f.Alert.Kind))f.Marks=new[]{new Track{Angle=markBearing,X=zone.x,Y=zone.y,Radius=radius}};
        f.Planes=AircraftManager.GetAircraft().Where(a=>a && a.state!=Aircraft.State.TouchedDown && a.state!=Aircraft.State.Crashed)
            .Take(64).Select(a=>new Track{Id=a.GetInstanceID(),Call=a.callsign,X=a.transform.position.x,Y=a.transform.position.y,Angle=a.heading,
              State=CanDirect(a)?1:a.state==Aircraft.State.Landing?2:a.direction==Aircraft.Direction.Outbound?3:0}).ToArray();
        return f;
    }
    void Receive(SteamLink.Peer p,byte[] b){
        if(guest){
            var f=Wire.Decode(b);
            if(f==null||remote!=null&&(remote.Shift>f.Shift||remote.Shift==f.Shift&&remote.Seq>=f.Seq))return;
            if(remote==null||remote.Shift!=f.Shift)selectedPlane=0;
            remote=f;received=p.Seen=Time.realtimeSinceStartup;
            if(selectedPlane!=0 && !f.Planes.Any(t=>t.Id==selectedPlane&&t.State==1))selectedPlane=0;
            hazardWarning=f.Alert.Warn;radius=0;
            if(windSock==null && !windChecked)FindGuestWind();
            if(windSock!=null && bearing!=null)bearing.SetValue(windSock,(float)f.Wind);
            if(f.Marks.Length==1){zone=new Vector2(f.Marks[0].X,f.Marks[0].Y);radius=f.Marks[0].Radius;markBearing=f.Marks[0].Angle;}
            if(f.Marks.Length==3){
                touchdown=f.Alert.Stage>=3;secured=f.Alert.Stage>=4;
                for(int i=0;i<3;i++){
                    var t=f.Marks[i];tracks[i]=new Vector2(t.X,t.Y);protectedRadius[i]=t.Radius;
                    headings[i]=new Vector2(Mathf.Sin(t.Angle*Mathf.Deg2Rad),Mathf.Cos(t.Angle*Mathf.Deg2Rad));
                }
            }
            return;
        }
        if(!p.Active||!Running||Time.realtimeSinceStartup<p.NextOrder)return;
        var q=Wire.Command(b);
        if(!Wire.Fresh(q,shift,serial,p.Last))return;
        p.Last=q.Seq;p.NextOrder=Time.realtimeSinceStartup+.25f;
        float last;
        if(orders.TryGetValue(q.Id,out last) && Time.realtimeSinceStartup-last<1)return;
        var a=AircraftManager.GetAircraft().FirstOrDefault(x=>CanDirect(x)&&x.GetInstanceID()==q.Id);
        if(!a || Aircraft.CurrentCommandingAircraft)return;
        if(q.Order==0)a.SetFlyHeading(q.Value);
        else{
            var runway=strips[q.Value];
            var mouse=typeof(Aircraft).GetField("MousePos",Any);
            if(mouse==null)return;
            var prev=mouse.GetValue(a);
            try{
                mouse.SetValue(a,a.transform.position);
                bool start=a.GetClosestRunwayPoint(runway)==(Vector2)runway.PILSStart.position;
                if(start?runway.DisablePILSStart:runway.DisablePILSEnd)return;
                a.TrySetupLanding(runway,true);
            }finally{mouse.SetValue(a,prev);}
        }
        orders[q.Id]=Time.realtimeSinceStartup;
    }
    void Issue(int order,int value){
        if(link==null||!Connected||remote.Paused||selectedPlane==0)return;
        try{link.Send(Wire.Encode(new Request{Shift=remote.Shift,Seq=remote.Seq,Id=selectedPlane,Order=order,Value=value}),true);}
        catch(Exception e){NetworkFailed(e);}
        selectedPlane=0;
    }
 }
}
