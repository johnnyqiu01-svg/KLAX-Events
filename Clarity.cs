using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    static readonly Dictionary<string,string[]> eightWords=new Dictionary<string,string[]>{
        {"en","Difficulty|Next shift|Relaxed|Standard|Busy|Challenge|Event sounds|Weather forming|All colors count|Clearing|Return to LAX|Bonus|Manual|Advisory only|Radio restored|Resequence|Crossing alerts|Traffic".Split('|')},
        {"zh-Hans","难度|下一局|轻松|标准|繁忙|挑战|事件音效|雷雨形成中|所有颜色均有风险|消散中|返航洛杉矶|奖励|手动|仅提示|通信恢复|重新排序|交叉航迹提示|冲突".Split('|')},
        {"zh-Hant","難度|下一局|輕鬆|標準|繁忙|挑戰|事件音效|雷雨形成中|所有顏色都有風險|消散中|返回洛杉磯|獎勵|手動|僅提示|通訊恢復|重新排序|交叉航跡提示|衝突".Split('|')},
        {"ja","難易度|次のシフト|ゆったり|標準|混雑|挑戦|イベント音|雷雲発達中|全色に注意|消散中|LAXに引き返す|ボーナス|手動|情報のみ|無線復旧|再誘導|交差警告|接近".Split('|')},
        {"ko","난이도|다음 근무|여유|표준|혼잡|도전|이벤트 소리|뇌우 형성 중|모든 색상 위험|소멸 중|LAX로 복귀|보너스|수동|참고용|무전 복구|재배치|교차 경고|접근".Split('|')},
        {"de","Schwierigkeit|Nächste Schicht|Ruhig|Standard|Betrieb|Schwer|Ereignistöne|Gewitter entsteht|Alle Farben beachten|Löst sich auf|Zurück nach LAX|Bonus|Manuell|Nur Hinweis|Funk wieder da|Neu einordnen|Kreuzungswarnung|Verkehr".Split('|')},
        {"fr","Difficulté|Prochain service|Calme|Standard|Chargé|Défi|Sons des événements|Orage en formation|Toutes les couleurs comptent|Dissipation|Retour à LAX|Bonus|Manuel|Information|Radio rétablie|Réinsérer|Alertes de croisement|Trafic".Split('|')},
        {"es","Dificultad|Próximo turno|Tranquilo|Normal|Intenso|Reto|Sonidos de eventos|Tormenta en formación|Todos los colores cuentan|Disipándose|Regreso a LAX|Bonificación|Manual|Solo aviso|Radio restablecida|Reordenar|Avisos de cruce|Tráfico".Split('|')},
        {"pt","Dificuldade|Próximo turno|Calmo|Normal|Intenso|Desafio|Sons de eventos|Tempestade se formando|Todas as cores contam|Dissipando|Retorno a LAX|Bônus|Manual|Só aviso|Rádio restaurado|Reordenar|Alertas de cruzamento|Tráfego".Split('|')},
        {"nl","Moeilijkheid|Volgende dienst|Rustig|Standaard|Druk|Uitdaging|Meldingsgeluiden|Onweer op komst|Alle kleuren tellen|Trekt weg|Terug naar LAX|Bonus|Handmatig|Alleen advies|Radio hersteld|Opnieuw indelen|Kruisend verkeer|Verkeer".Split('|')},
        {"pl","Trudność|Następna zmiana|Spokojnie|Normalnie|Tłok|Wyzwanie|Dźwięki zdarzeń|Tworzy się burza|Każdy kolor jest groźny|Zanika|Powrót do LAX|Premia|Ręcznie|Tylko informacja|Łączność wróciła|Ustaw ponownie|Ostrzeżenia o zbliżeniu|Ruch".Split('|')},
        {"ru","Сложность|Следующая смена|Спокойно|Обычно|Плотно|Вызов|Звуки событий|Формируется гроза|Опасны все цвета|Рассеивается|Возврат в LAX|Бонус|Вручную|К сведению|Связь восстановлена|Вернуть в очередь|Опасное сближение|Трафик".Split('|')},
        {"uk","Складність|Наступна зміна|Спокійно|Звичайно|Щільно|Виклик|Звуки подій|Формується гроза|Усі кольори небезпечні|Розсіюється|Повернення в LAX|Бонус|Вручну|До відома|Зв’язок відновлено|Повернути в чергу|Попередження про зближення|Рух".Split('|')},
        {"tr","Zorluk|Sonraki vardiya|Rahat|Normal|Yoğun|Zorlu|Olay sesleri|Fırtına oluşuyor|Her renk tehlikeli|Dağılıyor|LAX’e dön|Bonus|Elle|Sadece bilgi|Telsiz düzeldi|Yeniden sırala|Kesişme uyarısı|Trafik".Split('|')},
        {"ar","الصعوبة|الوردية التالية|هادئ|عادي|مزدحم|تحدي|أصوات الأحداث|عاصفة تتشكل|كل الألوان خطرة|تتلاشى|العودة إلى لوس أنجلوس|مكافأة|يدوي|تنبيه فقط|عاد الاتصال|إعادة الترتيب|تنبيه التقاطع|تقارب".Split('|')},
    };
    string E(int key){string[] row;return Local((eightWords.TryGetValue(Ui.Language,out row)?row:eightWords["en"])[key]);}
    Aircraft returnFlight;
    int returnId,weatherPhase,priorWX,lastRestrictions,priorTarget,priorKind,priorPhase;
    float formationTime,fireDisplay,lastTone,assignedTime,restoredUntil;
    object weatherObject;
    static readonly FieldInfo weatherLive=Optional("Weather","enabled_"),weatherEnding=Optional("Weather","destroying_");
    void WeatherState(object value){
        if(!ReferenceEquals(value,weatherObject)){weatherObject=value;formationTime=Time.time;}
        if(value==null){weatherPhase=0;return;}
        weatherPhase=weatherEnding!=null&&(bool)weatherEnding.GetValue(value)?-2:
            weatherLive==null||(bool)weatherLive.GetValue(value)?-1:Mathf.Clamp(Mathf.CeilToInt(20-Time.time+formationTime),1,20);
    }
    void ResetEight(){
        weatherObject=null;returnFlight=null;returnId=weatherPhase=lastRestrictions=priorTarget=priorWX=0;
        lastFrameCue=-1;priorKind=-10;priorPhase=0;fireDisplay=restoredUntil=0;lastTone=-10;difficultyPage=hasDetails=false;
    }
    static AudioClip chime;
    void NotifyEvent(bool soft){
        if(!eventTones.Value||Time.unscaledTime-lastTone<1||Time.unscaledTime<alertCrowdedUntil||hazardWarning)return;
        try{
            float volume;
            if(FMODUnity.RuntimeManager.GetBus("bus:/").getVolume(out volume)!=FMOD.RESULT.OK||volume<=0)return;
            if(!chime){
                var data=new float[4096];
                for(int i=0;i<data.Length;i++){
                    float t=i/22050f;
                    data[i]=Mathf.Sin(4200*t)*Mathf.Min(1,t*180)*Mathf.Exp(-25*t);
                }
                chime=AudioClip.Create("KLAX notice",data.Length,1,22050,false);chime.SetData(data,0);
            }
            var source=GetComponent<AudioSource>();
            if(!source)source=gameObject.AddComponent<AudioSource>();
            source.PlayOneShot(chime,Mathf.Clamp01(volume)*(soft?.08f:.16f));lastTone=Time.unscaledTime;
        }catch(Exception){lastTone=float.MaxValue;}
    }
    int lastFrameCue=-1;
    void TickEight(){
        if(guest){
            if(!ScopeReady||!FreshRadar){priorKind=-10;return;}
            if(!remote.Paused)orbitSeconds+=Time.unscaledDeltaTime;
            if(lastFrameCue==remote.Seq)return;
            lastFrameCue=remote.Seq;weatherPhase=remote.WX;returnId=remote.Engine;
            if(previousFrame==null)priorKind=-10;
        }else{
            if(clock==null||!AircraftManager.Instance)return;
            if(!returnFlight||returnFlight.state==Aircraft.State.TouchedDown||returnFlight.state==Aircraft.State.Crashed)returnId=0;
        }
        Notice n=guest?remote.Alert:LocalNotice();
        var k=(Incident)n.Kind;
        int blocked=(guest?remote.Closed:Closed())|(n.Departures<<8);
        bool contact=priorKind==(int)Incident.Radio&&priorTarget!=0&&n.Kind!=priorKind;
        bool assigned=n.Target!=0&&priorTarget!=n.Target;
        if(assigned)assignedTime=Time.unscaledTime;
        if(contact)restoredUntil=Time.unscaledTime+2;
        if(priorKind!=-10&&!(guest?remote.Paused:!Running)){
            bool urgent=assigned&&(k==Incident.Engine||k==Incident.Fuel||k==Incident.Medical||k==Incident.Radio);
            if(weatherPhase>0&&priorWX<=0||urgent||(blocked&~lastRestrictions)!=0||
              (k==Incident.Presidential||k==Incident.PresidentialOut)&&n.Kind!=priorKind||
              k==Incident.Missed&&n.Stage==2&&priorPhase!=2)NotifyEvent(false);
            else if(contact||blocked!=lastRestrictions)NotifyEvent(true);
        }
        priorTarget=n.Target;priorKind=n.Kind;priorPhase=n.Stage;priorWX=weatherPhase;lastRestrictions=blocked;
        if(k!=Incident.Wildfire)fireDisplay=0;
    }
    float FireRadius(){
        if(!guest||remote.Paused||hazardWarning||fireDisplay<=0)return fireDisplay=radius;
        float tolerance=1.5f/Mathf.Max(PixelsPerUnit,1);
        return fireDisplay=Mathf.Clamp(Mathf.Lerp(fireDisplay,radius,1-Mathf.Exp(-22*Time.unscaledDeltaTime)),radius-tolerance,radius+tolerance);
    }
    void FlowHint(Vector2 p,Vector2 d,bool dep,bool ocean,float s){
        var mark=p-d*24*s;
        if(ocean)Icon(p,10*s,5,Mint,Bearing(d));
        var box=Centered(mark,44*s,15*s);Fill(box,PanelColor);
        GUI.color=ocean?Mint:Gold;Fit(box,ocean?dep?"DEP":"ARR":dep?"ARR ×":"DEP ×",caption);GUI.color=Color.white;
    }
    bool InWeather(Vector2 a){
        if(weatherPhase<=0)return false;
        var grid=guest?remote.Weather:storm;
        for(int j=0;j+4<grid.Length;j+=5){
            float x=a.x-BitConverter.ToInt16(grid,j)/256f,y=a.y-BitConverter.ToInt16(grid,j+2)/256f;
            if(x>=0&&y>=0&&x<.5f&&y<.5f)return true;
        }
        return false;
    }
    void MarkFlight(int id,Vector2 pos,string call,int action,float s,Notice n,bool traffic){
        bool tanker=n.Kind==(int)Incident.Wildfire&&(call=="FIR101"||call=="FIR102");
        bool priorityFlight=id==n.Target||id==returnId||tanker;
        bool weather=InWeather(pos);
        if(!priorityFlight&&!weather&&action==0&&!traffic)return;
        var at=ScreenPoint(pos);
        if(guest){Vector2 screen;bool queued;if(Locate(id,s,out screen,out queued))at=screen;}
        if(traffic)Advice(at,s);
        if(priorityFlight){
            if(id==returnId){
                float flash=id==n.Target&&Time.unscaledTime-assignedTime<3?2*Mathf.Sin(Time.unscaledTime*9):0;
                var p=at+new Vector2(-23,-20)*s;
                Icon(p,(15+flash)*s,2,Gold);Stroke(p-Vector2.up*2*s,p+Vector2.up*2*s,1.5f*s,Color.black);
            }
            if(!showCalls||mode!="host"&&!guest||id==returnId&&id!=n.Target){
                var box=Centered(at-Vector2.up*38*s,115*s,17*s);
                Fill(box,PanelColor);GUI.color=Gold;Fit(box,(id==returnId&&id!=n.Target?"ENG  ":"")+call,caption);GUI.color=Color.white;
            }
        }
        if(weather||action!=0){
            var rect=Centered(at+Vector2.right*60*s,75*s,17*s);
            Fill(rect,PanelColor);GUI.color=action==3?Cyan:Gold;
            Fit(rect,(weather?"WX ":"")+(action==3?E(12):action==1?"TCAS ↑":action==2?"TCAS ↓":""),caption);
            GUI.color=Color.white;
        }
    }
    void MissionIcon(Incident k,Vector2 p,float s,int stage){
        var x=Vector2.right*s;var y=Vector2.up*s;
        if(k==Incident.Medical)Icon(p,12*s,3,Mint);
        if(k==Incident.Fuel){
            Fill(Centered(p,9*s,12*s),Gold);
            Fill(Centered(p-2*y,5*s,4*s),PanelColor);
            Stroke(p+4*x,p+7*x+3*y,1.8f*s,Gold);
        }
        if(k==Incident.Radio){
            for(int i=-1;i<=1;i++)Stroke(p+4*i*x-4*y,p+4*i*x+4*y,2*s,i==0?Color.white:Gold);
            Stroke(p-6*x+6*y,p+6*x-6*y,2*s,Gold);
        }
        if(k==Incident.Missed){
            var ink=stage==2?Gold:Cyan;
            Stroke(p-5*x+5*y,p-5*x-4*y,2*s,ink);
            Stroke(p-5*x-4*y,p+4*x-4*y,2*s,ink);
            Stroke(p+4*x-4*y,p+4*x+3*y,2*s,ink);
            Icon(p+4*x+3*y,9*s,5,ink,180);
        }
    }
    string FlightHint(Notice n,string text){
        if(n.Target==0)return text;
        var k=(Incident)n.Kind;string call="";
        if(!guest&&priority)call=priority.callsign;
        else if(guest)foreach(var plane in remote.Planes)if(plane.Id==n.Target){call=plane.Call;break;}
        if(k==Incident.Engine||k==Incident.Fuel||k==Incident.Medical)
            return call+"   /   "+(k==Incident.Engine?E(10):Ui.T("Landing"))+"   ·   "+E(11);
        if(k==Incident.Missed&&n.Stage==2)return call+"   /   "+E(15);
        return call+"   /   "+text;
    }
    void DrawEight(float s,Notice n){
        string reason="";
        if(guest){
            foreach(var t in remote.Planes)if(t.State!=4&&t.State!=7&&t.State!=6)
                MarkFlight(t.Id,new Vector2(t.X,t.Y),t.Call,t.Tcas,s,n,t.Crossing);
        }else if(picture!=null){
            foreach(var a in picture)if(a){
                var alt=actionField!=null?a.GetComponent(actionField.DeclaringType):null;
                MarkFlight(a.GetInstanceID(),a.transform.position,a.callsign,alt?AdvisoryCode(a,Convert.ToInt32(actionField.GetValue(alt))):0,s,n,converging.Contains(a.GetInstanceID()));
            }
        }
        if(weatherPhase!=0){
            reason=(weatherPhase>0?E(7)+"  ~"+Mathf.CeilToInt(weatherPhase/Mathf.Max(1,Constants.NormalSpeedTimeScale))+" s":weatherPhase==-2?E(9):V(13))+"  ·  "+E(8);
            var box=Centered(new Vector2(Screen.width*.5f,105*s),342*s,20*s);
            Fill(box,PanelColor);GUI.color=weatherPhase>0?Gold:Cyan;Fit(box,reason,caption);GUI.color=Color.white;
        }
        var k=(Incident)n.Kind;reason="";
        if(Time.unscaledTime<restoredUntil)reason=E(14);
        else if(k==Incident.Crossing)reason=E(13);
        else if(k==Incident.Shore&&strips!=null&&strips.Length>0&&strips[0]){
            float hdg=Mathf.Repeat(strips[0].heading,180)+180;
            reason=E(11)+"   "+Mathf.RoundToInt(hdg)+"° ±18°";
        }else if(k==Incident.Preference)reason=E(11)+"   +1    ARR 24R/06L · 25L/07R    DEP 24L/06R · 25R/07L";
        else if(k==Incident.PresidentialOut&&n.Stage!=0&&n.Departures==0)reason="24R / 06L   ✓";
        
        if(reason!=""){
            var box=Centered(new Vector2(Screen.width*.5f,83*s),326*s,18*s);Fill(box,PanelColor);Fit(box,reason,caption);
        }
    }
 }
}
