using System;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    // Realistic mode accepts outbound handoffs at Normal or High. Never
    // alter flight levels, hand off manually or override a traffic advisory.
    string lowExit;
    float nextExitCheck;
    bool altitudeChecked;
    Type altitudeType;
    System.Reflection.FieldInfo altitude,goalAltitude,altitudeDisabled;
    void BindLevels(){
            if(!altitudeChecked){
                altitudeChecked=true;
                foreach(var a in AppDomain.CurrentDomain.GetAssemblies()){
                    if(a.GetName().Name!="MiniRealisticAirways")continue;
                    var type=a.GetType("MiniRealisticAirways.AircraftAltitude");
                    if(type==null)break;
                    altitude=type.GetField("altitude_",Any);
                    goalAltitude=type.GetField("targetAltitude_",Any);
                    altitudeDisabled=type.GetField("altitudeDisabled_",Any);
                    if(altitude!=null && goalAltitude!=null && altitudeDisabled!=null)altitudeType=type;
                    BindCommands(a);
                    break;
                }
            }
    }
    void CheckExitAltitude(float dt){
        if(!exitAlerts || (nextExitCheck-=dt)>0)return;
        nextExitCheck=.45f;
        lowExit=null;
        try{
            BindLevels();
            if(altitudeType==null||!WaypointManager.Instance)return;
            float nearest=4.5f;
            foreach(var plane in AircraftManager.Instance.outboundAircraft){
                if(!plane||plane.direction!=Aircraft.Direction.Outbound||plane.state!=Aircraft.State.Flying)continue;
                Waypoint w;
                if(!WaypointManager.Instance.TryGetWaypoint(plane.colorCode,plane.shapeCode,out w)||!w)continue;
                Vector2 delta=w.transform.position-plane.transform.position;
                float d=delta.magnitude;
                if(d>nearest||d<.1f||Mathf.Abs(Mathf.DeltaAngle(plane.heading,Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg))>50)continue;
                var alt=plane.GetComponent(altitudeType);
                if(!alt||(bool)altitudeDisabled.GetValue(alt)||Convert.ToInt32(altitude.GetValue(alt))!=1||
                    Convert.ToInt32(goalAltitude.GetValue(alt))>=2)continue;
                nearest=d;lowExit=plane.callsign;
            }
        }catch(Exception e){
            altitudeType=null;lowExit=null;
            Logger.LogWarning("Departure altitude advisory unavailable. "+e.Message);
        }
    }
    void DrawExit(float s,Notice n){
        string call=lowExit;
        if(guest){
            if(!exitAlerts||remote.Paused||remote.Low==0)return;
            call=remote.Planes[remote.Low-1].Call;
        }else if(!Running)return;
        if(string.IsNullOrEmpty(call))return;
        string text=call+"   /   "+Local(Words.ExitHint(language));
        float width=Mathf.Min(Screen.width*.75f,caption.CalcSize(new GUIContent(text)).x+30*s);
        float left=(Screen.width-width)*.5f,top=(n.Kind==-2?12:75)*s;
        var box=new Rect(left,top,width,27*s);
        Fill(box,PanelColor);
        Fill(new Rect(left,top,3*s,27*s),new Color(1,.77f,.24f));
        Fit(new Rect(left+5*s,top,width-10*s,27*s),text,caption);
    }
    GUIStyle title,caption;
    string language,lastCode;
    string[] words;
    Font uiFont;
    static readonly Color PanelColor=new Color(.045f,.055f,.08f,.94f);
    static readonly Color Cyan=new Color(.45f,.91f,1);
    string Local(string text){return language=="ar"?ArabicSupport.ArabicFixer.Fix(text,false,false):text;}
    void Fonts(float scale){
        string code=Ui.Language;
        if(title==null || lastCode!=code || uiFont!=Ui.Face){
            callWidths.Clear();lastCode=language=code;words=Words.Rows[language];uiFont=Ui.Face;
            title=new GUIStyle(GUI.skin.label);caption=new GUIStyle(GUI.skin.label);
            title.alignment=caption.alignment=TextAnchor.MiddleCenter;
            title.richText=caption.richText=false;
            title.normal.textColor=caption.normal.textColor=Color.white;
            title.padding=caption.padding=new RectOffset(0,0,0,0);
            if(uiFont)title.font=caption.font=uiFont;
            title.fontStyle=FontStyle.Bold;
            if(Tracing)TraceInfo("Radar locale "+code+" -> "+language);
        }
        title.fontSize=Mathf.RoundToInt(17*scale);caption.fontSize=Mathf.RoundToInt(14*scale);
    }
    static void Fill(Rect box,Color color){
        GUI.color=color;GUI.DrawTexture(box,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    static void Fit(Rect rect,string text,GUIStyle style){
        int size=style.fontSize;
        float width=style.CalcSize(new GUIContent(text)).x;
        if(width>rect.width)style.fontSize=Mathf.Max(8,(int)(size*rect.width/width));
        GUI.Label(rect,text,style);style.fontSize=size;
    }
    bool showCalls=true;
    readonly System.Collections.Generic.List<Rect> tags=new System.Collections.Generic.List<Rect>();
    void HostLabels(float s){
        if(!showCalls||!Running||Event.current.type!=EventType.Repaint)return;
        BeginLabels(s);
        foreach(var a in picture){
            if(!a||a.state==Aircraft.State.TouchedDown||a.state==Aircraft.State.Crashed||string.IsNullOrEmpty(a.callsign))continue;
            Vector2 p;if(!plotted.TryGetValue(a.GetInstanceID(),out p))continue;
            if(p.x<0||p.y<0||p.x>Screen.width||p.y>Screen.height)continue;
            Tag(a.GetInstanceID(),p,s,a.callsign,a.direction==Aircraft.Direction.Outbound?Gold:Cyan);
        }
    }
    readonly System.Collections.Generic.Dictionary<string,float> callWidths=new System.Collections.Generic.Dictionary<string,float>();
    int callSize;
    void Tag(int id,Vector2 p,float s,string call,Color ink){
            float textWidth;
            if(callSize!=caption.fontSize||callWidths.Count>=256){callWidths.Clear();callSize=caption.fontSize;}
            if(!callWidths.TryGetValue(call,out textWidth))callWidths[call]=textWidth=caption.CalcSize(new GUIContent(call)).x;
            float width=Mathf.Clamp(textWidth+6*s,36*s,104*s);
            var box=PlaceTag(id,p,width,s);
            tags.Add(box);
            Fill(box,new Color(.04f,.06f,.08f,.72f));
            GUI.color=ink;
            if(textWidth>width)Fit(box,call,caption);else GUI.Label(box,call,caption);GUI.color=Color.white;
    }
    static readonly Color Gold=new Color(1,.77f,.34f);
    static readonly string[] results={"Accepted","Busy","Declined","Expired","Paused","No reply","Declined","Landing","Climb first","Declined","Busy","Expired"};
    string Reason(int result){
        return result==15?V(5):result==12?V(6):result==13?"ALT ×":result==14?"SPD ×":result==6?Local(words[14]):result==7?Ui.T("Landing")+" ×":result==9?"NORDO":Ui.T(results[Mathf.Clamp(result,0,11)]);
    }
    string OrderStatus(){
        if(buffered.Count>0&&awaiting==0)return Ui.T("Waiting");
        if(Time.realtimeSinceStartup<feedbackUntil)return feedbackCall+"   /   "+(awaiting!=0?Ui.T("Waiting"):Reason(feedback));
        if(selectedPlane==0)return Ui.T("Select a flight");
        var plane=Array.Find(remote.Planes,t=>t.Id==selectedPlane);
        return plane.Call+(plane.State==5?"   /   "+Ui.T("After takeoff"):plane.State==4?"   /   "+Ui.T("Takeoff"):plane.State==2?"   /   "+Ui.T("Landing"):"");
    }
    bool OrderButton(Rect box,string label,bool enable,bool click,int order,int value){
        bool over=box.Contains(Event.current.mousePosition);
        enable=enable&&!remote.Paused&&buffered.Count<4;
        Fill(box,enable&&over?new Color(.34f,.34f,.34f):new Color(.20f,.20f,.20f,.96f));
        GUI.color=enable?Color.white:Color.gray;
        Fit(box,label,caption);GUI.color=Color.white;
        if(!click||!over)return false;
        if(enable)Issue(order,value);
        Event.current.Use();return true;
    }
    bool StepButtons(float x,float y,float u,float s,string name,int current,int goal,int limit,int order,bool click){
        if(current==0)return false;
        float gap=3*s,h=31*s,button=u*.48f;
        var center=new Rect(x+button+gap,y,2*(u-button-gap),h);
        Fill(center,PanelColor);
        Fit(center,name+" "+current+(goal>0&&goal!=current?" > "+goal:""),caption);
        return OrderButton(new Rect(x+gap,y,button-gap,h),"-",goal>1,click,order,goal-1)||
               OrderButton(new Rect(x+2*u-button,y,button-gap,h),"+",goal>0&&goal<limit,click,order,goal+1);
    }
    string hostLine,hostLocale;
    int hostCount=-1,hostSize;
    float hostWidth;
    void DrawStation(float s){
        if(!guest&&!networkError){
            int count=Room.StartNoticeFailed?-2:link==null?0:link.Count;
            if(hostCount!=count||hostLocale!=language||hostSize!=caption.fontSize){
                hostCount=count;hostLocale=language;hostSize=caption.fontSize;
                hostLine=count==-2?Ui.T("Steam timeout")+"   /   F9":Local(words[19]+"   /   "+count+"  F9");
                hostWidth=caption.CalcSize(new GUIContent(hostLine)).x;
            }
            float span=Mathf.Min(Screen.width*.88f,hostWidth+36*s);
            var bar=new Rect((Screen.width-span)*.5f,Screen.height-36*s,span,30*s);
            Fill(bar,count==-2?new Color(.46f,.22f,.04f,.96f):PanelColor);
            if(hostWidth<=span)GUI.Label(bar,hostLine,caption);else Fit(bar,hostLine,caption);
            HostLabels(s);return;
        }
        if(guest&&!Connected&&!string.IsNullOrEmpty(Room.Peers)&&Time.realtimeSinceStartup-lastFresh>1.2f){
            var button=Centered(new Vector2(Screen.width*.5f,Screen.height-79*s),182*s,32*s);
            Fill(button,PanelColor);
            if(GUI.Button(button,B(17)+"  >",caption)){Reconnect();return;}
        }
        string status=networkError?words[25]:guest?(!guestReady||!Connected?(remote==null?words[24]:words[22]):
            remote.Selecting?L(23):remote.Paused?words[21]:""):(link==null?0:link.Count).ToString()+"  F9";
        string line=Local((guest?words[20]:words[19])+"   /   "+status);
        bool notice=guest&&status=="";
        if(notice){
            if(awaiting==0&&buffered.Count==0&&Time.realtimeSinceStartup>=feedbackUntil){
                DrawDeck(s);return;
            }
            line=OrderStatus();
        }
        float width=Mathf.Min(Screen.width*.88f,caption.CalcSize(new GUIContent(line)).x+36*s);
        float x=(Screen.width-width)/2;
        if(guest&&Connected){
            width=Mathf.Min(width,Screen.width*.32f);
            x=Screen.width-width-8*s;
        }
        Fill(new Rect(x,Screen.height-36*s,width,30*s),PanelColor);
        if(notice)Fill(new Rect(x,Screen.height-36*s,3*s,30*s),awaiting!=0||buffered.Count>0?Color.white:feedback==0?Mint:feedback==1||feedback==3||feedback==5?Gold:ClosedInk);
        Fit(new Rect(x,Screen.height-35*s,width,28*s),line,caption);
        if(!guest){if(mode=="host")HostLabels(s);return;}
        if(Connected)DrawDeck(s);
    }
    static float ScopeScale {get{return Mathf.Clamp(Mathf.Min(Screen.height/900f,Screen.width/1440f),.87f,4f);}}
    bool RecoveryButton(Vector2 point,string label,float z){
        var r=Centered(point,264*z,39*z);
        bool hover=r.Contains(Event.current.mousePosition);
        if(Event.current.type==EventType.Repaint){
            Fill(r,hover?new Color(.26f,.32f,.37f):new Color(.14f,.16f,.19f));
            Fit(r,label,caption);
        }
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void ExitGuest(){
        Room.CloseRoom();
        level.BackToEditor();
    }
    void OnGUI(){
        if(guest&&failed&&level){
            // The local simulation has ended. A new Steam link alone cannot restart it.
            float size=ScopeScale;
            Fonts(size);
            var middle=new Vector2(Screen.width*.5f,Screen.height*.5f);
            if(Event.current.type==EventType.Repaint){
                Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.1f,.1f,.12f,1));
                Fit(Centered(middle-Vector2.up*63*size,360*size,30*size),Ui.T("Shared radar"),title);
                Fit(Centered(middle-Vector2.up*25*size,Mathf.Min(Screen.width-30,580*size),28*size),Ui.T("Return to a blank editor to rejoin."),caption);
            }
            if(RecoveryButton(middle+Vector2.up*27*size,Ui.T("Leave"),size))ExitGuest();
            return;
        }
        if(guest&&!ScopeReady&&level&&!level.ShowingPauseMenu&&!level.ShowingOptions&&!Room.Visible){
            float z=ScopeScale;
            Fonts(z);
            if(Event.current.type==EventType.Repaint)Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.1f,.1f,.12f,1));
            if(reporting){ReportWindow();return;}
            var center=new Vector2(Screen.width*.5f,Screen.height*.5f);
            GUI.Label(Centered(center-Vector2.up*45*z,360*z,28*z),"KLAX   ·   …   /   F9",title);
            if(RecoveryButton(center,Ui.T("Multiplayer")+"   /   F9",z))Room.Toggle();
            bool retryAvailable=Time.realtimeSinceStartup-lastFresh>1.2f&&!string.IsNullOrEmpty(Room.Peers);
            if(retryAvailable&&RecoveryButton(center+Vector2.up*47*z,B(17)+"  >",z))Reconnect();
            if(RecoveryButton(center+Vector2.up*(retryAvailable?94:47)*z,Ui.T("Leave"),z)){
                ExitGuest();
            }
            return;
        }
        if(failed){DrawFinal();return;}
        if(!level||!cam||(UpgradeManager.Instance&&UpgradeManager.Instance.HasShowingUpgradePanel)||level.ShowingPauseMenu||level.ShowingOptions||(!guest && clock==null))return;
        if(!guest&&!panel&&!reporting&&Event.current.type!=EventType.Repaint)return;
        float s=ScopeScale;
        var prev=GUI.color;
        try{
            Fonts(s);
            if(guest||mode=="host"||PairSelection)ClearMargins();
            if(reporting){ReportWindow();return;}
            if(Room.Visible){dragId=0;return;}
            if(!PairSelection&&DrawPanel(s))return;
            if(guest&&Connected&&Event.current.type==EventType.Repaint)ShowWeather();
            deckStops=0;
            if(guest||mode=="host"||networkError)DrawStation(s);
            if(Event.current.type!=EventType.Repaint)return;
            if(PairSelection){PairLabels(s);return;}
            if(!guest)HostPairs(s);
            DrawSix(s);
            if(guest&&!Connected)return;
            var n=guest?remote.Alert:LocalNotice();
            DrawEight(s,n);DrawSeven(s,n);SharedHud(s,n);DrawExit(s,n);
            if(n.Points>0){
                var score=new Rect(8*s,Screen.height-40*s,82*s,26*s);
                Fill(score,PanelColor);Fit(score,"KLAX +"+n.Points,caption);
            }
            if(n.Kind==-2||guest&&n.Kind<0)return;
            Banner(s,n);
            if((n.Kind==2||n.Kind==18) && n.Stage>0)DrawFormation(s);
            if(n.Kind>=6)DrawSpecial(s,n);
            if(n.Kind==3 && radius>0){
                DrawZone(zone,FireRadius(),hazardWarning?new Color(1,.32f,.18f):new Color(1,.63f,.11f));
                var p=ScreenPoint(zone);
                GUI.Label(new Rect(p.x-70*s,p.y-12*s,140*s,24*s),Local(words[9]),caption);
            }
        }finally{GUI.color=prev;}
    }
 }
}
