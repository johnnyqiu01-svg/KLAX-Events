using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    string mode,peers;
    float retry,nextHide;
    SteamLink link;
    Action<SteamLink.Peer,byte[]> receiver;
    bool guest,networkError,guestReady;
    long shift;
    int serial,selectedPlane;
    float nextFrame,received=-100;
    Frame remote;
    CanvasGroup localHud;
    float oldAlpha;
    bool oldRaycasts;
    readonly Dictionary<int,float> orders=new Dictionary<int,float>();
    bool Running {get{return !ReportPaused && !level.ShowingPauseMenu && !level.ShowingOptions && Time.timeScale>0 && AircraftManager.Instance &&
        level.state==Level03Manager.State.S8NormalGameplay && !wasChoosing && !(UpgradeManager.Instance && UpgradeManager.Instance.HasShowingUpgradePanel);}}
    // Keep the native indicators and the game's localized date, while the
    // independent traffic, interactive time controls and local queue stay hidden.
    static readonly System.Reflection.FieldInfo handField=typeof(ClockController).GetField("clockHandTransform",Any);
    static readonly System.Reflection.FieldInfo faceField=typeof(ClockController).GetField("clockBodyTransform",Any);
    static readonly System.Reflection.FieldInfo dateField=typeof(ClockController).GetField("dateText",Any);
    Transform guestHand;
    TMPro.TMP_Text guestDate;
    int shownDay;
    string shownLocale;
    void ShowIndicator(Component item){
        if(!item||!localHud||!item.transform.IsChildOf(localHud.transform)||item.transform==localHud.transform)return;
        var group=item.GetComponent<CanvasGroup>();
        bool added=!group;
        if(added)group=item.gameObject.AddComponent<CanvasGroup>();
        bool ignore=group.ignoreParentGroups,click=group.blocksRaycasts,active=group.interactable;
        // A disabled Selectable fades its target even when the canvas is fully
        // visible. Keep the indicators read-only but retain their normal tint.
        foreach(var button in item.GetComponentsInChildren<UnityEngine.UI.Selectable>(true)){
            if(button.transition!=UnityEngine.UI.Selectable.Transition.ColorTint)continue;
            var original=button.colors;
            var passive=original;
            passive.disabledColor=original.normalColor;
            button.colors=passive;
            undo.Add(delegate{if(button)button.colors=original;});
        }
        group.ignoreParentGroups=true;group.blocksRaycasts=false;group.interactable=false;
        undo.Add(delegate{
            if(!group)return;
            if(added)Destroy(group);
            else{group.ignoreParentGroups=ignore;group.blocksRaycasts=click;group.interactable=active;}
        });
    }
    void GuestInstruments(){
        var counter=FindObjectOfType<AircraftCountUI>();
        if(counter)ShowIndicator(counter);
        var c=ClockController.Instance;
        if(c&&handField!=null&&faceField!=null&&dateField!=null){
            guestHand=handField.GetValue(c) as Transform;
            guestDate=dateField.GetValue(c) as TMPro.TMP_Text;
            ShowIndicator(faceField.GetValue(c) as Transform);
            ShowIndicator(guestHand);ShowIndicator(guestDate);
        }
        if(!windChecked)FindGuestWind();
        if(windSock!=null&&windOn){
            var field=windSock.GetType().GetField("windsockRectTransform_",Any);
            if(field!=null){ShowIndicator(field.GetValue(windSock) as Component);windIndicatorSet=true;}
        }
    }
    void SyncInstruments(){
        if(remote==null)return;
        if(guestHand)guestHand.eulerAngles=new Vector3(0,0,remote.Hand);
        if(!guestDate||remote.Day==0)return;
        var locale=UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;
        if(!locale||shownDay==remote.Day&&shownLocale==locale.Identifier.Code)return;
        shownDay=remote.Day;shownLocale=locale.Identifier.Code;
        try{
            var db=UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase;
            var date=db.GetLocalizedString("GUI","Date");
            if(!string.IsNullOrEmpty(date))guestDate.text=date.Replace("{global.current-day}",ArabicSupport.ArabicUtil.LocalizedReverseString(shownDay.ToString()));
        }catch(Exception e){Logger.LogWarning("Clock label unavailable. "+e.Message);}
    }
    bool windChecked,windIndicatorSet;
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
        soundNumber=0;
        shift=DateTime.UtcNow.Ticks;
        RefreshLink();
    }
    void RefreshLink(){
        string next=Room.Peers;
        if(next==peers && !networkError)return;
        if(networkError && Time.realtimeSinceStartup<retry)return;
        retry=Time.realtimeSinceStartup+3;
        if(!guest&&link!=null&&!networkError){
            try{link.Reconcile(next,false);peers=next;metaDue=true;}
            catch(Exception e){NetworkFailed(e);}
            return;
        }
        CloseLink();peers=next;
        networkError=guest && string.IsNullOrEmpty(peers);
        if(string.IsNullOrEmpty(peers))return;
        try{link=new SteamLink(peers,guest);networkError=false;if(Tracing)TraceInfo("Steam station "+mode+" ready.");}
        catch(Exception e){NetworkFailed(e);}
    }
    void NetworkFailed(Exception e){
        Logger.LogWarning("Steam station unavailable. "+e.Message);
        networkError=true;
        CloseLink();
    }
    void CloseLink(){
        if(link!=null){var old=link;link=null;try{old.Dispose();}catch(Exception e){Logger.LogWarning(e.Message);}}
        leases.Clear();ackId=0;hasDetails=false;
        ResetShared();ResetOrders();previousFrame=remote=null;selectedPlane=dragId=0;
    }
    void StopStation(){
        commandCount=commandRefused=commandRetries=0;metaDue=false;CloseLink();orders.Clear();controllers.Clear();
        railAnchor=null;trayFor=0;
        if(localHud){localHud.alpha=oldAlpha;localHud.blocksRaycasts=oldRaycasts;localHud=null;}
        guestHand=null;guestDate=null;shownDay=0;shownLocale=null;
        windIndicatorSet=windChecked=guest=guestReady=networkError=false;received=-100;serial=0;nextFrame=0;
    }
    bool metaDue;
    void StationUpdate(){
        RefreshLink();
        if(guest){
            if(!guestReady&&Time.unscaledTime>=nextHide){nextHide=Time.unscaledTime+.12f;HideLocal();}
            if(level.state!=Level03Manager.State.S8NormalGameplay)return;
            // Use only the native KLAX terrain and strips as the radar background.
            // This seat has no independent event clock or simulated traffic.
            if(!guestReady && !AircraftManager.Instance)return;
            if(!guestReady){
                guestReady=true;
                SilenceLocalPairs();
                // The introduction may have placed local traffic before the
                // shift started. Keep those aircraft out of the passive scope.
                foreach(var a in AircraftManager.GetAircraft())if(a)a.gameObject.SetActive(false);
                foreach(var w in FindObjectsOfType<Waypoint>())if(w)w.gameObject.SetActive(false);
                foreach(var arrow in FindObjectsOfType<IncomingLandingIndicator>())if(arrow)arrow.gameObject.SetActive(false);
                if(level.GuiRT){
                    HideLocal();
                    GuestInstruments();
                }
            }
            if(!level.ShowingPauseMenu && !level.ShowingOptions){
                if(Time.timeScale!=0)TimeManager.Instance.Pause(false);
                if(localHud){localHud.alpha=0;localHud.blocksRaycasts=false;SyncInstruments();}
            }else if(localHud){localHud.alpha=oldAlpha;localHud.blocksRaycasts=oldRaycasts;}
        }
        if(link==null)return;
        try{
            if(receiver==null)receiver=Receive;
            link.Poll(guest,receiver);
            if(link!=null&&link.Failed>0){
                if(MetricsOn)Record("steam send failures="+link.Failed+" result="+link.LastError);
                link.Failed=0;
            }
            UpdatePointers();
            if(guest){
                if(remote!=null && !Connected){CancelHold();placing=false;ResetGestures();selectedPlane=dragId=0;}
                if(Connected){
                    cam.orthographicSize=Mathf.Max(remote.HalfHeight,remote.HalfWidth/cam.aspect);
                    cam.transform.position=new Vector3(remote.X,remote.Y,cam.transform.position.z);
                    if(ScopeReady&&!ReportPaused&&!panel&&!placing)GuestInput();
                }
            }else if(AircraftManager.Instance && level.state==Level03Manager.State.S8NormalGameplay && Time.realtimeSinceStartup>=nextFrame && link.Count>0){
                nextFrame=Time.realtimeSinceStartup+.1f;
                var snap=Capture();
                int signature=0;
                foreach(var slot in snap.Planes)if(slot.State==4)signature=unchecked(signature*31+slot.Id);
                link.Send(Wire.Encode(snap),signature!=lastQueue||serial%15==1);lastQueue=signature;
                if(metaDue)PublishFixes();metaDue=true;
            }else if(!guest&&metaDue&&level.state==Level03Manager.State.S8NormalGameplay){
                metaDue=false;PublishFixes();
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
        var external=ExternalClosure();
        if(external){int at=Array.IndexOf(strips,external);if(at>=0)n.Departures|=3<<(2*at);}
        if(!clock.Active)return n;
        n.Variant=clock.Variant;
        float e=clock.Duration-clock.Remaining;
        n.Seconds=Mathf.CeilToInt(clock.Remaining);
        if(n.Kind>=6){ExtraNotice(ref n,e);if(n.Kind==18)n.Stage=generated==3?1:0;return n;}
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
        var closedByMod=ExternalClosure();
        if(closedByMod){int at=Array.IndexOf(strips,closedByMod);if(at>=0)bits|=3<<(2*at);}
        return bits;
    }
    static bool CanDirect(Aircraft a){return a && a.direction==Aircraft.Direction.Inbound &&
        a.state==Aircraft.State.Flying && !a.inCommand && a!=Aircraft.CurrentCommandingAircraft;}
    readonly List<Track> fixTracks=new List<Track>(32),airTracks=new List<Track>(32),groundTracks=new List<Track>(8);
    Track[] RadarTracks(){
        airTracks.Clear();groundTracks.Clear();
        // Stable priority under the 64-track limit, with apron slots first.
        airTracks.AddRange(Queued());
        foreach(var a in picture){
            if(!a||a.state==Aircraft.State.Crashed)continue;
            Track v=DescribePlane(a);
            if(v.State==6)groundTracks.Add(v);else airTracks.Add(v);
        }
        airTracks.AddRange(groundTracks);
        var output=new Track[Math.Min(64,airTracks.Count)];
        airTracks.CopyTo(0,output,0,output.Length);
        return output;
    }
    int captureFrame=-1;
    Frame Capture(){
        var f=new Frame{Shift=shift,Seq=++serial,Closed=Closed(),Paused=!Running,BothEnds=Aircraft.ENABLE_BOTH_SIDE_LANDING,Alert=LocalNotice(),
            Wind=Mathf.RoundToInt(Mathf.Repeat(LiveWind(),360)),X=cam.transform.position.x,Y=cam.transform.position.y,HalfHeight=cam.orthographicSize,HalfWidth=cam.orthographicSize*cam.aspect};
        var instrument=ClockController.Instance;
        if(instrument && handField!=null){
            var hand=handField.GetValue(instrument) as Transform;
            f.Day=Mathf.Clamp(instrument.MyDate,0,65535);
            if(hand)f.Hand=Mathf.Repeat(hand.eulerAngles.z,360);
        }
        PairBits(true);RefreshTraffic();captureFrame=Time.frameCount;FillFive(f);
        if(f.Alert.Kind==2||f.Alert.Kind==18&&generated==3){
            f.Marks=new Track[3];
            for(int i=0;i<3;i++)f.Marks[i]=new Track{X=tracks[i].x,Y=tracks[i].y,
              Angle=Mathf.Atan2(headings[i].x,headings[i].y)*Mathf.Rad2Deg,Radius=protectedRadius[i]};
        }else if(radius>0||Moving((Incident)f.Alert.Kind))f.Marks=new[]{new Track{Angle=markBearing,X=zone.x,Y=zone.y,Radius=radius}};
        f.Phase=(byte)(Time.unscaledTime%1f*255);f.Planes=RadarTracks();f.Weather=storm;f.Refusals=briefMiss;f.Rejections=rejections;
        f.Pairs=pairBits;CaptureSix(f);
        if(!string.IsNullOrEmpty(lowExit))f.Low=1+Array.FindIndex(f.Planes,t=>t.State==3&&t.Call==lowExit);
        fixTracks.Clear();
        if(WaypointManager.Instance)foreach(var w in WaypointManager.Instance.GetAllWaypoints()){
            if(w&&w.gameObject.activeInHierarchy&&VisibleFix(w))fixTracks.Add(DescribeFix(w));
            if(fixTracks.Count>=96)break;
        }
        foreach(var t in f.Planes)if(t.HasExit&&fixTracks.Count<96){
            bool present=false;
            foreach(var fix in fixTracks)if(Mathf.Abs(fix.X-t.ExitX)+Mathf.Abs(fix.Y-t.ExitY)<.01f){present=true;break;}
            if(!present)fixTracks.Add(Symbol(t.Id,Ink(t),t.Shape,new Vector2(t.ExitX,t.ExitY)));
        }
        f.Fixes=fixTracks.ToArray();FillEight(f);
        return f;
    }
    void Receive(SteamLink.Peer p,byte[] b){
        if(b.Length>=5&&b[4]>=6){ReadSide(p,b);return;}
        if(b.Length>=5&&(b[4]==4||b[4]==5)){PreviewPacket(p,b);return;}
        if(guest){
            if(remote!=null && awaiting!=0){
                float[] route;float rate;
                int receipt=Wire.ReadReceipt(b,remote.Shift,awaiting,out route,out rate);
                if(receipt>=0){lastAckMs=sentAt<0?-1:1000*(Time.realtimeSinceStartup-sentAt);sentAt=-1;
                    if(receipt==1&&inFlightOrder==5&&Time.realtimeSinceStartup+.16f<sentOrder.Until&&buffered.Count<4){
                        sentOrder.BusyRetry=true;buffered.Enqueue(sentOrder);awaiting=0;sendAfter=Time.realtimeSinceStartup+.13f;return;
                    }
                    if(receipt==0)Confirmed(route,rate);
                    else if(inFlightOrder==5||inFlightOrder==7)RejectEnd(inFlightValue);
                    Feedback(receipt);return;}
            }
            var f=Wire.Decode(b);
            if(f==null)return;
            bool stale=remote==null?(f.Shift<latestShift||f.Shift==latestShift&&f.Seq<=latestFrame):(remote.Shift>f.Shift||remote.Shift==f.Shift&&remote.Seq>=f.Seq);
            if(!stale&&(remote==null||remote.Shift!=f.Shift)){ResetWindow();corners.Clear();}
            RadarSample(f,Time.realtimeSinceStartup,stale);
            if(stale)return;latestShift=f.Shift;latestFrame=f.Seq;
            if(remote==null||remote.Shift!=f.Shift){ResetShared();ResetOrders();selectedPlane=dragId=0;}
            previousFrame=Connected&&remote.Shift==f.Shift?remote:null;
            Smooth(f);
            bool newShift=remote==null||remote.Shift!=f.Shift;
            if(newShift){hasDetails=false;waitingDetails=true;detailRequest=0;ackId=0;shownArrivals.Clear();recent.Clear();}
            MirrorPairs(f);
            remote=f;received=p.Seen=Time.realtimeSinceStartup;
            if(newShift){RecordSession();History(B(17)+" ✓");}
            if(f.EndCode!=0&&lastEnd==0)History(EventText(f.EndKind,f.EndCode));
            lastEnd=f.EndCode;
            NoticeChanges(f);ApplyAlerts(f);
            bool refreshWind=f.WindOn&&!windOn&&!windIndicatorSet;SetWind(f.WindOn);
            if(refreshWind&&windSock!=null){var wf=windSock.GetType().GetField("windsockRectTransform_",Any);if(wf!=null){ShowIndicator(wf.GetValue(windSock) as Component);windIndicatorSet=true;}}
            if(selectedPlane!=0 && !f.Planes.Any(t=>t.Id==selectedPlane&&t.Selectable))selectedPlane=dragId=0;
            if(f.Paused||panel||placing||reporting){ResetGestures();dragId=0;CancelHold();if(f.Paused)placing=false;}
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
        if(!p.Active)return;
        var q=Wire.Command(b);
        if(q==null||q.Shift!=shift)return;
        if(q.Seq<=p.Last){
            if(link!=null&&q.Order==5&&p.ReceiptSeq==q.Seq&&q.Id==p.ReceiptTask&&q.Value==p.ReceiptEnd&&p.LastReceipt!=null)
                link.Send(p.LastReceipt,true,false,p);
            return;
        }
        int result;
        var ack=ProcessOrder(p,q,out result);
        if(q.Order==5){
            p.ReceiptSeq=q.Seq;p.LastReceipt=ack;p.ReceiptTask=q.Id;p.ReceiptEnd=q.Value;
        }
        if(MetricsOn){commandCount++;if(result!=0)commandRefused++;}
        if(result!=0){
            rejections++;SyncNote("guest order result="+result);
            if(q.Order==5||q.Order==7)RejectEnd(q.Value);
        }
        Record("cmd seq="+q.Seq+" id="+q.Id+" op="+q.Order+" value="+q.Value+" result="+result+" "+causes[result]+" lagFrames="+(serial-q.Seq));
        if(link!=null)link.Send(ack,true,false,p);
    }
    // One outstanding command per guest. Acknowledgements are addressed only
    // to the sender. Other seats continue to receive the authoritative scope.
    int awaiting,feedback,lastRequest,commandCount,commandRefused,commandRetries;
    string feedbackCall;
    float feedbackUntil;
    void Feedback(int result){
        if(MetricsOn){commandCount++;if(result!=0)commandRefused++;}
        if(result!=0)SyncNote("order result="+result);
        Record("ack seq="+awaiting+" id="+inFlightId+" result="+result+" "+(result>=0&&result<causes.Length?causes[result]:"unknown"));
        if(result!=0)History(feedbackCall+" / "+Reason(result));
        awaiting=0;feedback=result;feedbackUntil=Time.realtimeSinceStartup+2;
    }
    void Issue(int order,int value){Submit(selectedPlane,order,value);}
    void Submit(int id,int order,int value){
        if(!FreshRadar||remote.Paused||ReportPaused||id==0)return;
        if(order==5&&(awaiting!=0&&inFlightId==id||buffered.Any(q=>q.Id==id)))return;
        var t=Array.Find(remote.Planes,x=>x.Id==id);
        if(!t.Selectable)return;
        if(order==2&&t.Tcas>0&&t.Tcas<3)order=9+t.Tcas;
        if(buffered.Count>=4){
            if(awaiting==0){feedbackCall=t.Call;Feedback(1);}
            return;
        }
        buffered.Enqueue(new Pending{Id=id,Order=order,Value=value,Maneuver=order==10||order==11?t.Maneuver:0,State=t.State,Call=t.Call,Until=Time.realtimeSinceStartup+1.25f});
        if(order!=2&&order!=3&&order<10)selectedPlane=dragId=0;
        FlushOrders();
    }
    struct Pending {public int Id,Order,Value,State,Maneuver;public float Until;public bool BusyRetry;public string Call;}
    readonly Queue<Pending> buffered=new Queue<Pending>();
    float sendAfter;bool receiptRetried;
    void ResetOrders(){
        buffered.Clear();ResetGestures();
        sentOrder=default(Pending);awaiting=lastRequest=0;
        receiptRetried=false;sentAt=-1;feedbackUntil=sendAfter=0;
    }
    void FlushOrders(){
        float now=Time.realtimeSinceStartup;
        if(awaiting!=0&&now>=feedbackUntil){
            while(buffered.Count!=0&&buffered.Peek().Until<now)buffered.Dequeue();
            Feedback(5);
        }
        if(!FreshRadar){buffered.Clear();return;}
        // Only repeat the exact request stamp. The host replays the receipt,
        // never the action. A fresh stamp is used only after an explicit busy reply.
        if(link!=null&&!remote.Paused&&awaiting!=0&&inFlightOrder==5&&!receiptRetried&&now-sentAt>.65f){
            receiptRetried=true;if(MetricsOn)commandRetries++;
            link.Send(Wire.Encode(new Request{Shift=remote.Shift,Seq=awaiting,Id=inFlightId,Order=5,Value=inFlightValue}),true);
        }
        if(link==null||remote.Paused||awaiting!=0||remote.Seq<=lastRequest||now<sendAfter)return;
        while(buffered.Count>0){
            var q=buffered.Dequeue();
            var t=Array.Find(remote.Planes,x=>x.Id==q.Id);
            feedbackCall=q.Call;
            if(now>q.Until||!CanTransition(q.State,t.State,q.Order)||!t.Selectable||q.Order!=5&&t.Call!=q.Call){Feedback(3);continue;}
            sentOrder=q;
            receiptRetried=false;sentAt=now;awaiting=lastRequest=remote.Seq;feedbackUntil=now+2;sendAfter=now+.11f;
            Record("send id="+q.Id+" op="+q.Order+" seq="+remote.Seq);
            try{link.Send(Wire.Encode(new Request{Shift=remote.Shift,Seq=remote.Seq,Id=q.Id,Order=q.Order,Value=q.Value,Maneuver=q.Maneuver}),true);}
            catch(Exception ex){NetworkFailed(ex);}
            return;
        }
    }
 }
}
