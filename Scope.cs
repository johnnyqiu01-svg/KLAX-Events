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
    int hoverId,previewId,lastPreview,askedSeq;
    // Pending wire orders outlive a gesture. Keep only one source of identity.
    int inFlightId {get{return sentOrder.Id;}}
    int inFlightOrder {get{return sentOrder.Order;}}
    int inFlightValue {get{return sentOrder.Value;}}
    float previewUntil,nextQuery;
    float[] path;
    bool adjusted;
    void ResetGestures(){
        clicked=hoverId=previewId=lastPreview=askedSeq=previewFocus=0;expireFocus=0;lastSnap=-1;
        previewUntil=nextQuery=0;
        adjusted=railMoving=secondTap=false;dragId=0;path=null;
        // Cancel unsent gestures, but keep a takeoff already acknowledged busy
        // within its original short deadline. A menu never extends that deadline.
        for(int n=buffered.Count;n>0;n--){
            var q=buffered.Dequeue();
            if(q.BusyRetry&&q.Until>Time.realtimeSinceStartup)buffered.Enqueue(q);
        }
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
        id=PreviewTarget;
        if(id!=previewFocus){previewFocus=id;expireFocus=Time.realtimeSinceStartup+.9f;nextQuery=0;previewId=0;}
        if(id==0||ShowingRoute(id)||Time.realtimeSinceStartup>=expireFocus)return;
        var t=Array.Find(remote.Planes,x=>x.Id==id);
        if(!t.Selectable||t.State==4)return;
        if(link==null||!Connected||dragId!=0||t.State==5||askedSeq==remote.Seq||Time.realtimeSinceStartup<nextQuery)return;
        askedSeq=remote.Seq;nextQuery=Time.realtimeSinceStartup+.32f;
        link.Send(Wire.Preview(remote.Shift,askedSeq,t.Id,null));
    }

    // Look up the path already held by the sim. Never run a guest aircraft
    // or trigger a host input action to obtain a forecast.
    static readonly System.Reflection.FieldInfo cachedPath=typeof(Aircraft).GetField("PathCache",Any);
    static readonly System.Reflection.MethodInfo forecast=typeof(Aircraft).GetMethod("GenerateFlyingPath",Any,null,new[]{typeof(int)},null);
    Aircraft commandAircraft;
    List<Vector3> commandLine;
    static void ObserveOrderPath(Aircraft __instance,List<Vector3> __0,bool __1){
        var s=currentSector;
        if(__1&&s!=null&&ReferenceEquals(s.commandAircraft,__instance))s.commandLine=__0;
    }
    byte[] ProcessOrder(SteamLink.Peer peer,Request q,out int result){
        float[] xy=null;
        try{
            denialFrame=-1;
            result=Handle(peer,q);
            if(denialFrame!=Time.frameCount&&AudioManager.instance){
                if(result==15)AudioManager.instance.PlayAngleTooSteep(0);
                else if(result==2||result==6||result==7||result==8||result>=12&&result<=14)
                    AudioManager.instance.PlayCanNotComply();
            }
            if(result==0&&q.Order!=2&&q.Order!=3&&q.Order!=5&&q.Order<10&&commandAircraft&&!Rolling(commandAircraft)){
                try{
                    // Some waypoint commands update the forecast without showing
                    // a line. Ask the same predictor used by ShowFlyingPath once.
                    if((commandLine==null||commandAircraft.NextWayPoint||commandAircraft.HARWNxtWP)&&forecast!=null)
                        commandLine=forecast.Invoke(commandAircraft,new object[]{900}) as List<Vector3>;
                    xy=SampleRoute(commandAircraft,commandLine);
                }catch(Exception e){Logger.LogWarning("Route unavailable. "+e.Message);}
            }
        }finally{commandAircraft=null;commandLine=null;}
        return Wire.Receipt(q,result,xy,Mathf.Clamp(Time.timeScale,.01f,32));
    }
    static float[] SampleRoute(Aircraft a,List<Vector3> points){
        if(points==null||points.Count<2)return null;
        points=ExtendIntercept(a,points);
        Vector2 origin=a.transform.position;
        int start=-1;float best=1;
        for(int i=0;i<points.Count;i++){
            float d=((Vector2)points[i]-origin).sqrMagnitude;
            if(d<best){best=d;start=i;}
            if(d<.0001f)break;
        }
        if(start<0||start==points.Count-1)return null;
        int count=Math.Min(47,points.Count-1-start);
        var xy=new float[2+2*count];xy[0]=origin.x;xy[1]=origin.y;
        for(int i=1;i<=count;i++){
            var p=points[start+i*(points.Count-1-start)/count];
            if(!(Mathf.Abs(p.x)<=128&&Mathf.Abs(p.y)<=128))return null;
            xy[2*i]=p.x;xy[2*i+1]=p.y;
        }
        return xy;
    }
    void PreviewPacket(SteamLink.Peer peer,byte[] b){
        int stamp;float[] xy;
        if(guest){
            if(!Connected)return;
            int id=Wire.PreviewID(b,remote.Shift,remote.Seq,lastPreview,true,out stamp,out xy);
            if(id==0||id!=PreviewTarget)return;
            lastPreview=stamp;path=xy;previewId=id;previewUntil=Mathf.Min(expireFocus,Time.realtimeSinceStartup+.75f);
        }else if(peer.Active&&Running&&link!=null&&Time.realtimeSinceStartup>=peer.NextPreview){
            int id=Wire.PreviewID(b,shift,serial,peer.LastPreview,false,out stamp,out xy);
            if(id==0)return;
            peer.LastPreview=stamp;peer.NextPreview=Time.realtimeSinceStartup+.22f;
            var a=AircraftManager.GetAircraft().FirstOrDefault(x=>x&&x.GetInstanceID()==id);
            if(!a||FlightMode(a)==0||Rolling(a))return;
            var line=cachedPath==null?null:cachedPath.GetValue(a) as List<Vector3>;
            if(forecast!=null&&(a.NextWayPoint||a.HARWNxtWP||line==null||line.Count<2))
                line=forecast.Invoke(a,new object[]{900}) as List<Vector3>??line;
            xy=SampleRoute(a,line);
            if(xy!=null)link.Send(Wire.Preview(shift,stamp,id,xy),false,false,peer);
        }
    }
    void DrawTrail(Track t,Vector2 p,float s){
        if(t.State==4||t.State==5||!t.Selectable)return;
        float[] line=path;float alpha=.87f;
        if(ShowingRoute(t.Id)){
            var e=echoes[t.Id];line=e.Points;
            float age=Time.unscaledTime-e.Start;
            alpha=age<.22f?1-Mathf.Pow(1-age/.22f,2):Mathf.Pow(Mathf.Clamp01(1-(age-.22f)/e.Fade),2);
        }else if(!FreshRadar||line==null||previewId!=t.Id||Time.realtimeSinceStartup>=previewUntil)return;
        // Trim the portion already flown as the next radar updates arrive.
        float nearest=float.PositiveInfinity;int at=0;
        for(int i=0;i<line.Length;i+=2){
            float d=(new Vector2(line[i],line[i+1])-new Vector2(t.X,t.Y)).sqrMagnitude;
            if(d<nearest){nearest=d;at=i;}else if(nearest<.4f&&d>nearest+.06f)break;
        }
        if(nearest>1)return;
        if(!ShowingRoute(t.Id))alpha*=Mathf.Clamp01((clickEnd-Time.realtimeSinceStartup)*5);
        float gap=Mathf.Max(11*s,.50f*PixelsPerUnit),next=22*s;
        float room=(t.State==5||t.State==3&&NearDeparture(new Vector2(t.X,t.Y)))?DeparturePreview*PixelsPerUnit:float.MaxValue;
        for(int i=at+2;i<line.Length;i+=2){
            var target=ScreenPoint(new Vector2(line[i],line[i+1]));
            var d=target-p;float len=d.magnitude;
            if(len>Screen.width*.35f||room<=0)break;
            if(len>room){d=d.normalized*room;len=room;}room-=len;
            if(len<.001f)continue;
            while(next<len){
                Icon(p+d*(next/len),8*s,5,new Color(1,1,1,alpha),Bearing(d));
                next+=gap;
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
