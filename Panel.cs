using System;
using System.Linq;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    bool panel;
    int page;
    void DrawFinal(){
        if(!finalShown||!cam)return;
        float s=ScopeScale;Fonts(s);
        var box=Centered(new Vector2(Screen.width/2,36*s),Mathf.Min(560*s,Screen.width-24),34*s);
        Fill(box,PanelColor);Fit(box,Stats(),title);
        var f=guest?remote:null;
        box.y+=box.height;
        Fill(box,PanelColor);Fit(box,V(12)+"   /   "+Ui.T("Landing")+"  "+(f!=null?f.Refusals:briefMiss)+"      "+V(8)+"  "+(f!=null?f.Rejections:rejections),caption);
    }
    string Stats(){
        var f=guest?remote:null;
        return "✓ "+(f!=null?f.Delivered:GameDataWhiteBoard.GetAircraftNumber())+"    "+Ui.T("Landing")+"  "+(f!=null?f.Landings:arrivals)+"     "+Ui.T("Takeoff")+"  "+(f!=null?f.Departures:releases)+
            "     GA  "+(f!=null?f.Misses:misses)+"     "+L(8)+"  "+(f!=null?f.Events:totalEvents)+"     +"+(f!=null?f.Alert.Points:points);
    }
    string L(int key){return Local(Locale5.Raw(key));}
    bool Tile(float x,float y,float w,string msg,bool on=false){
        var r=new Rect(x,y,w,31);bool over=r.Contains(Event.current.mousePosition);
        Fill(r,over?new Color(.26f,.32f,.37f):new Color(.14f,.16f,.19f));
        if(on)Fill(new Rect(x,y,w,2),Mint);
        Fit(new Rect(x+4,y+2,w-8,28),msg,caption);
        if(over&&Event.current.type==EventType.MouseDown&&Event.current.button==0){Event.current.Use();return true;}
        return false;
    }
    bool DrawPanel(float s){
        if(guest&&editUntil>Time.unscaledTime)
            Fit(Centered(new Vector2(Screen.width*.5f,114*s),240*s,24*s),Ui.T(editResult==1?"Accepted":editResult<0?"Declined":"Waiting"),title);
        if(placing&&guest){
            var ev=Event.current;
            Fit(Centered(new Vector2(Screen.width*.5f,86*s),290*s,22*s),Ui.T("Waypoint")+"   /   "+(editMode==6?L(20):L(18)),title);
            if(!FreshRadar||remote.Paused||Input.GetKeyDown(KeyCode.Escape)){placing=false;CancelHold();return false;}
            if(editMode==1&&ev.type==EventType.Repaint){
                FixInfo fix;if(details.TryGetValue(editId,out fix)){
                    Stroke(ScreenPoint(fix.Pos),ev.mousePosition,1.1f*s,new Color(1,1,1,.5f));
                    if(fix.Kind==2)DrawOrbit(fix,ev.mousePosition,s);
                    Icon(ev.mousePosition,15*s,fix.Kind==2?0:1,Mint,fix.Kind==2?0:45);
                }
            }
            if(ev.type==EventType.MouseDown){
                var mouse=ev.mousePosition;
                var pos=(Vector2)cam.ScreenToWorldPoint(new Vector3(mouse.x,Screen.height-mouse.y,0));
                if(ev.button==0&&FreshRadar){
                    if(editMode==6){
                        var to=details.Values.Where(q=>q.Id!=editId&&q.Kind==1&&Vector2.Distance(ScreenPoint(q.Pos),mouse)<24*s).FirstOrDefault();
                        if(to!=null)SendEdit(6,to.Id,pos);
                    }else SendEdit(1,0,pos);
                }
                placing=false;ev.Use();
            }
            return false;
        }
        if(!panel)return false;
        float sc=Mathf.Min(Screen.width/710f,Screen.height/480f);
        var mat=GUI.matrix;int old=caption.fontSize,oldTitle=title.fontSize;
        try{
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-666*sc)*.5f,(Screen.height-422*sc)*.5f,0),Quaternion.identity,new Vector3(sc,sc,1));
            caption.fontSize=14;title.fontSize=18;
            Fill(new Rect(0,0,666,422),new Color(.055f,.067f,.08f,.99f));
            Fill(new Rect(0,0,4,422),Cyan);
            Fit(new Rect(18,13,194,29),"KLAX   /   "+(guest?Ui.T("Waypoint"):L(8))+"     "+(practice?L(9):"F6"),title);
            if(Tile(216,11,156,E(0),difficultyPage)){difficultyPage=!difficultyPage;toolsPage=false;}
            if(Tile(378,11,121,B(0)))OpenReport();
            if(Tile(505,11,86,LogWords.Text(0),toolsPage)){difficultyPage=false;toolsPage=!toolsPage;logQuestion=0;}
            if(Tile(597,11,50,"×")){panel=false;editId=0;logQuestion=0;toolsPage=false;}
            Fit(new Rect(12,47,640,24),Stats(),caption);
            if(toolsPage)ToolsPanel();
            else if(difficultyPage)Difficulty();
            else if(guest)GuestPanel();
            else{
                int wm=Mathf.Clamp(windMode.Value,0,2);
                if(Tile(18,82,207,L(10)+"   "+L(11+wm),wm!=0)){
                    windMode.Value=(wm+1)%3;
                    if(wm==0&&clock.Active&&changed&&(clock.Current==Incident.Winds||clock.Current==Incident.Ocean)&&windSock==null)BeginWind();
                }
                if(Tile(230,82,207,Profile()))difficultyPage=true;
                if(Tile(442,82,205,L(15)+"   "+L(adaptive.Value?13:11),adaptive.Value))adaptive.Value=!adaptive.Value;
                for(int j=0;j<10;j++){
                    int id=page*10+j;if(id>=Dispatch.Names.Length)break;float x=18+(j%2)*316,y=131+(j/2)*43;int mask=1<<id;
                    string name=Local(Words.Heading(words,new Notice{Kind=id,Seconds=0})).Replace("00:00","").Trim();
                    bool on=(enabledEvents.Value&mask)!=0;
                    if(Tile(x,y,211,(on?"•  ":"–  ")+name,on))enabledEvents.Value^=mask;
                    if(Tile(x+215,y,94,L(9))&&Running)Practice(id);
                }
                if(Tile(18,365,192,"<   "+(page+1)+" / 3   >"))page=(page+1)%3;
                if(Tile(217,365,205,L(16),pointers.Value))pointers.Value=!pointers.Value;
                if(clock.Active){if(Tile(430,365,217,L(22))){manualEnd=true;Finish();}}else Fit(new Rect(430,365,217,31),Words.Timer(Mathf.Max(0,Mathf.CeilToInt(clock.Remaining))),caption);
            }
        }finally{GUI.matrix=mat;caption.fontSize=old;title.fontSize=oldTitle;}
        return true;
    }
    int fixPage;
    void GuestPanel(){
        if(!FreshRadar){Fit(new Rect(20,180,620,40),Ui.T("Waiting"),title);return;}
        if(Tile(18,82,186,L(16),pointers.Value))pointers.Value=!pointers.Value;
        Fit(new Rect(212,82,435,31),L(10)+"   "+L(11+remote.WindMode)+"     "+Ui.T("Waypoint"),caption);
        var list=details.Values.Where(f=>f.Kind!=0).OrderByDescending(f=>f.Pending).ThenBy(f=>f.Id).ToArray();
        var pages=Math.Max(1,(list.Length+5)/6);fixPage%=pages;
        if(list.Length>0&&(editId==0||!details.ContainsKey(editId))){
            var current=list[fixPage*6];editId=current.Id;draft=current.Name;
        }
        for(int i=0;i<6&&fixPage*6+i<list.Length;i++){
            var f=list[fixPage*6+i];string info=(f.Pending?"+ ":f.Kind==2?"H ":"WP ")+(f.Name==""?(fixPage*6+i+1).ToString():f.Name);
            if(Tile(18,124+i*36,204,info+"   "+f.Pos.x.ToString("0.0")+" / "+f.Pos.y.ToString("0.0"),editId==f.Id)){
                editId=f.Id;draft=f.Name;
            }
        }
        if(Tile(18,354,204,"<  "+(fixPage+1)+" / "+pages+"  >")){fixPage=(fixPage+1)%pages;editId=0;}
        FixInfo cur;
        if(!details.TryGetValue(editId,out cur)){
            Fit(new Rect(242,165,380,50),Ui.T("Waypoint")+"   /   "+L(23),caption);return;
        }
        if(!cur.Pending){
            Handheld.Field(new Rect(246,124,180,31),"klax-point",false);
            GUI.SetNextControlName("klax-point");
            draft=GUI.TextField(new Rect(246,124,180,31),draft,5);
            if(Tile(432,124,198,L(17)))SendEdit(4,0,Vector2.zero);
            if(cur.Kind!=4)for(int j=0;j<2;j++){
                int n=j==0?cur.Alt:cur.Speed;
                Fit(new Rect(246,166+39*j,70,31),j==0?"ALT":"SPD",caption);
                for(int i=0;i<=3;i++)if(Tile(320+78*i,166+j*39,73,i==0?"–":i.ToString(),n==i))SendEdit(2+j,i,Vector2.zero);
            }
            if(cur.Kind==1){
                if(Tile(246,250,94,"– 15°"))SendEdit(5,(cur.Heading+345)%360,Vector2.zero);
                Fit(new Rect(341,250,80,31),cur.Heading+"°",caption);
                if(Tile(423,250,94,"+ 15°"))SendEdit(5,(cur.Heading+15)%360,Vector2.zero);
                if(Tile(523,250,107,L(20))){placing=true;editMode=6;panel=false;}
            }else if(cur.Kind==2&&Tile(246,250,384,cur.Heading!=0?"CW > CCW":"CCW > CW"))SendEdit(5,0,Vector2.zero);
        }
        if(cur.Kind==1||cur.Kind==2){
            if(Tile(246,307,185,cur.Pending?L(19):L(18))){placing=true;editMode=1;panel=false;}
            if(!cur.Pending&&Tile(438,307,192,L(21)))SendEdit(7,0,Vector2.zero);
        }
        Fit(new Rect(240,360,397,30),"P   /   "+L(24)+"        H   /   "+L(25),caption);
    }
 }
}
