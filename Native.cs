using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace KLAX {
 public sealed partial class Sector {
    static FieldInfo Optional(string type,string name){
        var t=Real(type);return t==null?null:t.GetField(name,Any);
    }
    static readonly FieldInfo stormField=Optional("EventManager","weather_"), cellsField=Optional("Weather","cells_"),
        cellSprite=Optional("Cell","spriteRenderer_"), closureField=Optional("EventManager","closedRunway_"),
        statusField=Optional("AircraftState","states_"), incidentField=Optional("AircraftState","incident");
    // Match the live weather renderer. Store cell corners in 1/256 world units.
    // No textures, objects or translated text cross the link.
    readonly Dictionary<int,byte> shades=new Dictionary<int,byte>();
    readonly List<byte> rain=new List<byte>(400);
    byte[] storm=new byte[0];
    float nextStorm;
    bool bridgeFailed;
    byte Shade(Sprite sprite){
        int id=sprite.GetInstanceID();byte result;
        if(shades.TryGetValue(id,out result))return result;
        string name=sprite.name;
        int cut=name.LastIndexOf('-'),space=name.LastIndexOf(' '),a,b;
        if(cut>space&&space>=0&&int.TryParse(name.Substring(space+1,cut-space-1),out a)&&
            int.TryParse(name.Substring(cut+1),out b)&&a>=0&&a<10&&b>=0&&b<3)result=(byte)(a*3+b);
        else result=17;
        if(shades.Count>128)shades.Clear();
        shades[id]=result;return result;
    }
    void CellCoord(float v){
        int i=Mathf.Clamp(Mathf.RoundToInt(v*256),-32767,32767);
        rain.Add((byte)i);rain.Add((byte)(i>>8));
    }
    void ReadWeather(){
        if(bridgeFailed||stormField==null||cellsField==null||cellSprite==null||Time.unscaledTime<nextStorm)return;
        nextStorm=Time.unscaledTime+.18f;
        try{
            var weather=stormField.GetValue(null);
            if(!guest)WeatherState(weather);
            var cells=weather==null?null:cellsField.GetValue(weather) as IList;
            rain.Clear();
            if(cells!=null)foreach(object cell in cells){
                if(cell==null)continue;
                var r=cellSprite.GetValue(cell) as SpriteRenderer;
                if(!r||!r.sprite||!r.enabled||!r.gameObject.activeInHierarchy)continue;
                if(guest){r.enabled=false;continue;}
                var corner=r.bounds.min;
                CellCoord(corner.x);CellCoord(corner.y);rain.Add(Shade(r.sprite));
                if(rain.Count>=720)break;
            }
            if(storm.Length!=rain.Count)storm=new byte[rain.Count];
            rain.CopyTo(storm);
        }catch(Exception ex){bridgeFailed=true;storm=new byte[0];Logger.LogWarning("Weather display unavailable "+ex.GetType().Name);}
    }
    void ShowWeather(){
        var grid=remote.Weather;
        float size=PixelsPerUnit*.5f;
        for(int j=0;j+4<grid.Length;j+=5){
            var at=ScreenPoint(new Vector2(BitConverter.ToInt16(grid,j)/256f,BitConverter.ToInt16(grid,j+2)/256f));
            int key=grid[j+4];
            Color c=key%3==0?Color.red:key%3==1?Color.yellow:Color.green;
            c.a=(key/3+1)*.1f;
            Fill(new Rect(at.x,at.y-size,size+.3f,size+.3f),c);
        }
    }
    static Runway ExternalClosure(){
        return closureField!=null&&closureField.IsStatic?closureField.GetValue(null) as Runway:null;
    }
    static byte NativeKind(Aircraft a){
        if(a.isVIP)return 1;
        if(statusField!=null&&incidentField!=null){
            var table=statusField.GetValue(null) as IDictionary;
            var state=table==null?null:table[a];
            if(state!=null&&incidentField.DeclaringType.IsInstanceOfType(state)){
                int kind=Convert.ToInt32(incidentField.GetValue(state));
                if(kind>=1&&kind<=3)return (byte)(kind+1);
            }
        }
        return (byte)(a.isEmergency?2:0);
    }
    void NativeBadge(Track t,Vector2 p,float s){
        string flag=t.Native==1?"VIP":t.Native==3?"ENG":t.Native==4?"FUEL":"EMG";
        if(t.Reward>0)flag+=" +"+t.Reward;
        var rect=Centered(p+new Vector2(0,32*s),68*s,17*s);
        Fill(rect,PanelColor);GUI.color=t.Native==1?Gold:ClosedInk;
        Fit(rect,flag,caption);GUI.color=Color.white;
    }
    bool CanSchedule(Incident next){
        if(practice)return true;
        if(CapacityEvent(next)||Urgent(next)||next==Incident.Wake||next==Incident.Birds||next==Incident.Wildfire){
            if(ExternalClosure()||storm.Length>0||PairSelection)return false;
            foreach(var r in strips)if(r.DisablePILSStart||r.DisablePILSEnd||r.DisableTakeoffStart||r.DisableTakeoffEnd)return false;
        }
        if(Urgent(next)||CapacityEvent(next)||next==Incident.Wake)
            foreach(var a in picture)if(a&&NativeKind(a)>=2)return false;
        return true;
    }
    bool ClearEntry(Vector2 p,float range){
        foreach(var a in picture)if(a&&!a.OnTheGround&&((Vector2)a.transform.position-p).sqrMagnitude<range*range)return false;
        return true;
    }
    bool CanAddTraffic(){
        if(ExternalClosure()||storm.Length>0)return false;
        int open=0;
        foreach(var strip in strips)if(!strip.DisableTakeoffStart||!strip.DisableTakeoffEnd)open++;
        return open>1&&!Crowded()&&(!adaptive.Value||occupiedStrips!=15);
    }
    bool EntryRoom(Vector2 p,Vector2 target,Aircraft[] all){
        float spacing=adaptive.Value?3.25f:2.6f;
        foreach(var a in all){
            if(!a)continue;
            Vector2 rel=(Vector2)a.transform.position-p;
            if(rel.sqrMagnitude<spacing*spacing)return false;
            if(!adaptive.Value||rel.sqrMagnitude>49)continue;
            float rad=a.heading*Mathf.Deg2Rad;
            Vector2 other=new Vector2(Mathf.Sin(rad),Mathf.Cos(rad))*Mathf.Max(.1f,a.speed*Aircraft.SpeedScale);
            Vector2 dv=other-(target-p).normalized*.24f;
            float dt=Mathf.Clamp(-Vector2.Dot(rel,dv)/Mathf.Max(.001f,dv.sqrMagnitude),0,8);
            if((rel+dv*dt).sqrMagnitude<4.41f)return false;
        }
        return true;
    }
 }
}
