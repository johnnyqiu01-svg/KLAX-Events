using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    // Read the local realism controls, including wheel and secondary bindings.
    // The guest has no simulated aircraft under the cursor.
    static Func<int> FlightKeys(){
        try{
            var t=Type.GetType("MiniRealisticAirways.FlightBindings, MiniRealisticAirways",false);
            var m=t==null?null:t.GetMethod("PressedMask",Any);
            if(m!=null && m.IsStatic && m.ReturnType==typeof(int))
                return (Func<int>)Delegate.CreateDelegate(typeof(Func<int>),m);
        }catch(Exception){}
        return null;
    }
    Func<int> flightKeys=FlightKeys();
    int hoverId,previewId,lastPreview,askedSeq,inFlightId,inFlightOrder,inFlightValue;
    float previewUntil,nextQuery;
    float[] path;
    bool adjusted;
    void ResetGestures(){
        hoverId=previewId=lastPreview=askedSeq=inFlightId=0;
        previewUntil=nextQuery=sendAfter=0;
        adjusted=railMoving=secondTap=false;dragId=0;path=null;buffered.Clear();
    }
    int FlightMask(){
        if(flightKeys!=null){
            try{return flightKeys()&15;}
            catch(Exception e){flightKeys=null;Logger.LogWarning("Using default flight keys. "+e.Message);}
        }
        float wheel=Input.mouseScrollDelta.y;
        return ((Input.GetKeyDown(KeyCode.W)||wheel>0)?1:0)|
               ((Input.GetKeyDown(KeyCode.S)||wheel<0)?2:0)|
               (Input.GetKeyDown(KeyCode.D)?4:0)|(Input.GetKeyDown(KeyCode.A)?8:0);
    }
    void ApplyFlightKeys(Track t,int mask){
        if(!t.Selectable||t.State==4)return;
        for(int action=2;action<=3;action++){
            int step=mask&3;mask>>=2;
            if(step!=1&&step!=2)continue;
            int goal=action==2?t.Goal:t.SpeedGoal;
            if(goal==0)continue;
            if(awaiting!=0&&inFlightId==t.Id&&inFlightOrder==action)goal=inFlightValue;
            foreach(var q in buffered)if(q.Id==t.Id&&q.Order==action)goal=q.Value;
            int value=goal+(step==1?1:-1);
            if(value<1||value>(action==2?3:t.MaxSpeed))continue;
            if(dragId==t.Id)adjusted=true;
            Submit(t.Id,action,value);
        }
    }
    void GuestInput(){
        if(!guestReady||remote.Paused||Room.Visible||level.ShowingPauseMenu||level.ShowingOptions){
            ResetGestures();return;
        }
        FlushOrders();
        if(!Connected||link==null||railMoving)return;
        var pos=Input.mousePosition;
        var point=new Vector2(pos.x,Screen.height-pos.y);
        if(point.x<0||point.y<0||point.x>Screen.width||point.y>Screen.height||
           (controls&&controls.Contains(point)))return;
        int id=selectedPlane!=0?selectedPlane:hoverId;
        if(id!=0){
            var input=Array.Find(remote.Planes,x=>x.Id==id);
            if(input.Selectable&&input.State!=4)ApplyFlightKeys(input,FlightMask());
        }
        id=PreviewTarget;if(id==0)return;
        var t=Array.Find(remote.Planes,x=>x.Id==id);
        if(!t.Selectable||t.State==4)return;
        if(link==null||!Connected||dragId!=0||t.State==5||askedSeq==remote.Seq||Time.realtimeSinceStartup<nextQuery)return;
        askedSeq=remote.Seq;nextQuery=Time.realtimeSinceStartup+.32f;
        link.Send(Wire.Preview(remote.Shift,askedSeq,t.Id,null));
    }

    // Look up the path already held by the sim. Never run a guest aircraft
    // or trigger a host input action to obtain a forecast.
    static readonly System.Reflection.FieldInfo cachedPath=typeof(Aircraft).GetField("PathCache",Any);
    static float[] CurrentPath(Aircraft a){
        var points=cachedPath==null?null:cachedPath.GetValue(a) as List<Vector3>;
        Vector2 origin=a.transform.position;
        var xy=new List<float>(96){origin.x,origin.y};
        if(points!=null&&points.Count>1){
            int nearest=-1;float gap=1;
            for(int i=0;i<points.Count;i++){
                float d=((Vector2)points[i]-origin).sqrMagnitude;
                if(d<gap){gap=d;nearest=i;}
            }
            var last=origin;
            if(nearest>=0)for(int i=nearest+1;i<points.Count&&xy.Count<96;i++){
                Vector2 p=points[i];float d=(p-last).sqrMagnitude;
                if(d>9||Mathf.Abs(p.x)>120||Mathf.Abs(p.y)>120)break;
                if(d<.09f&&i<points.Count-1)continue;
                xy.Add(p.x);xy.Add(p.y);last=p;
            }
        }
        if(xy.Count<4){
            float angle=a.heading*Mathf.Deg2Rad;
            var end=origin+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*4;
            xy.Add(end.x);xy.Add(end.y);
        }
        return xy.ToArray();
    }
    void PreviewPacket(SteamLink.Peer peer,byte[] b){
        int stamp;float[] xy;
        if(guest){
            if(!Connected)return;
            int id=Wire.PreviewID(b,remote.Shift,remote.Seq,lastPreview,true,out stamp,out xy);
            if(id==0||id!=PreviewTarget)return;
            lastPreview=stamp;path=xy;previewId=id;previewUntil=Time.realtimeSinceStartup+.85f;
        }else if(peer.Active&&Running&&link!=null&&Time.realtimeSinceStartup>=peer.NextPreview){
            int id=Wire.PreviewID(b,shift,serial,peer.LastPreview,false,out stamp,out xy);
            if(id==0)return;
            peer.LastPreview=stamp;peer.NextPreview=Time.realtimeSinceStartup+.22f;
            var a=AircraftManager.GetAircraft().FirstOrDefault(x=>x&&x.GetInstanceID()==id);
            if(!a||FlightMode(a)==0||Rolling(a))return;
            link.Send(Wire.Preview(shift,stamp,id,CurrentPath(a)),false,false,peer);
        }
    }
    void DrawTrail(Track t,Vector2 p,float s){
        if(t.State==4||t.State==5||!t.Selectable)return;
        bool valid=path!=null&&previewId==t.Id&&Time.realtimeSinceStartup<previewUntil;
        float angle=t.Angle*Mathf.Deg2Rad;
        float next=22*s;
        for(int i=2;i<(valid?path.Length:4);i+=2){
            var target=valid?ScreenPoint(new Vector2(path[i],path[i+1])):p+new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*76*s;
            var d=target-p;float len=d.magnitude;
            if(len>Screen.width*.6f)break;
            if(len<.001f)continue;
            while(next<len){
                Icon(p+d*(next/len),6.6f*s,5,new Color(1,1,1,.87f),Bearing(d));
                next+=13*s;
            }
            next-=len;p=target;
        }
    }
    float PixelsPerUnit {get{return cam.pixelHeight/(2*cam.orthographicSize);}}
    float SnapRadius(bool ground,bool waypoint,float scale){
        float world=ground?TakeoffTask.TakeoffMagneticDistance:
            Aircraft.MagnetDist*(waypoint?.6f:.8f)*cam.orthographicSize/6.5f;
        return world>0?world*PixelsPerUnit:15*scale;
    }
    int ApproachEnd(int index,Track t){
        if(remote.BothEnds)return index;
        int first=index&~1;
        var r=strips[first/2];var p=new Vector2(t.X,t.Y);
        return (p-(Vector2)r.PILSStart.position).sqrMagnitude<(p-(Vector2)r.PILSEnd.position).sqrMagnitude?first:first+1;
    }
    void CommandArrow(Vector2 a,Vector2 b,float s,Color color){
        var d=b-a;float length=d.magnitude;
        if(length<17*s)return;
        float hdg=Mathf.Atan2(d.x,-d.y)*Mathf.Rad2Deg;
        var old=GUI.matrix;GUIUtility.RotateAroundPivot(hdg,a);
        Fill(new Rect(a.x-.85f*s,a.y-length+5*s,1.7f*s,Mathf.Max(0,length-19*s)),color);
        GUI.matrix=old;
        Icon(b-d.normalized*4*s,10*s,2,color,hdg);
    }
 }
}
