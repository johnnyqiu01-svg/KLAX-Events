using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using BepInEx.Configuration;
using HarmonyLib;
namespace KLAX {
 public sealed partial class Sector {
    sealed class Episode {public Episode(){}public int Stamp;}
    static int nextEpisode;
    static readonly ConditionalWeakTable<object,Episode> epochs=new ConditionalWeakTable<object,Episode>();
    static int Maneuver(object component){
        var e=epochs.GetOrCreateValue(component);
        if(e.Stamp==0){if(nextEpisode==int.MaxValue)nextEpisode=0;e.Stamp=++nextEpisode;}
        return e.Stamp;
    }
    static void ChangedLevel(object __instance,bool __result){
        if(__result)epochs.Remove(__instance);
    }
    static ConfigEntry<int> frameCap;
    static ConfigEntry<bool> conflictLabels;
    int savedVSync,savedTarget;
    bool ownsRate;
    static readonly int[] caps={0,60,90,120,144};
    static void SetupPace(ConfigFile config){
        frameCap=config.Bind("Display","FrameLimit",0,"0 follows the game. 60, 90, 120 or 144 temporarily disables VSync during KLAX only.");
        conflictLabels=config.Bind("Display","CrossingAdvice",true,"Amber advisory for converging flights on different approaches.");
    }
    static int RateLimit {get{return Array.IndexOf(caps,frameCap.Value)>0?frameCap.Value:0;}}
    void AdjustPace(){
        if(RateLimit==0){ReleasePace();return;}
        if(!ownsRate){savedVSync=QualitySettings.vSyncCount;savedTarget=Application.targetFrameRate;ownsRate=true;}
        QualitySettings.vSyncCount=0; Application.targetFrameRate=RateLimit;
    }
    void ReleasePace(){
        if(!ownsRate)return;
        QualitySettings.vSyncCount=savedVSync;Application.targetFrameRate=savedTarget;ownsRate=false;
    }
    void PaceButtons(){
        if(Tile(334,288,309,"FPS    "+(RateLimit==0?L(11):RateLimit.ToString()),RateLimit!=0)){
            frameCap.Value=caps[(Array.IndexOf(caps,RateLimit)+1)%caps.Length];AdjustPace();
        }
        if(Tile(18,328,625,E(16)+"    "+L(conflictLabels.Value?13:11),conflictLabels.Value))conflictLabels.Value=!conflictLabels.Value;
    }
    struct ApproachSample {
        internal int Id,Strip,Level;
        internal Vector2 Pos,V;
        internal bool Landing;
    }
    readonly List<ApproachSample> pathsNear=new List<ApproachSample>(32);
    readonly Dictionary<int,Vector2> lastPosition=new Dictionary<int,Vector2>(32);
    readonly HashSet<int> converging=new HashSet<int>();
    float measuredAt;
    // Both arrivals descend on final. Waiting for matching levels can give
    // zero notice when one descends into an already occupied approach.
    static bool ApproachLevels(int a,int b,bool bothLanding){
        return a==b || (bothLanding && Math.Abs(a-b)==1);
    }
    static bool Meet(Vector2 separation,Vector2 closing){
        float speed=closing.sqrMagnitude;
        if(speed<.0001f||separation.sqrMagnitude>16f)return false;
        float t=-Vector2.Dot(separation,closing)/speed;
        return t>0&&t<=7 && (separation+t*closing).sqrMagnitude<1.2f*1.2f;
    }
    void CheckConvergence(){
        if(guest||!Running||!AircraftManager.Instance)return;
        float elapsed=(Time.time-measuredAt)/Constants.NormalSpeedTimeScale;
        if(elapsed<.18f)return;
        measuredAt=Time.time;pathsNear.Clear();
        if(altitudeType==null)BindLevels();
        foreach(var a in picture){
            if(!a||a.OnTheGround||a.state==Aircraft.State.TouchedDown||a.state==Aircraft.State.Crashed)continue;
            var pos=(Vector2)a.transform.position;
            // Long finals can converge well outside the inner approach area.
            int id=a.GetInstanceID();Vector2 prev=Vector2.zero;
            bool valid=elapsed<1&&lastPosition.TryGetValue(id,out prev);
            if(!valid)continue;
            var alt=altitudeType==null?null:a.GetComponent(altitudeType);
            if(!alt||altitude==null||(bool)altitudeDisabled.GetValue(alt))continue;
            int h=Step(altitude.GetValue(alt));if(h<=0)continue;
            bool landing=a.state==Aircraft.State.Landing&&a.LandingRunway;
            int strip=Array.IndexOf(strips,landing?a.LandingRunway:a.takeOffRunway);
            Vector2 v=(pos-prev)/elapsed;if(v.sqrMagnitude>4)continue;
            pathsNear.Add(new ApproachSample{Id=id,Strip=strip,Level=h,Pos=pos,V=v,Landing=landing});
        }
        lastPosition.Clear();converging.Clear();
        foreach(var a in picture)if(a)lastPosition[a.GetInstanceID()]=a.transform.position;
        for(int i=0;i<pathsNear.Count;i++)for(int j=i+1;j<pathsNear.Count;j++){
            var a=pathsNear[i];var b=pathsNear[j];
            if((!a.Landing&&!b.Landing)||a.Strip==b.Strip)continue;
            if(!ApproachLevels(a.Level,b.Level,a.Landing&&b.Landing))continue;
            if(a.Strip>=0&&b.Strip==(a.Strip^1)&&protectedPlanes.ContainsKey(a.Id)&&protectedPlanes.ContainsKey(b.Id))continue;
            if(!Meet(a.Pos-b.Pos,a.V-b.V))continue;
            converging.Add(a.Id);converging.Add(b.Id);
        }
    }
    void Advice(Vector2 center,float s){
        if(!conflictLabels.Value)return;
        var rect=Centered(center+new Vector2(0,-58)*s,93*s,18*s);
        Fill(rect,PanelColor);GUI.color=Gold;Fit(rect,E(17),caption);GUI.color=Color.white;
    }
 }
}
