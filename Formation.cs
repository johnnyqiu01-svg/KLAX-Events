using System;
using System.Linq;
using UnityEngine;

namespace KLAX {
 public sealed partial class Sector {
    // Distances are world units. The three tracks have no player input handlers.
    readonly Vector2[] tracks=new Vector2[3], headings=new Vector2[3];
    readonly float[] protectedRadius=new float[3];
    Vector2 threshold, axis, side;
    float startDistance, travel, peel, roll, departAt, entryOffset;
    bool split, touchdown, secured, hazardWarning;
    static Texture2D jumbo, falcon, ring;
    string operation;

    float LiveWind(){
        try{
            var real=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>a.GetType("MiniRealisticAirways.Plugin")!=null);
            if(real!=null && !(bool)real.GetType("MiniRealisticAirways.Settings").GetField("DISABLE_WIND",Any).GetValue(null)){
                var sock=real.GetType("MiniRealisticAirways.Plugin").GetField("windsock_",Any).GetValue(null);
                if(sock!=null)return (float)sock.GetType().GetField("windDirection_",Any).GetValue(sock);
            }
        }catch(Exception e){ Logger.LogWarning("Wind reading unavailable "+e.Message); }
        return 277f;
    }
    void StartFormation(){
        var r=strips[0];
        bool west=Mathf.Abs(Mathf.DeltaAngle(LiveWind(),277))<=90;
        operation=west?"24R":"06L";
        Vector2 a=r.TakeoffStart.transform.position, b=r.TakeoffEnd.transform.position;
        threshold=(a.x>b.x)==west?a:b;
        axis=((Vector2)r.transform.position-threshold).normalized;
        side=new Vector2(-axis.y,axis.x);
        roll=Vector2.Distance(a,b)*.85f;
        // Stabilized final in the active direction. Allow room for the trailing wingmen.
        startDistance=Mathf.Max(6,(cam.orthographicSize*cam.aspect-2.7f+Mathf.Sign(axis.x)*threshold.x)/Mathf.Abs(axis.x));
        travel=Mathf.Clamp(startDistance/.25f,42,74);
        peel=travel*(1-Mathf.Min(.48f,5f/startDistance));
        // One straight and four offset entries. End the turn before escort separation.
        float room=cam.orthographicSize-Mathf.Abs((threshold-axis*startDistance).y)-2.65f;
        float span=Mathf.Clamp(Mathf.Min(room,.31f*startDistance*peel/travel),0,4.2f);
        entryOffset=(clock.Variant-2)*.5f*span;
        split=touchdown=secured=false;
        departAt=10;
        Change(r,true,true,true,true);
        FormationPreview();if(!clock.Active)return;
        detail="Clear "+operation+"   /   Protected flight in 10 s";
        if(Tracing)TraceInfo("AF1 reserved "+operation+" final="+startDistance+" approach="+travel+" rollout="+roll+" offset="+entryOffset);
    }
    void Formation(float elapsed){
        float t=elapsed-departAt;
        if(t<0){
            detail="Clear "+operation+"   /   Formation in "+Mathf.CeilToInt(-t)+" s";
            return;
        }
        if(generated==0){
            if(!BeginHazard(!Busy(strips[0])&&SafeFormation(0)))return;
            generated=3;
            if(Tracing)TraceInfo("AF1 airborne B747 and two F-16s. Three moving zones.");
        }
        float d=startDistance*(1-t/travel);
        // The rollout starts at approach speed and brakes to rest.
        float brake=2*roll*travel/startDistance;
        float u=Mathf.Clamp01((t-travel)/brake);
        tracks[0]=threshold+axis*(t<travel?-d:roll*u*(2-u));
        headings[0]=axis;
        if(t<peel){
            // Quintic easing gives zero lateral speed and acceleration at both ends.
            float v=1-t/peel, w=v*(1-v);
            tracks[0]+=side*(entryOffset*v*v*v*(10+v*(6*v-15)));
            headings[0]=(axis*(startDistance/travel)-side*(30*entryOffset*w*w/peel)).normalized;
        }
        protectedRadius[0]=t>=travel?0:Mathf.Lerp(.34f,1.16f,Mathf.InverseLerp(.2f,3.8f,d));
        float turn=Mathf.Max(0,t-peel);
        if(!split && t>=peel){split=true;if(Tracing)TraceInfo("AF1 escort break "+tracks[0]);}
        for(int i=1;i<=2;i++){
            float sign=i==1?1:-1;
            protectedRadius[i]=.78f;
            if(t<peel){
                var h=headings[0];
                tracks[i]=tracks[0]-h*1.03f+new Vector2(-h.y,h.x)*(sign*1.35f);
                headings[i]=h;
                continue;
            }
            // Curved breakaway with continuous position and velocity at separation.
            float speed=startDistance/travel;
            float angle=Mathf.Min(turn*.24f,1.85f);
            float extra=Mathf.Max(0,turn-1.85f/.24f);
            float forward=(Mathf.Sin(angle)/.24f-turn)*speed;
            float outward=(1-Mathf.Cos(angle))/.24f*speed;
            float escape=extra*(speed+Mathf.Min(.66f,.042f*extra));
            forward+=Mathf.Cos(angle)*escape;
            outward+=Mathf.Sin(angle)*escape;
            tracks[i]=threshold+axis*(-d-1.03f+forward)+side*(sign*(1.35f+outward));
            headings[i]=axis*Mathf.Cos(angle)+side*(sign*Mathf.Sin(angle));
        }
        detail=split?"Escorts breaking away   /   Auto-land "+operation:"B747 + 2 F-16   /   Keep clear of rings";
        if(t>=travel){
            if(!touchdown){touchdown=true;if(Tracing)TraceInfo("AF1 automatic touchdown "+operation+" at "+tracks[0]);}
            detail="Air Force One down   /   "+operation+" occupied";
        }
        if(u>=1){
            if(!secured){secured=true;if(Tracing)TraceInfo("AF1 runway vacated. Escort tracks "+tracks[1]+" "+tracks[2]);}
            detail="Air Force One clear   /   Reopening "+operation;
            if(t>travel+brake+2){Finish();return;}
        }
        CheckAirspace(t,true);
    }
    // Count a continuous incursion across overlapping rings only once.
    readonly System.Collections.Generic.Dictionary<Aircraft,float> entered=new System.Collections.Generic.Dictionary<Aircraft,float>();
    void CheckAirspace(float t,bool formation){
        hazardWarning=false;
        foreach(var a in AircraftManager.GetAircraft()){
            if(!a || a.state==Aircraft.State.TouchedDown || a.state==Aircraft.State.Crashed)continue;
            Vector2 pos=a.transform.position;
            float margin=formation?float.MaxValue:Vector2.Distance(pos,zone)-radius;
            if(formation)for(int j=0;j<3;j++){
                if(protectedRadius[j]>0)margin=Mathf.Min(margin,Vector2.Distance(pos,tracks[j])-protectedRadius[j]);
            }
            if(margin<.55f)hazardWarning=true;
            if(margin>0){entered.Remove(a);if(margin>.18f)inside.Remove(a);continue;}
            float when;
            if(!entered.TryGetValue(a,out when)){entered[a]=t;continue;}
            if(practice||t<(formation?3:8) || t-when<1.25f || !RestrictedAreaManager.Instance || !inside.Add(a))continue;
            if(Tracing)TraceInfo("Protected zone entered "+a.callsign);
            RestrictedAreaManager.Instance.AreaEnter(a);
            if(GameOverManager.Instance && GameOverManager.Instance.GameOverFlag)break;
        }
    }
    // Original radar marks shared across consecutive retries. Nose points up.
    static Color32[] MarkPixels(int kind,int n){
        var colors=new Color32[n*n];
        for(int i=0;i<n*n;i++){
            float x=(i%n+.5f)*2/n-1,y=(i/n+.5f)*2/n-1;
            float a=System.Math.Abs(x),r=(float)System.Math.Sqrt(x*x+y*y);
            if(kind==2){
                bool dash=r>.938f && r<1 && (float)System.Math.Cos((float)System.Math.Atan2(y,x)*26)>-.48f;
                colors[i]=new Color32(255,255,255,(byte)(dash?243:r<.94f?24:0));
                continue;
            }
            bool shape;
            if(kind==0){
                shape=(a<.105f && y>-.91f && y<.83f) || (x*x+(y-.83f)*(y-.83f)<.011f)
                  || (a<.91f && y<.32f-.68f*a && y>-.075f-.345f*a)
                  || (a<.37f && y<-.53f-.62f*a && y>-.80f-.10f*a);
                for(int k=0;k<2;k++){
                    float mount=.33f+.27f*k;
                    shape|=System.Math.Abs(a-mount)<.052f && System.Math.Abs(y-(.34f-.68f*mount))<.136f;
                }
            }else{
                shape=(a<.155f && y>-.85f && y<.99f-2.9f*a)
                    || (a<.68f && y<.46f-1.05f*a && y>-.36f-.07f*a)
                    || (a<.39f && y<-.39f-.78f*a && y>-.82f);
            }
            colors[i]=new Color32(255,255,255,shape?(byte)255:(byte)0);
        }
        return colors;
    }
    static Texture2D Mark(int kind,Color32[] prepared=null){
        int n=kind==2?512:256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);
        tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
        var colors=prepared??MarkPixels(kind,n);
        tex.SetPixels32(colors);tex.Apply(true,true);return tex;
    }
    // Reuse the immutable marks through Retry. UI fonts belong to the
    // locale cache or game. Never destroy those on scene teardown.
    sealed class Raster {
        internal volatile bool done;
        internal Color32[] pixels;
        internal void Bake(object item){
            int id=(int)item;
            try{pixels=id<15?SymbolPixels(id,id<7?256:128):MarkPixels(id-15,id==17?512:256);}
            catch(Exception){pixels=null;}
            finally{done=true;}
        }
    }
    static bool ReadyIcon(int k){return k<15?symbols[k]:k==15?jumbo:k==16?falcon:ring;}
    System.Collections.IEnumerator WarmRadar(){
        // One job at a time. The worker has no reference to a level or texture.
        foreach(int k in new[]{0,2,3,4,5,1,6,7,8,9,10,11,12,13,14,17,15,16}){
            if(!level||failed)yield break;
            if(!guest&&k>=7&&k<15||ReadyIcon(k))continue;
            var job=new Raster();
            if(System.Threading.ThreadPool.QueueUserWorkItem(job.Bake,k))
                while(!job.done)yield return null;
            if(!level||failed)yield break;
            if(ReadyIcon(k))continue;
            if(k<15)SymbolTexture(k,job.pixels);
            else if(k==15)jumbo=Mark(0,job.pixels);
            else if(k==16)falcon=Mark(1,job.pixels);
            else ring=Mark(2,job.pixels);
            job.pixels=null;
            yield return null;
        }
    }
    static void ReleaseSymbols(){
        foreach(var symbol in symbols)if(symbol)Destroy(symbol);
        Array.Clear(symbols,0,symbols.Length);
        if(jumbo)Destroy(jumbo);
        if(falcon)Destroy(falcon);
        if(ring)Destroy(ring);
        jumbo=falcon=ring=null;
    }
    Vector2 ScreenPoint(Vector2 world){
        Vector3 p=cam.WorldToScreenPoint(world);return new Vector2(p.x,Screen.height-p.y);
    }
    void DrawZone(Vector2 pos,float size,Color color){
        if(size<=0)return;
        if(!ring)ring=Mark(2);
        var p=ScreenPoint(pos);
        float r=size*PixelsPerUnit;
        // Preserve the world radius. A second pass firms up very small mip levels.
        GUI.color=color;
        if(r<28*ScopeScale)GUI.DrawTexture(new Rect(p.x-r,p.y-r,2*r,2*r),ring);
        GUI.DrawTexture(new Rect(p.x-r,p.y-r,2*r,2*r),ring);
    }
    void DrawFormation(float s){
        if(!jumbo)jumbo=Mark(0);
        if(!falcon)falcon=Mark(1);
        for(int i=0;i<3;i++)DrawZone(tracks[i],protectedRadius[i],hazardWarning?new Color(1,.32f,.18f):new Color(1,.71f,.19f));
        for(int i=0;i<3;i++){
            if(i==0 && secured)continue;
            Vector2 p=ScreenPoint(tracks[i]);
            float w=s*(i==0?(touchdown?16:24):17);
            GUI.color=i==0?Color.white:new Color(.45f,.88f,1);
            var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(headings[i].x,headings[i].y)*Mathf.Rad2Deg,p);
            GUI.DrawTexture(new Rect(p.x-w,p.y-w,2*w,2*w),i==0?jumbo:falcon);
            GUI.matrix=old;
            if(i==0 && !touchdown){
                GUI.color=new Color(.04f,.07f,.1f,.91f);
                GUI.DrawTexture(new Rect(p.x-30*s,p.y+21*s,60*s,20*s),Texture2D.whiteTexture);
                GUI.color=Color.white;GUI.Label(new Rect(p.x-30*s,p.y+20*s,60*s,22*s),"AF1",caption);
            }
        }
    }
 }
}
