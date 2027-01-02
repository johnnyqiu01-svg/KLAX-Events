using System;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    // These are small procedural scope symbols. All targets are host IDs or
    // runway indices, never arbitrary map coordinates in a network request.
    static readonly Texture2D[] symbols=new Texture2D[15];
    Frame previousFrame;
    int dragId;
    Vector2 press;
    static Color32[] SymbolPixels(int kind,int n){
        var pixels=new Color32[n*n];
        for(int i=0;i<pixels.Length;i++){
            float x=System.Math.Abs((i%n+.5f)*2/n-1),y=(i/n+.5f)*2/n-1;
            if(kind>=7){
                // Three chevrons in one draw. Kind 7..10 altitude, 11..14 speed.
                int value=(kind-7)%4;
                float u=kind<11?x*2.1f:System.Math.Abs(y)*2.1f,v=kind<11?y*2.1f:((float)(i%n+.5f)*2/n-1)*2.1f;
                byte alpha=0;
                for(int j=1;j<=3;j++){
                    float z=v-(j-2)*.76316f+.68f*u;
                    if(u<.96f&&z>.08f&&z<.70f)alpha=(byte)(j<=value?255:56);
                }
                pixels[i]=new Color32(255,255,255,alpha);continue;
            }
            bool on=kind==0?x*x+y*y<.94f:
                kind==1?System.Math.Max(x,System.Math.Abs(y))<.94f:
                kind==2?y>-.8f&&x<(.98f-y)*.54f:
                kind==3?(x<.26f||System.Math.Abs(y)<.26f):
                kind==6?x<.96f&&y<.70f-.68f*x&&y>.08f-.68f*x:
                kind==5?x<.82f&&y<.92f-1.86f*x&&y>-.08f-.96f*x:
                (x<.103f&&y>-.87f&&y<.80f)||(x*x+(y-.8f)*(y-.8f)<.0106f)||
                (x<.88f&&y<.34f-x*.59f&&y>.015f-x*.39f)||
                (x<.39f&&y<-.47f-x*.55f&&y>-.75f-x*.27f);
            pixels[i]=new Color32(255,255,255,on?(byte)255:(byte)0);
        }
        return pixels;
    }
    Texture2D SymbolTexture(int kind,Color32[] prepared=null){
        if(symbols[kind])return symbols[kind];
        // Rasterize the local symbol at high resolution once. White RGB
        // even outside the shape avoids dark fringes in the smaller mip levels.
        int n=kind>=7?128:256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        tex.filterMode=FilterMode.Trilinear;
        var pixels=prepared??SymbolPixels(kind,n);
        tex.wrapMode=TextureWrapMode.Clamp;tex.SetPixels32(pixels);tex.Apply(true,true);
        return symbols[kind]=tex;
    }
    void Icon(Vector2 p,float diameter,int kind,Color color,float angle=0){
        if(angle==0){
            GUI.color=color;
            GUI.DrawTexture(Centered(p,diameter,diameter),SymbolTexture(kind));GUI.color=Color.white;
            return;
        }
        var old=GUI.matrix;
        GUIUtility.RotateAroundPivot(angle,p);
        GUI.color=color;
        GUI.DrawTexture(new Rect(p.x-diameter/2,p.y-diameter/2,diameter,diameter),SymbolTexture(kind));
        GUI.color=Color.white;GUI.matrix=old;
    }
    static Color Ink(Track t){return t.R+t.G+t.B<45?Color.white:(Color)new Color32(t.R,t.G,t.B,255);}
    static readonly Color Slate=new Color(.22f,.23f,.25f,.94f);
    static readonly Color Mint=new Color(.66f,.93f,.58f);
    static readonly Color ClosedInk=new Color(.98f,.35f,.32f);
    Vector2 Plot(Track t){
        var pos=Smoothed(t);
        var point=ScreenPoint(pos);
        // Show inbound aircraft beyond the current camera at the edge.
        // Keep their target inside the viewport for touch and mouse users.
        if(t.State==1||t.State==2||t.State==3){
            float pad=24*ScopeScale;
            var v=cam.pixelRect;
            var center=new Vector2(v.center.x,Screen.height-v.center.y);
            var delta=point-center;
            float ratio=Mathf.Max(Mathf.Abs(delta.x)/Mathf.Max(1,v.width*.5f-pad),
                Mathf.Abs(delta.y)/Mathf.Max(1,v.height*.5f-pad));
            if(ratio>1)point=center+delta/ratio;
            if(point.y>Screen.height-2*pad)point.y=Screen.height-2*pad;
            // Controls yield to nearby tracks.
            if(point.x>Screen.width-7*pad)point.y=Mathf.Max(point.y,Mathf.Lerp(pad,3.6f*pad,Mathf.Clamp01((point.x-Screen.width+7*pad)/(2*pad))));
            if(remote.Alert.Kind>=0&&point.y<3.5f*pad)point.y=Mathf.Max(point.y,Mathf.Lerp(pad,3.5f*pad,Mathf.Clamp01((10*pad-Mathf.Abs(point.x-center.x))/(2*pad))));
        }
        return point;
    }
    static int Bearing(Vector2 v){return (Mathf.RoundToInt(Mathf.Atan2(v.x,-v.y)*Mathf.Rad2Deg/5)*5+360)%360;}
    bool EastEnd(int i){return EndPoint(i,true).x>EndPoint(i^1,true).x;}
    string EndName(int end){return StripNames[end/2].Split('/')[EastEnd(end)?0:1].Trim();}
    Vector2 EndPoint(int end,bool ground){
        var r=strips[end/2];
        if(ground)return ScreenPoint((end%2==0?r.TakeoffStart:r.TakeoffEnd).transform.position);
        return ScreenPoint((end%2==0?r.PILSStart:r.PILSEnd).position);
    }
    bool Locked(int end,bool ground){
        return ground&&(remote.Held&(1<<(end/2)))!=0||(((ground?remote.Alert.Departures:remote.Closed)>>end)&1)!=0;
    }
    int ClosestEnd(Vector2 p,bool ground,float s,Track chosen,out float d){
        int best=-1;d=Mathf.Max(SnapRadius(ground,false,s),ground?22*s:12*s);
        for(int i=0;i<8;i++){
            float distance=Vector2.Distance(EndPoint(i,true),p);
            if(!ground)distance=Mathf.Min(distance,Vector2.Distance(EndPoint(i,false),p));
            if(ground){
                var x=EndPoint(i,true);var axis=EndPoint(i^1,true)-x;
                distance=Mathf.Min(distance,Vector2.Distance(p,x+axis*Mathf.Clamp(Vector2.Dot(p-x,axis)/Mathf.Max(1,axis.sqrMagnitude),0,.42f)));
            }
            if(ground&&i==lastSnap)distance=Mathf.Max(0,distance-2*s);
            if(distance<d){d=distance;best=ground?i:ApproachEnd(i,chosen);}
        }
        if(ground)lastSnap=best;
        return best;
    }
    void ClearMargins(){
        if(Event.current.type!=EventType.Repaint)return;
        var v=cam.pixelRect;
        if(v.yMin>0)Fill(new Rect(0,Screen.height-v.yMin,Screen.width,v.yMin),Color.black);
        if(v.yMax<Screen.height)Fill(new Rect(0,0,Screen.width,Screen.height-v.yMax),Color.black);
        if(v.xMin>0)Fill(new Rect(0,0,v.xMin,Screen.height),Color.black);
        if(v.xMax<Screen.width)Fill(new Rect(v.xMax,0,Screen.width-v.xMax,Screen.height),Color.black);
    }
    Vector2? railAnchor;
    Vector2 grab;
    Rect railBox,tapBox;
    bool railMoving,secondTap;
    int trayFor,traySide;
    static int ApronCount(Frame frame){
        int occupied=0,capacity=0;
        foreach(var t in frame.Planes)if(t.State==4){
            occupied++;
            if(t.Y>=1&&t.Y<=64&&t.X>=1&&t.X<=t.Y)capacity=Math.Max(capacity,(int)t.Y);
        }
        return Math.Max(4,Math.Max(occupied,Math.Max(capacity,frame.Slots)));
    }
    float SlotStep(int capacity,float s){
        return Mathf.Min(Mathf.Max(54*s,cam.pixelHeight/12f),Screen.width*.55f/Mathf.Max(1,capacity));
    }
    Vector2 RailCenter(float s,int capacity){
        // The standard apron starts 75 px left of center and 56.25 px
        // above the bottom in a 960 x 540 viewport. Use the camera's active
        // area on letterboxed displays, then allow independent repositioning.
        var view=cam.pixelRect;
        if(!railAnchor.HasValue)return new Vector2(view.center.x+view.height/144f,
            Screen.height-view.yMin-view.height*5/48f);
        var anchor=railAnchor.Value;
        float half=Mathf.Max(127*s,SlotStep(capacity,s)*Mathf.Max(2.28f,capacity*.5f))+8*s;
        float left=half,right=Screen.width-half;
        float y=Mathf.Clamp(anchor.y*Screen.height,112*s,Screen.height-54*s);
        if(y>Screen.height-175*s)left+=135*s;
        return new Vector2(Mathf.Clamp(anchor.x*Screen.width,Mathf.Min(left,right),right),y);
    }
    Vector2 SlotPoint(Track t,int index,int capacity,float s){
        int slot=t.X>=1&&t.X<=capacity&&t.X<=t.Y?(int)t.X-1:index;
        float origin=capacity==4?1.75f:(capacity-1)*.5f;
        return RailCenter(s,capacity)+new Vector2((slot-origin)*SlotStep(capacity,s),0);
    }
    // Pick once on tap. Moving traffic must never shift a button under the cursor.
    Rect LayoutTray(Track chosen,float u,float s){
        float w=u*4,h=(chosen.State==4?31:67)*s;
        int lightest=int.MaxValue;
        var result=new Rect();
        for(int side=0;side<4;side++){
            if(trayFor==chosen.Id&&side!=traySide)continue;
            float x=(Screen.width-w)*.5f;
            // Reserve the bottom band for order receipts, even before one arrives.
            float y=Screen.height-h-42*s;
            if(side==0&&railBox.height>0)y=Mathf.Min(y,railBox.y-8*s-h);
            if(side==1)x=Screen.width-w-10*s;
            if(side==2)x=145*s;
            if(side==3)y=149*s;
            var candidate=new Rect(Mathf.Clamp(x,0,Screen.width-w),Mathf.Clamp(y,85*s,Screen.height-h-6*s),w,h);
            int cost=candidate.Overlaps(railBox)?100:0;
            var pad=new Rect(candidate.x-24*s,candidate.y-22*s,w+48*s,h+44*s);
            foreach(var t in remote.Planes)if(t.State!=4&&pad.Contains(Plot(t)))cost+=t.Id==chosen.Id?20:3;
            foreach(var f in remote.Fixes)if(pad.Contains(ScreenPoint(new Vector2(f.X,f.Y))))cost+=2;
            if(cost<lightest){result=candidate;lightest=cost;traySide=side;}
            if(cost==0)break;
        }
        trayFor=chosen.Id;
        return result;
    }
    void ExitGuide(Track t,Vector2 p,float s){
        Vector2 target;
        if(t.HasExit)target=ScreenPoint(new Vector2(t.ExitX,t.ExitY));
        else if(t.State==4||t.State==5){
            int matches=0;target=Vector2.zero;
            foreach(var w in remote.Fixes){
                if(w.R!=t.R||w.G!=t.G||w.B!=t.B||w.Shape!=t.Shape)continue;
                target=ScreenPoint(new Vector2(w.X,w.Y));matches++;
            }
            if(matches!=1)return;
        }else return;
        var d=target-p;
        float len=d.magnitude;
        if(len>Screen.width*2||len<20*s)return;
        var ink=Ink(t);ink.a=.82f;
        for(float at=22*s;at<len-8*s;at+=12*s)Icon(p+d*(at/len),3*s,0,ink);
        Icon(target,17*s,t.Shape,Color.white);Icon(target,12*s,t.Shape,Ink(t));
    }
    void LevelTicks(Track t,Vector2 p,float s){
        for(int k=0;k<2;k++){
            int value=k==0?t.Alt:t.Speed,goal=k==0?t.Goal:t.SpeedGoal;
            if(value==0&&goal==0)continue;
            float phase=(remote.Phase/255f+(remote.Paused?0:Mathf.Clamp(Time.realtimeSinceStartup-received,0,.2f)))%1;
            int lit=goal!=0&&phase<.5f?goal:value;
            var q=p+(k==0?new Vector2(-10,12.2f):new Vector2(12.8f,10))*s;
            Icon(q,15.96f*s,7+4*k+Mathf.Clamp(lit,0,3),Color.white);
        }
    }
    int deckStops;
    void DrawDeck(float s){
        var e=Event.current;if(e.type==EventType.Layout)return;
        var mouse=e.mousePosition;
        bool blocked=ReportPaused||placing||!FreshRadar||remote.Paused||!guestReady||(controls&&controls.Contains(mouse));
        bool down=e.type==EventType.MouseDown&&e.button==0&&!blocked;
        bool up=e.type==EventType.MouseUp&&e.button==0;
        if(e.type==EventType.MouseDown&&e.button==1&&!blocked){
            CancelHold();
            if(railMoving||selectedPlane==0&&railBox.Contains(mouse))railAnchor=null;
            railMoving=secondTap=false;selectedPlane=dragId=trayFor=0;e.Use();return;
        }
        if(railMoving){
            if(up||remote.Paused||e.type==EventType.MouseDown){railMoving=false;return;}
            if(e.type==EventType.MouseDrag){
                var next=mouse-grab;
                railAnchor=new Vector2(next.x/Screen.width,next.y/Screen.height);
                e.Use();return;
            }
        }
        bool held=dragId!=0&&selectedPlane==dragId;
        bool moved=held&&Deliberate(press,mouse,s);
        if(up&&held&&(blocked||adjusted&&!moved)){selectedPlane=dragId=0;adjusted=false;return;}
        bool drop=up&&!blocked&&moved;
        if(up){dragId=0;adjusted=false;}
        // A press followed by a short release opens the optional tap controls.
        // A continuous drag never opens or hits the button strip.
        if(up&&held&&!drop){
            clicked=selectedPlane;clickEnd=Time.realtimeSinceStartup+.9f;previewFocus=0;previewUntil=0;nextQuery=0;
            if(secondTap)selectedPlane=0;
            secondTap=false;trayFor=0;return;
        }
        if(e.type==EventType.MouseDrag&&dragId!=0){e.Use();return;}
        bool paint=e.type==EventType.Repaint;
        int count=ApronCount(remote),index=0,pick=0,waypoint=0;
        var rail=RailCenter(s,count);
        float cx=rail.x,cy=rail.y;
        float gap=SlotStep(count,s),span=Mathf.Max(Mathf.Max(127*s,2.28f*gap),gap*count*.5f);
        railBox=count==0?new Rect():new Rect(cx-span,cy-21*s,2*span,42*s);
        bool onBar=count>0&&Mathf.Abs(mouse.x-cx)<span&&Mathf.Abs(mouse.y-cy)<12*s;
        Track chosen=new Track();Vector2 from=Vector2.zero,fixPos=Vector2.zero;
        foreach(var t in remote.Planes){if(t.Id==selectedPlane)chosen=t;}
        bool ground=chosen.State==4,inbound=chosen.State==1||chosen.State==2;
        float u=Mathf.Min(108*s,Screen.width*.15f);
        tapBox=chosen.Selectable&&!held?LayoutTray(chosen,u,s):new Rect();
        if(!chosen.Selectable)trayFor=0;
        float nearest=19*s,nearFix=SnapRadius(false,true,s);
        if(paint){
            BeginLabels(s);
            GuestPairs(s);
            for(int i=0;i<2;i++)if(skipPairVisual&&(remote.Pairs&(1<<i))!=0){
                for(int j=4*i;j<4*i+2;j++){
                    var a=EndPoint(j,false);
                    var d=EndPoint(j+2,false)-a;
                    var matrix=GUI.matrix;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
                    Fill(new Rect(a.x,a.y-s,d.magnitude,2*s),new Color(.32f,.88f,.75f,.42f));
                    GUI.matrix=matrix;
                }
            }
            if(count>0){
                Color bar=new Color(.47f,.47f,.47f,railMoving||onBar?.96f:.71f);
                Fill(new Rect(cx-span+6*s,cy-6*s,2*span-12*s,12*s),bar);
                Icon(new Vector2(cx-span+6*s,cy),12*s,0,bar);
                Icon(new Vector2(cx+span-6*s,cy),12*s,0,bar);
                for(int j=0;j<Math.Min(count,remote.Slots);j++){
                    var slot=SlotPoint(new Track(),j,count,s);
                    Icon(slot,Mathf.Min(gap,Mathf.Max(42*s,gap*.75f)),0,new Color(.5f,.5f,.5f,.42f));
                }
            }
        }
        foreach(var w in remote.Fixes){
            Vector2 p=ScreenPoint(new Vector2(w.X,w.Y));
            float d=Vector2.Distance(mouse,p);
            if(d<nearFix&&chosen.Selectable&&!ground){waypoint=w.Id;nearFix=d;fixPos=p;}
            if(paint){
                bool match=chosen.State==4&&chosen.Shape==w.Shape&&chosen.R==w.R&&chosen.G==w.G&&chosen.B==w.B||chosen.HasExit&&Mathf.Abs(w.X-chosen.ExitX)+Mathf.Abs(w.Y-chosen.ExitY)<.01f;
                if(match||w.Id==waypoint)Icon(p,21*s,w.Shape,Color.white);
                Icon(p,(match||w.Id==waypoint?15:13)*s,w.Shape,Ink(w));
            }
        }
        foreach(var t in remote.Planes){
            if(t.State==7){if(paint)ArrivalCue(t,s);continue;}
            bool queued=t.State==4;
            var p=queued?SlotPoint(t,index++,count,s):paint?plotted[t.Id]:Plot(t);
            bool selected=t.Id==selectedPlane;
            if(selected)from=p;
            float d=Vector2.Distance(mouse,p);
            if(t.Selectable&&d<nearest){nearest=d;pick=t.Id;}
            if(!paint)continue;
            bool over=!blocked&&!railMoving&&d<16*s&&selectedPlane==0&&t.Selectable;
            if(ShowingRoute(t.Id)||t.Id==PreviewTarget&&t.FinalPath==null)DrawTrail(t,p,s);
            if(t.ProtectedStrip!=0&&FreshRadar)ParallelMark(p,s,t.State==6);
            if(t.State==6){Icon(p,16*s,4,Lit(t)?StopColor:Color.gray,t.Angle);continue;}
            if(queued){
                float size=Mathf.Min(gap,Mathf.Max(42*s,gap*.75f));
                if(selected&&held&&moved){Icon(p,size,0,new Color(.5f,.5f,.5f,.24f));continue;}
                Icon(p,size,0,selected||over?new Color(.89f,.89f,.89f,.82f):new Color(.48f,.48f,.48f,.76f));
                float ring=size*(over||selected?.74f:.57f);
                Icon(p,ring,t.Shape,Ink(t));Icon(p,ring*.78f,t.Shape,Slate);
                Icon(p,ring*.57f,4,Color.white);
                if(over||selected&&!held)Fit(new Rect(p.x-gap/2,cy+size/2,gap,18*s),t.Call,caption);
                continue;
            }
            bool outgoing=t.State==3||t.State==5;
            var off=ScreenPoint(new Vector2(t.X,t.Y));
            if(t.State==1&&!over&&!selected&&!cam.pixelRect.Contains(new Vector2(off.x,Screen.height-off.y))){
                float distance=Mathf.Max(0,(off-p).magnitude/PixelsPerUnit-.4f);
                Icon(p,23*s,1,Lit(t)?StopColor:new Color(.65f,.65f,.65f,.66f),45);
                Icon(p,16*s,1,Slate,45);
                Fit(new Rect(p.x-8*s,p.y-7*s,16*s,14*s),distance.ToString(distance<10?"0.0":"00"),caption);
                continue;
            }
            float diameter=(selected||over?36:outgoing?31:32)*s;
            float tilt=outgoing?0:45;
            int shape=outgoing?t.Shape:1;
            Color edge=selected||over?Color.white:t.State==2?new Color(.65f,.65f,.65f):outgoing?Ink(t):new Color(.79f,.79f,.8f);
            if(Lit(t))edge=StopColor;
            Icon(p,diameter,shape,edge,tilt);
            Icon(p,diameter-5*s,shape,Slate,tilt);
            Icon(p,diameter*.62f,4,t.State==0?Color.gray:Color.white,SmoothedAngle(t));
            if(t.State==1||t.State==2||t.State==3){
                var delta=ScreenPoint(new Vector2(t.X,t.Y))-p;
                if(delta.sqrMagnitude>64*s*s)Icon(p+delta.normalized*19*s,9*s,2,Color.white,Bearing(delta));
            }
            LevelTicks(t,p,s*1.23f);if(t.Native!=0)NativeBadge(t,p,s);
            if((showCalls||selected||over)&&!string.IsNullOrEmpty(t.Call))Tag(t.Id,p,s,t.Call,outgoing?Gold:Cyan);
        }
        if(!blocked&&HoldFix(s,mouse,pick,onBar))return;
        if(paint)hoverId=blocked||railMoving?0:pick;
        if(down&&pick==0&&onBar&&!tapBox.Contains(mouse)){
            grab=mouse-rail;railMoving=true;selectedPlane=dragId=trayFor=0;e.Use();return;
        }
        if(chosen.Selectable&&FreshRadar&&!placing){
            bool click=down||drop;
            if(!held&&!(down&&pick!=0&&pick!=selectedPlane)){
                float buttons=tapBox.center.x;
                float y=tapBox.yMax-31*s;
                if(ground||inbound){
                    float cell=u*.50f;
                    for(int i=0;i<8;i++){
                        var rect=new Rect(buttons+(i-4)*cell+2*s,y,cell-4*s,31*s);
                        bool closed=Locked(i,ground)||inbound&&ApproachEnd(i,chosen)!=i;
                        if(OrderButton(rect,(closed?"x ":"")+EndName(i),!closed,click,ground?5:7,i))return;
                        if(paint)Fill(new Rect(rect.x,rect.yMax-2*s,rect.width,2*s),closed?ClosedInk:ground?Gold:Mint);
                    }
                }else if(chosen.State==3){
                    if(OrderButton(new Rect(buttons-1.1f*u,y,2.2f*u,31*s),Ui.T(chosen.Alt==1?"Climb first":"Direct to exit"),
                        chosen.HasExit&&chosen.Alt!=1,click,4,0))return;
                }
                if(StepButtons(buttons-2*u,y-36*s,u,s,"ALT",chosen.Alt,chosen.Goal,3,2,down)||
                   StepButtons(buttons,y-36*s,u,s,"SPD",chosen.Speed,chosen.SpeedGoal,chosen.MaxSpeed,3,down))return;
                if(tapBox.Contains(mouse)&&(chosen.State!=5||chosen.Speed>0&&mouse.y<y))return;
            }
            float distance=float.MaxValue;
            int end=ground||inbound?ClosestEnd(mouse,ground,s,chosen,out distance):-1;
            if(!ground&&waypoint!=0&&nearFix<distance)end=-1;
            if(paint&&(ground||inbound)){
                for(int i=0;i<8;i++){
                    if(inbound&&ApproachEnd(i,chosen)!=i)continue;
                    bool closed=Locked(i,ground);
                    var target=EndPoint(i,ground);
                    if(closed)deckStops|=1<<i;
                    EndGlyph(i,target,s,closed,end==i,closed?(((ground?remote.Alert.Departures:remote.Closed)&(1<<i))!=0?StopColor:Gold):ground?Gold:Mint);
                }
            }
            bool inside=mouse.x>0&&mouse.x<Screen.width&&mouse.y>0&&mouse.y<Screen.height;
            bool overQueue=railBox.Contains(mouse);
            bool aim=!blocked&&inside&&(!held||moved)&&(!overQueue||drop)&&(drop||pick==0||pick==selectedPlane);
            if(aim&&(click||paint)&&!(down&&pick==selectedPlane)){
                if(end>=0||waypoint!=0){
                    bool closed=end>=0&&Locked(end,ground);
                    if(paint){
                        var target=end>=0?EndPoint(end,ground):fixPos;
                        if(ground&&held&&!closed)Icon(target,20*s,4,Ink(chosen));
                        if(ground){var v=target-from;Stroke(target-v.normalized*Mathf.Min(52*s,v.magnitude),target,1.2f*s,closed?StopColor:Color.white);}
                        else CommandArrow(from,target,s,closed?StopColor:Color.white);
                        string text=end<0?Ui.T("Waypoint"):(Ui.T(ground?"Takeoff":"Landing")+"  "+EndName(end));
                        float width=Mathf.Min(170*s,caption.CalcSize(new GUIContent(text)).x+16*s);
                        float left=end<0?target.x-width/2:end%2==0?target.x+16*s:target.x-width-16*s;
                        var box=new Rect(Mathf.Clamp(left,0,Screen.width-width),Mathf.Max(0,target.y-25*s),width,22*s);
                        Fill(box,PanelColor);Fit(box,text,caption);
                    }
                    if(click){
                        if(end>=0){if(!closed)Issue(ground?5:7,end);else{if(AudioManager.instance)AudioManager.instance.PlayCanNotComply();RejectEnd(end);feedbackCall=chosen.Call;Feedback(ground&&(remote.Held&(1<<(end/2)))!=0?12:6);selectedPlane=0;}}
                        else if(chosen.State==3&&chosen.HasExit&&(fixPos-ScreenPoint(new Vector2(chosen.ExitX,chosen.ExitY))).sqrMagnitude<1)Issue(4,0);
                        else Issue(chosen.State==2?9:6,waypoint);
                        e.Use();return;
                    }
                }else if(ground){
                    if(held&&paint){
                        Icon(mouse,33*s,chosen.Shape,Ink(chosen));Icon(mouse,27*s,chosen.Shape,Slate);
                        Icon(mouse,21*s,4,Color.white);
                    }
                }else if((moved||drop)&&Vector2.Distance(mouse,from)>Mathf.Max(9*s,.28f*PixelsPerUnit)){
                    int hdg=Bearing(mouse-from);
                    if(paint){
                        CommandArrow(from,mouse,s,new Color(1,1,1,.86f));
                        Fit(new Rect(Mathf.Clamp(mouse.x+6*s,0,Screen.width-54*s),Mathf.Clamp(mouse.y,0,Screen.height-24*s),54*s,24*s),hdg.ToString("000")+"\u00b0",caption);
                    }
                    if(drop){Issue(chosen.State==2?8:0,hdg);e.Use();return;}
                }
            }
            if(drop){selectedPlane=0;e.Use();return;}
        }
        if(down&&pick!=0){lastSnap=-1;
            secondTap=selectedPlane==pick;
            selectedPlane=dragId=pick;press=mouse;adjusted=false;
            if(awaiting==0)feedbackUntil=0;
            e.Use();
        }
    }
 }
}
