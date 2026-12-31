using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace KLAX {
 public sealed partial class Sector {
    // Realistic mode accepts outbound handoffs at Normal or High. Never
    // alter flight levels, hand off manually or override a traffic advisory.
    string lowExit;
    float nextExitCheck;
    bool altitudeChecked;
    Type altitudeType;
    System.Reflection.FieldInfo altitude,goalAltitude,altitudeDisabled;
    void CheckExitAltitude(float dt){
        if(!exitAlerts || (nextExitCheck-=dt)>0)return;
        nextExitCheck=.45f;
        lowExit=null;
        try{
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
                    break;
                }
            }
            if(altitudeType==null||!WaypointManager.Instance)return;
            float nearest=4.5f;
            foreach(var plane in AircraftManager.GetAircraft()){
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
        if(guest||string.IsNullOrEmpty(lowExit)||!Running)return;
        string text=lowExit+"   /   "+Local(Words.ExitHint(language));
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
        var locale=LocalizationSettings.SelectedLocale;
        string code=locale==null?"en":locale.Identifier.Code;
        if(title==null || lastCode!=code){
            lastCode=code;language=Words.Locale(code);words=Words.Rows[language];
            if(!uiFont){
                string family=language=="zh-Hans"?"Microsoft YaHei":language=="zh-Hant"?"Microsoft JhengHei":
                language=="ko"?"Malgun Gothic":language=="ja"?"Yu Gothic":language=="ar"?"Arial":"Segoe UI";
                uiFont=Font.CreateDynamicFontFromOSFont(new[]{family,"Segoe UI","Arial","Noto Sans","Liberation Sans","DejaVu Sans","Noto Sans CJK SC","Noto Sans CJK TC","Noto Sans CJK JP","Noto Sans CJK KR","Noto Sans Arabic","Microsoft YaHei","Microsoft JhengHei","Yu Gothic","Meiryo","Malgun Gothic"},24);
            }
            title=new GUIStyle(GUI.skin.label);caption=new GUIStyle(GUI.skin.label);
            title.alignment=caption.alignment=TextAnchor.MiddleCenter;
            title.richText=caption.richText=false;
            title.normal.textColor=caption.normal.textColor=Color.white;
            title.padding=caption.padding=new RectOffset(0,0,0,0);
            if(uiFont)title.font=caption.font=uiFont;
            title.fontStyle=FontStyle.Bold;
            Logger.LogInfo("Radar locale "+code+" -> "+language);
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
    void DrawBanner(float s,Notice n){
        string name=Local(Words.Heading(words,n)),hint=Local(Words.Hint(words,n,guest));
        float width=Mathf.Min(Screen.width*.88f,Mathf.Max(436*s,Mathf.Max(title.CalcSize(new GUIContent(name)).x,
            caption.CalcSize(new GUIContent(hint)).x)+32*s));
        float x=(Screen.width-width)*.5f;
        Fill(new Rect(x,12*s,width,59*s),PanelColor);
        Fill(new Rect(x,12*s,3*s,59*s),n.Warn?new Color(1,.32f,.18f):Cyan);
        Fit(new Rect(x+6*s,15*s,width-12*s,25*s),name,title);
        Fit(new Rect(x+6*s,40*s,width-12*s,25*s),hint,caption);
    }
    void DrawStation(float s){
        string status=networkError?words[25]:guest?(!guestReady||!Connected?(remote==null?words[24]:words[22]):
            remote.Paused?words[21]:words[23]):(link==null?0:link.Count).ToString()+"  F9";
        string line=Local((guest?words[20]:words[19])+"   /   "+status);
        float width=Mathf.Min(Screen.width*.88f,caption.CalcSize(new GUIContent(line)).x+36*s);
        float x=(Screen.width-width)/2;
        Fill(new Rect(x,Screen.height-36*s,width,30*s),PanelColor);
        Fit(new Rect(x,Screen.height-35*s,width,28*s),line,caption);
        if(!guest||!Connected)return;
        var e=Event.current;
        bool click=e.type==EventType.MouseDown && e.button==0 && !remote.Paused && !(controls && controls.Contains(e.mousePosition));
        if(e.type==EventType.MouseDown && e.button==1)selectedPlane=0;
        float nearest=19*s;
        int pick=0;
        Vector2 from=Vector2.zero;
        if(!falcon)falcon=Mark(1);
        foreach(var t in remote.Planes){
            var p=ScreenPoint(new Vector2(t.X,t.Y));
            var color=t.Id==selectedPlane?Color.yellow:t.State==1?Cyan:t.State==2?new Color(.6f,1,.55f):Color.white;
            float d=Vector2.Distance(e.mousePosition,p);
            if(t.Id==selectedPlane)from=p;
            if(t.State==1 && d<nearest){nearest=d;pick=t.Id;}
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(t.Angle,p);
            GUI.color=color;
            GUI.DrawTexture(new Rect(p.x-11*s,p.y-11*s,22*s,22*s),falcon);GUI.matrix=old;
            Fit(new Rect(p.x-45*s,p.y+10*s,90*s,20*s),t.Call,caption);GUI.color=Color.white;
        }
        float unit=Mathf.Min(138*s,Screen.width*.22f);
        for(int i=0;i<4;i++){
            var rect=new Rect(Screen.width*.5f+(i-2)*unit+2*s,Screen.height-74*s,unit-4*s,30*s);
            int mask=(remote.Closed>>(2*i))&3;
            string[] ends=StripNames[i].Split('/');
            Fill(rect,mask==3?new Color(.48f,.17f,.13f):PanelColor);
            GUI.color=selectedPlane==0?Color.white:Cyan;
            Fit(rect,((mask&1)!=0?"×":"")+ends[0].Trim()+" / "+((mask&2)!=0?"×":"")+ends[1].Trim(),caption);
            GUI.color=Color.white;
            if(click && rect.Contains(e.mousePosition)){
                if(mask!=3)Issue(1,i);
                e.Use();return;
            }
        }
        Vector2 diff=e.mousePosition-from;
        int hdg=(Mathf.RoundToInt(Mathf.Atan2(diff.x,-diff.y)*Mathf.Rad2Deg/5)*5+360)%360;
        if(selectedPlane!=0 && diff.magnitude>12*s && !remote.Paused){
            var old=GUI.matrix;GUIUtility.RotateAroundPivot(hdg,from);
            Fill(new Rect(from.x-s,from.y-diff.magnitude,2*s,diff.magnitude),new Color(1,.89f,.4f,.55f));GUI.matrix=old;
            GUI.color=Color.yellow;GUI.Label(new Rect(e.mousePosition.x+8*s,e.mousePosition.y,54*s,24*s),hdg.ToString("000")+"°",caption);GUI.color=Color.white;
        }
        if(click){
            if(pick!=0)selectedPlane=pick;
            else if(diff.magnitude>12*s && e.mousePosition.y<Screen.height-76*s)Issue(0,hdg);
            e.Use();
        }
    }
    void OnGUI(){
        if(!level||failed||!cam||level.ShowingPauseMenu||level.ShowingOptions||(!guest && clock==null))return;
        float s=Mathf.Clamp(Screen.height/900f,.8f,2);
        var prev=GUI.color;
        try{
            Fonts(s);
            if(Room.Visible)return;
            if(guest||mode=="host"||networkError)DrawStation(s);
            if(guest&&!Connected)return;
            var n=guest?remote.Alert:LocalNotice();
            DrawExit(s,n);
            if(n.Points>0){
                var score=new Rect(8*s,Screen.height-40*s,82*s,26*s);
                Fill(score,PanelColor);Fit(score,"KLAX +"+n.Points,caption);
            }
            if(n.Kind==-2)return;
            DrawBanner(s,n);
            if(n.Kind==2 && n.Stage>0)DrawFormation(s);
            if(n.Kind>=6)DrawSpecial(s,n);
            if(n.Kind==3 && radius>0){
                DrawZone(zone,radius,hazardWarning?new Color(1,.32f,.18f):new Color(1,.63f,.11f));
                var p=ScreenPoint(zone);
                GUI.Label(new Rect(p.x-70*s,p.y-12*s,140*s,24*s),Local(words[9]),caption);
            }
        }finally{GUI.color=prev;}
    }
 }
}
