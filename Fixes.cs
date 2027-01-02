using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    class FixInfo {
        internal int Id,Kind,Alt,Speed,Next,Heading,Count,Inside;
        internal string Name;
        internal bool Pending;
        internal Vector2 Pos;
    }
    readonly Dictionary<int,FixInfo> details=new Dictionary<int,FixInfo>();
    byte[] lastMeta;
    float nextMeta,editUntil;
    int lastMetaSeq,lastEdit,editId,editResult,editMode;
    bool placing;
    string draft="";
    static readonly Type fixAlt=Real("WaypointAltitude"),fixSpeed=Real("WaypointSpeed"),fixName=Real("WaypointNameInput");
    static Component Module(Waypoint w,Type t){return t==null?null:w.GetComponent(t);}
    static string SafeName(string name){
        return new string((name??"").Where(c=>char.IsLetterOrDigit(c)||c=='-'||c==' ').Take(5).ToArray());
    }
    static bool PendingFix(Waypoint w){
        var m=WaypointPropsManager.Instance;
        return m&&m.HasPlacingProps&&m.currentPlacingWaypoint==w;
    }
    static readonly System.Reflection.FieldInfo landingStrip=typeof(WaypointAutoLanding).GetField("_targetRunway",Any),
        landingThreshold=typeof(WaypointAutoLanding).GetField("_landingStartPoint",Any);
    FixInfo ReadPoint(Waypoint w){
        var p=w as PlaceableWaypoint;var h=w as WaypointAutoHover;
        var a=Module(w,fixAlt);var b=Module(w,fixSpeed);var n=Module(w,fixName);
        var f=new FixInfo{Id=w.GetInstanceID(),Pos=w.transform.position,Kind=h?2:w is WaypointAutoHeading?1:p?3:0,
          Name=SafeName(n?(string)fixName.GetField("text",Any).GetValue(n):w.Name),Pending=PendingFix(w)};
        if(w is WaypointAutoLanding){
            f.Kind=4;
            var r=landingStrip==null?null:landingStrip.GetValue(w) as Runway;
            int i=r?Array.IndexOf(strips,r):-1;
            if(i>=0&&landingThreshold!=null){
                Vector2 dest=(Vector3)landingThreshold.GetValue(w);
                f.Next=1+i*2+(Vector2.Distance(dest,r.PILSStart.position)<=Vector2.Distance(dest,r.PILSEnd.position)?0:1);
            }
            return f;
        }
        if(a)f.Alt=Step(fixAlt.GetProperty("altitude_",Any).GetValue(a,null));
        if(b)f.Speed=Step(fixSpeed.GetField("speed_",Any).GetValue(b));
        if(h){f.Heading=h.ClockWise?1:0;f.Inside=h.HoveringAircraft.Count;f.Count=f.Inside+h.PresignAircraft.Count;}
        if(p&&p.GetArrowContainerTransform()){
            f.Heading=Mathf.RoundToInt(p.GetHeading());
            if(p.HasNextHop()&&p.GetNextHop())f.Next=p.GetNextHop().GetInstanceID();
        }
        return f;
    }
    static bool SameMeta(byte[] a,byte[] b){
        if(a.Length!=b.Length)return false;
        for(int i=17;i<a.Length;i++)if(a[i]!=b[i])return false;
        return true;
    }
    void PublishFixes(){
        if(Time.unscaledTime<nextMeta)return;
        nextMeta=Time.unscaledTime+.25f;
        var list=WaypointManager.Instance.GetAllWaypoints().Where(w=>w&&(PendingFix(w)||w.Interactable&&!w.Invisible)&&
            (w is PlaceableWaypoint||w is WaypointAutoHover||!string.IsNullOrEmpty(w.Name))).Take(96).Select(ReadPoint).ToArray();
        var packet=Side(7,shift,serial,w=>{
            w.Write((byte)list.Length);
            foreach(var f in list){
                w.Write(f.Id);w.Write((byte)f.Kind);w.Write(f.Pos.x);w.Write(f.Pos.y);w.Write(f.Pending);
                w.Write((byte)f.Alt);w.Write((byte)f.Speed);w.Write(f.Next);w.Write((short)f.Heading);w.Write((byte)f.Count);w.Write((byte)f.Inside);
                var name=Encoding.UTF8.GetBytes(f.Name);w.Write((byte)name.Length);w.Write(name);
            }
        });
        if(lastMeta!=null&&serial-lastMetaSeq<20&&SameMeta(lastMeta,packet))return;
        lastMeta=packet;lastMetaSeq=serial;if(link!=null)link.Send(packet,true);
    }
    void ReadFixes(BinaryReader r,int seq){
        if(seq<=lastMetaSeq)return;
        int count=r.ReadByte();if(count>96)return;
        var incoming=new List<FixInfo>();
        for(int i=0;i<count;i++){
            var f=new FixInfo{Id=r.ReadInt32(),Kind=r.ReadByte(),Pos=new Vector2(r.ReadSingle(),r.ReadSingle()),Pending=r.ReadBoolean(),
                Alt=r.ReadByte(),Speed=r.ReadByte(),Next=r.ReadInt32(),Heading=r.ReadInt16(),Count=r.ReadByte(),Inside=r.ReadByte()};if(f.Inside>f.Count)return;
            int size=r.ReadByte();if(size>20||f.Id==0||f.Kind>4||f.Kind==4&&(f.Next<0||f.Next>8)||!(f.Pos.sqrMagnitude<65536)||f.Speed>3||f.Alt>3)return;
            var bytes=r.ReadBytes(size);if(bytes.Length!=size)return;f.Name=SafeName(Encoding.UTF8.GetString(bytes));incoming.Add(f);
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)return;
        lastMetaSeq=seq;hasDetails=true;waitingDetails=false;
        details.Clear();foreach(var f in incoming)details[f.Id]=f;
        FixInfo current;
        if(holdingFix!=0&&(!details.TryGetValue(holdingFix,out current)||current.Pending||current.Count!=0||
            Vector2.Distance(liftHere,ScreenPoint(current.Pos))>16*ScopeScale))CancelHold();
        if(placing&&editMode==1&&!details.ContainsKey(editId))placing=false;
    }
    void SendEdit(int action,int value,Vector2 pos){
        if(!FreshRadar||link==null||lastEdit>=remote.Seq)return;
        lastEdit=remote.Seq;editResult=0;editUntil=Time.unscaledTime+1;
        link.Send(Side(8,remote.Shift,lastEdit,w=>{
            w.Write(editId);w.Write((byte)action);w.Write(value);w.Write(pos.x);w.Write(pos.y);
            var name=Encoding.UTF8.GetBytes(SafeName(draft));w.Write((byte)name.Length);w.Write(name);
        }),true);
    }
    static bool ChangeLevel(Component c,bool alt,int value){
        if(!c||value<0||value>3)return false;
        var t=c.GetType();
        if(alt){var p=t.GetProperty("altitude_",Any);p.SetValue(c,Enum.ToObject(p.PropertyType,value),null);}
        else{var f=t.GetField("speed_",Any);f.SetValue(c,Enum.ToObject(f.FieldType,value));}
        var gauge=t.GetField(alt?"altitudeGauge_":"speedGauge_",Any).GetValue(c);
        if(gauge!=null){
            var redraw=gauge.GetType().GetMethod(alt?"UpdateWaypointAltitudeGauge":"UpdateWaypointSpeedGauge",Any);
            if(redraw!=null)redraw.Invoke(gauge,new object[]{Enum.ToObject(redraw.GetParameters()[0].ParameterType,value)});
        }
        return true;
    }
    bool AcceptEdit(BinaryReader r){
        int id=r.ReadInt32(),op=r.ReadByte(),value=r.ReadInt32();
        var pt=new Vector2(r.ReadSingle(),r.ReadSingle());int size=r.ReadByte();
        if(size>20||size!=r.BaseStream.Length-r.BaseStream.Position||!WaypointManager.Instance)return false;
        string name=SafeName(Encoding.UTF8.GetString(r.ReadBytes(size)));
        var w=WaypointManager.Instance.GetAllWaypoints().FirstOrDefault(i=>i&&i.GetInstanceID()==id);
        if(!w||!w.gameObject.activeInHierarchy||failed||Aircraft.CurrentCommandingWaypoint==w)return false;
        var h=w as WaypointAutoHover;var p=w as WaypointAutoHeading;
        bool pending=PendingFix(w);
        if((!p&&!h&&! (w is PlaceableWaypoint))||(!pending&&(!Running||!w.Interactable||w.Invisible)))return false;
        if(pending&&(op!=1||!p&&!h))return false;
        if((op==2||op==3)&&w is WaypointAutoLanding)return false;
        if(op==2||op==3)return ChangeLevel(Module(w,op==2?fixAlt:fixSpeed),op==2,value);
        if(op==4){
            var n=Module(w,fixName);if(!n||(bool)fixName.GetField("active",Any).GetValue(n))return false;
            fixName.GetField("text",Any).SetValue(n,name);w.Name=name;return true;
        }
        if(!p&&!h)return false;
        if(op==5&&h){h.ClockWise=!h.ClockWise;return true;}
        if(op==5&&p&&value>=0&&value<=360){
            p.NextHop=null;p.GetArrowContainerTransform().rotation=Quaternion.Euler(0,0,90-value);return true;
        }
        if(op==6&&p){
            var other=Waypoints().OfType<PlaceableWaypoint>().FirstOrDefault(x=>x.GetInstanceID()==value);
            if(!other||other==p||PendingFix(other))return false;
            var step=other;
            for(int j=0;step&&j<96;j++){if(step==p)return false;step=step.HasNextHop()?step.GetNextHop():null;}
            if(step)return false;
            p.NextHop=other;var d=other.transform.position-p.transform.position;
            p.GetArrowContainerTransform().rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);return true;
        }
        if((h&&(h.HoveringAircraft.Count>0||h.PresignAircraft.Count>0))||
            AircraftManager.GetAircraft().Any(a=>a&&(a.NextWayPoint==w.transform||p&&(a.HARWCurWP==p||a.HARWNxtWP==p))))return false;
        if(op==7){
            if(p&&Waypoints().OfType<BaseWaypointAutoHeading>().Any(x=>x.NextHop==p))return false;
            Destroy(w.gameObject);return true;
        }
        if(op!=1||!(Mathf.Abs(pt.x-cam.transform.position.x)<cam.orthographicSize*cam.aspect&&
            Mathf.Abs(pt.y-cam.transform.position.y)<cam.orthographicSize))return false;
        var dest=new Vector3(pt.x,pt.y,w.transform.position.z);
        if(!(bool)typeof(Waypoint).GetMethod("isLegalPosition",Any).Invoke(w,new object[]{dest}))return false;
        w.transform.position=dest;
        if(pending){
            if(h)h.Place();
            else{
                var state=typeof(PlaceableWaypoint).GetField("state",Any);
                state.SetValue(p,Enum.ToObject(state.FieldType,3));
                var arrow=p.GetArrowContainerTransform();arrow.gameObject.SetActive(true);arrow.rotation=Quaternion.identity;
                p.LockPointerRotation();
                state.SetValue(p,Enum.ToObject(state.FieldType,4));
            }
        }
        return true;
    }
    void DrawFixes(float s){
        foreach(var f in details.Values){
            if(f.Pending)continue;
            Vector2 at=ScreenPoint(f.Pos);
            string label=f.Name;
            if(f.Kind==4&&f.Next>0){
                var path=EndPoint(f.Next-1,false)-at;
                float len=path.magnitude;
                var unit=path.normalized;
                for(float j=10*s;j<len-4*s;j+=12*s)
                    Stroke(at+unit*j,at+unit*Mathf.Min(len-2*s,j+6*s),Mathf.Max(1.5f,1.45f*s),new Color(1,1,1,.65f));
            }
            if(f.Kind==2)DrawOrbit(f,at,s);
            if(f.Kind==1||f.Kind==3){
                var direction=f.Heading*Mathf.Deg2Rad;
                var end=at+new Vector2(Mathf.Sin(direction),-Mathf.Cos(direction))*25*s;
                Stroke(at,end,1.6f*s,Color.white);Icon(end,9*s,2,Color.white,f.Heading);
                FixInfo next;
                if(details.TryGetValue(f.Next,out next)){
                    var delta=ScreenPoint(next.Pos)-at;
                    for(float u=24*s;u<delta.magnitude;u+=11*s)Stroke(at+u*delta.normalized,at+(u+5*s)*delta.normalized,1*s,Color.gray);
                }
            }
            if(label!="")Fit(Centered(at-Vector2.up*17*s,92*s,16*s),label,caption);
            if(f.Kind==4)continue;
            LevelTicks(new Track{Alt=f.Alt,Speed=f.Speed},at,s);
            if(Vector2.Distance(Event.current.mousePosition,at)<18*s){
                string info=label+"   ALT "+(f.Alt>0?f.Alt.ToString():"–")+"   SPD "+(f.Speed>0?f.Speed.ToString():"–");
                var box=Centered(at+Vector2.up*37*s,195*s,20*s);Fill(box,PanelColor);Fit(box,info,caption);
            }
        }
    }
 }
}
