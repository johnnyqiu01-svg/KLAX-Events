using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    float samplePeriod=.1f,nextPointer,routeEnd;
    int routed,sideStamp;
    bool FreshRadar {get{return Connected&&Time.realtimeSinceStartup-received<.7f;}}
    bool ShowingRoute(int id){return id!=0&&id==routed&&Time.unscaledTime<routeEnd;}
    int PreviewTarget {get{return selectedPlane!=0?selectedPlane:ShowingRoute(routed)?routed:hoverId;}}
    void Confirmed(){
        if(inFlightOrder!=2&&inFlightOrder!=3&&inFlightOrder!=5){
            routed=inFlightId;routeEnd=Time.unscaledTime+3;nextQuery=0;previewId=0;
        }
    }
    class CursorState {
        internal int Id,Kind,Stamp;
        internal Vector2 Point;
        internal float Expire;
    }
    readonly Dictionary<int,CursorState> cursors=new Dictionary<int,CursorState>();
    readonly Dictionary<int,CursorState> pings=new Dictionary<int,CursorState>();
    readonly Dictionary<int,CursorState> handoffs=new Dictionary<int,CursorState>();
    int hostPick {get{
        var a=Aircraft.CurrentCommandingAircraft;var t=TakeoffTask.CurrentCommandingTakeoffTask;
        return a?a.GetInstanceID():t?t.GetInstanceID():0;
    }}
    void ResetShared(){
        ResetAlarms();CancelHold();cursors.Clear();pings.Clear();handoffs.Clear();details.Clear();
        routed=editId=lastQueue=0;placing=false;lastMeta=null;lastMetaSeq=0;nextMeta=0;lastEdit=0;
    }
    static byte[] Side(int kind,long session,int stamp,Action<BinaryWriter> append){
        using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
            Wire.Header(w,(byte)kind,session,stamp);append(w);return s.ToArray();
        }
    }
    void UpdatePointers(){
        if(link==null||Room.Visible||panel||(guest?!FreshRadar:link.Count==0))return;
        var mouse=Input.mousePosition;
        int kind=Input.GetMouseButtonDown(2)||Input.GetKeyDown(KeyCode.P)?1:Input.GetKeyDown(KeyCode.H)?2:0;
        if(kind==0&&Time.unscaledTime<nextPointer)return;
        if(!Application.isFocused||!cam.pixelRect.Contains(mouse))return;
        nextPointer=Time.unscaledTime+.083f;
        var loc=(Vector2)cam.ScreenToWorldPoint(mouse);
        int id=guest?selectedPlane:hostPick;
        if(guest&&kind==0&&id==0&&railBox.Contains(new Vector2(mouse.x,Screen.height-mouse.y)))kind=4;
        if(kind==2){
            if(guest&&id==0)id=hoverId;
            if(!guest&&id==0){
                var a=AircraftManager.GetAircraft().Where(x=>x&&Vector2.Distance(x.transform.position,loc)<.6f)
                    .OrderBy(x=>Vector2.Distance(x.transform.position,loc)).FirstOrDefault();
                if(a)id=a.GetInstanceID();
            }
            if(id==0)return;
            if(handoffs.ContainsKey(id)&&handoffs[id].Expire>Time.unscaledTime)kind=3;
        }
        if(!pointers.Value&&kind==0){id=0;kind=4;}
        var state=new CursorState{Point=loc,Id=id,Kind=kind,Stamp=++sideStamp};
        if(kind==2||kind==3)Remember(0,state);
        SendPointer(0,state,null);
    }
    void SendPointer(int source,CursorState c,SteamLink.Peer except){
        int seq=guest?remote.Seq:serial;
        if(seq<=0)return;
        var packet=Side(6,guest?remote.Shift:shift,seq,w=>{
            w.Write(source);w.Write(c.Stamp);w.Write((byte)c.Kind);w.Write(c.Id);w.Write(c.Point.x);w.Write(c.Point.y);
        });
        link.Send(packet,c.Kind>=1&&c.Kind<=3,false,null,except);
    }
    void Remember(int source,CursorState c){
        if(c.Kind==4){cursors.Remove(source);return;}
        if(c.Kind==3){handoffs.Remove(c.Id);return;}
        var map=c.Kind==0?cursors:c.Kind==1?pings:handoffs;
        int key=c.Kind==2?c.Id:source;
        CursorState prev;
        if(c.Kind==0&&map.TryGetValue(key,out prev)&&prev.Expire>Time.unscaledTime&&prev.Stamp>=c.Stamp)return;
        if(map.Count>=64)map.Clear();
        c.Expire=Time.unscaledTime+(c.Kind==2?9:c.Kind==1?2:.48f);map[key]=c;
    }
    void ReadSide(SteamLink.Peer p,byte[] data){
        if(guest?!Connected:!p.Active)return;
        int type=data[4];
        try{using(var r=Wire.Open(data,type)){
            if(r==null||r.ReadInt64()!=(guest?remote.Shift:shift))return;
            int seq=r.ReadInt32(),now=guest?remote.Seq:serial;
            if(seq<1||seq<now-10||seq>now+(guest?5:0))return;
            if(type==10&&guest&&data.Length==30){ReadAlarm(r);return;}
            if(type==6&&data.Length==38){
                int src=r.ReadInt32();
                var c=new CursorState{Stamp=r.ReadInt32(),Kind=r.ReadByte(),Id=r.ReadInt32(),Point=new Vector2(r.ReadSingle(),r.ReadSingle())};
                if(c.Kind>4||!(c.Point.sqrMagnitude<10000))return;
                if(!guest){
                    if(c.Stamp<=p.SideStamp||c.Kind!=0&&c.Kind!=4&&Time.unscaledTime<p.ShareAfter)return;
                    p.SideStamp=c.Stamp;if(c.Kind>0&&c.Kind<4)p.ShareAfter=Time.unscaledTime+.35f;
                    src=p.GetHashCode();
                    if(c.Kind>=2&&c.Kind<=3&&!AircraftManager.GetAircraft().Any(a=>a&&a.GetInstanceID()==c.Id))return;
                    SendPointer(src,c,p);
                }
                Remember(src,c);
            }else if(guest&&type==7)ReadFixes(r,seq);
            else if(!guest&&type==8&&seq>p.EditStamp&&Time.unscaledTime>=p.EditAfter){
                p.EditStamp=seq;p.EditAfter=Time.unscaledTime+.12f;
                bool ok=AcceptEdit(r);link.Send(Side(9,shift,seq,w=>w.Write(ok)),true,false,p);
            }else if(guest&&type==9&&seq==lastEdit){editResult=r.ReadBoolean()?1:-1;editUntil=Time.unscaledTime+2;}
        }}catch(IOException){}catch(Exception e){Logger.LogWarning("Ignored invalid radar detail "+e.Message);}
    }
    static Rect Centered(Vector2 p,float w,float h){return new Rect(p.x-w*.5f,p.y-h*.5f,w,h);}
    void Stroke(Vector2 start,Vector2 end,float width,Color ink){
        var delta=end-start;var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,start);
        Fill(new Rect(start.x,start.y-width*.5f,delta.magnitude,width),ink);GUI.matrix=old;
    }
    bool Locate(int id,float s,out Vector2 pos,out bool queue){
        pos=Vector2.zero;queue=false;
        if(id==0)return false;
        if(guest){
            var t=Array.Find(remote.Planes,x=>x.Id==id);if(t.Id==0)return false;
            queue=t.State==4;pos=queue?SlotPoint(t,0,ApronCount(remote),s):Plot(t);return true;
        }
        var a=AircraftManager.GetAircraft().FirstOrDefault(x=>x&&x.GetInstanceID()==id);
        if(a){pos=ScreenPoint(a.transform.position);return true;}
        var task=FindObjectsOfType<TakeoffTask>().FirstOrDefault(x=>x&&x.GetInstanceID()==id);
        if(!task)return false;
        queue=true;pos=new Vector2(task.transform.position.x,Screen.height-task.transform.position.y);return true;
    }
    void ScopeCues(float s){
        if(Event.current.type!=EventType.Repaint)return;
        foreach(var c in cursors.Values){
            if(!pointers.Value||c.Expire<Time.unscaledTime)continue;
            Vector2 pt=ScreenPoint(c.Point),at;bool queue;
            Color ink=new Color(.67f,.94f,1,.72f);
            if(Locate(c.Id,s,out at,out queue)){
                for(int i=0;i<4;i++){
                    var corner=at+new Vector2(i<2?-21:21,i%2==0?-21:21)*s;
                    Stroke(corner,corner+Vector2.right*(i<2?7:-7)*s,1.7f*s,ink);
                    Stroke(corner,corner+Vector2.up*(i%2==0?7:-7)*s,1.7f*s,ink);
                }
                if(queue)Icon(pt,19*s,4,ink);
            }
            Stroke(pt,pt+new Vector2(3,12)*s,2*s,ink);Stroke(pt,pt+new Vector2(10,7)*s,2*s,ink);
        }
        foreach(var c in pings.Values)if(c.Expire>Time.unscaledTime)
            DrawZone(c.Point,(.55f-.18f*(c.Expire-Time.unscaledTime)),Cyan);
        foreach(var c in handoffs.Values){
            Vector2 pt;bool q;
            if(c.Expire>Time.unscaledTime&&Locate(c.Id,s,out pt,out q))Fit(Centered(pt+Vector2.up*29*s,45*s,22*s),"H >",title);
        }
    }
    static readonly Color StopColor=new Color(1f,.23f,.23f,.98f);
    float GlyphSize(float s){return Mathf.Clamp(PixelsPerUnit*.39f,8*s,12*s);}
    Vector2 AlongEnd(int i){
        return (EndPoint(i^1,true)-EndPoint(i,true)).normalized;
    }
    void EndGlyph(int i,Vector2 p,float s,bool stop,bool chosen,Color ink){
        var d=AlongEnd(i);float size=GlyphSize(s)*(chosen?1.25f:1f);
        float angle=Mathf.Atan2(d.x,-d.y)*Mathf.Rad2Deg;
        if(stop){
            Icon(p,size+2*s,3,Slate,45);Icon(p,size,3,StopColor,45);
        }else{
            Icon(p,size+2*s,2,Slate,angle);Icon(p,size,2,ink,angle);
        }
    }
    static bool Planned(Notice n,int i){
        int r=i/2;
        switch(n.Kind){
          case (int)Incident.Winds:return n.Stage<2&&i%2==0;
          case (int)Incident.Fog:return n.Stage<2&&(r==0||r==3);
          case (int)Incident.Inspection:return n.Stage<2&&n.Strip==r;
          case (int)Incident.Quake:return n.Count<2&&(n.Stage==3?(n.Strip+2)%4==r:n.Stage<2&&n.Strip==r);
          case (int)Incident.Ocean:return n.Stage<2;
          case (int)Incident.PresidentialOut:return n.Stage==0&&r==0;
          default:return false;
        }
    }
    void StripCues(float s,Notice n){
        int land=guest?remote.Closed:Closed(),take=n.Departures;
        int hold=guest?remote.Held:heldStrips,used=guest?remote.Occupied:occupiedStrips;
        for(int i=0;i<8;i++){
            bool noL=(land&(1<<i))!=0,noT=(take&(1<<i))!=0;
            bool wait=(hold&(1<<(i/2)))!=0,occupied=(used&(1<<(i/2)))!=0;
            bool forecast=Planned(n,i);
            if(!noL&&!noT&&!wait&&!occupied&&!forecast&&!(recentDenial>Time.unscaledTime&&deniedStrip==i/2))continue;
            var d=AlongEnd(i);var p=EndPoint(i,true)-d*12*s;
            bool limited=noL!=noT;
            bool drag=guest&&dragId!=0;
            bool departure=guest&&remote.Planes.Any(t=>t.Id==dragId&&t.State==4);
            bool stop=noL&&noT||limited&&(!drag||(departure?noT:noL));
            // The command overlay already marks its blocked ends at the snap point.
            bool marked=(deckStops&(1<<i))!=0;
            if(stop&&!marked)EndGlyph(i,p,s,true,false,StopColor);
            if(wait||forecast||limited||recentDenial>Time.unscaledTime&&deniedStrip==i/2){
                EndGlyph(i,p-(stop&&!marked?d*12*s:Vector2.zero),s,false,false,StopColor);
            }else if(!stop&&occupied)Icon(p,5*s,0,Gold);
            if(Vector2.Distance(Event.current.mousePosition,p)>14*s)continue;
            string msg=EndName(i);
            if(noL||noT)msg+="   "+(noL?Ui.T("Landing"):"")+" "+(noT?Ui.T("Takeoff"):"")+" ×";
            if(wait&&!noT)msg+="   "+Ui.T("Takeoff")+" / "+Ui.T("Waiting");
            if(forecast)msg+="   "+Local(words[14])+"  "+(n.Delay>0?Words.Timer(n.Delay):Ui.T("Waiting"));
            else if((noL||noT)&&n.Kind>=0)msg+="  "+Words.Timer(n.Kind==(int)Incident.Quake&&n.Stage==2?n.Delay:n.Seconds);
            var hint=Centered(p+Vector2.up*31*s,268*s,20*s);Fill(hint,PanelColor);Fit(hint,msg,caption);
        }
    }
    void SharedHud(float s,Notice n){
        ScopeCues(s);
        if(guest&&!FreshRadar)Fit(Centered(new Vector2(Screen.width*.5f,98*s),200*s,22*s),Ui.T("Waiting"),title);
        StripCues(s,n);
        if(!guest&&goTime.Count!=0){
            foreach(var a in AircraftManager.GetAircraft()){
                float until;int id;
                if(!a||!goTime.TryGetValue(id=a.GetInstanceID(),out until)||until<=Time.unscaledTime)continue;
                var box=Centered(ScreenPoint(a.transform.position)+Vector2.up*30*s,86*s,17*s);
                Fill(box,PanelColor);Fit(box,AlertText(10+goReason[id]),caption);
            }
        }
        if(guest){
            foreach(var t in remote.Planes)if(t.Warning!=0||t.Flags!=0){
                var p=Plot(t);var label=Centered(p+Vector2.up*30*s,86*s,17*s);
                Fill(label,PanelColor);Fit(label,t.Warning==0?(t.Flags==8?"BND":AlertText(t.Flags&7)):AlertText(t.Warning),caption);
                Fill(new Rect(label.x,label.yMax,label.width,2*s),Lit(t)?StopColor:Slate);
            }
            DrawFixes(s);
        }
    }
    static string AlertText(int b){
        return b==17?"RWY !":b==16?"GA · HDG":b>=10?"GA · "+new[]{"-","WIND","ALT","SPD","RWY ×","RWY !"}[Math.Min(5,b-10)]:b==1?"TCAS":b==2?"GPWS":b==4?"WX":b==3?"TCAS / GPWS":"! WX";
    }
 }
}
