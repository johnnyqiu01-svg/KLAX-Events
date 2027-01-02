using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using HarmonyLib;

namespace KLAX {
 public sealed partial class Sector {
    // The same-runway forecast can visit several thousand samples per scan.
    // Scratch state is local to ONE invocation. Never share a prediction or a
    // safety decision across aircraft, ticks, commands or camera movements.
    struct Projection {
        public Camera camera;
        public Vector3 origin,x,y,z,forward;
        public float heading;
        public bool valid,hasHeading;
    }
    // At 5x the game can run 875 physics steps for a second-long hitch.
    // Keep normal simulation speed and physics precision, but don't replay
    // the entire missed second on a single render after a stall.
    float priorStepBudget,ourStepBudget;
    void LimitCatchUp(){
        if(ourStepBudget>0||strips==null||failed)return;
        float limit=Mathf.Max(.0625f,Time.fixedDeltaTime);
        if(Time.maximumDeltaTime<=limit)return;
        priorStepBudget=Time.maximumDeltaTime;
        Time.maximumDeltaTime=limit;
        ourStepBudget=Time.maximumDeltaTime;
    }
    void RestoreFrameBudget(){
        if(ourStepBudget<=0)return;
        if(Time.maximumDeltaTime==ourStepBudget)Time.maximumDeltaTime=priorStepBudget;
        ourStepBudget=0;
    }
    // Handoff and departure icons can leave the scene before DOTween
    // reads their first scale or color. Link only the new native effects.
    static DG.Tweening.Tweener LinkIconEffect(DG.Tweening.Tweener effect){
        if(effect!=null&&OurSector(currentSector)){
            var c=effect.target as Component;
            if(c)DG.Tweening.TweenSettingsExtensions.SetLink(effect,c.gameObject);
        }
        return effect;
    }
    static IEnumerable<CodeInstruction> IconEffects(IEnumerable<CodeInstruction> input){
        var link=AccessTools.Method(typeof(Sector),"LinkIconEffect");
        foreach(var op in input){
            yield return op;
            var m=op.operand as MethodInfo;
            if(op.opcode==OpCodes.Call&&m!=null&&m.DeclaringType.Namespace=="DG.Tweening"&&
               (m.Name=="DOScale"||m.Name=="DOFade")&&m.ReturnType==typeof(DG.Tweening.Tweener))
                yield return new CodeInstruction(OpCodes.Call,link);
        }
    }
    static void BindIconEffects(Harmony h,Type owner,string name){
        try{
            var m=AccessTools.Method(owner,name);
            if(m!=null)h.Patch(m,transpiler:new HarmonyMethod(typeof(Sector),"IconEffects"));
        }catch(Exception e){Logger.LogWarning("Native effects retained for "+name+". "+e.Message);}
    }
    static void PrepareForecasts(Harmony h){
        BindIconEffects(h,typeof(Aircraft),"HandOffAnimation");
        BindIconEffects(h,typeof(TakeoffTask),"OnPointDown");
        try{
            var m=AccessTools.Method(typeof(Aircraft),"GenerateLandingPathL1");
            if(m!=null)h.Patch(m,transpiler:new HarmonyMethod(typeof(Sector),"ForecastLoop"));
        }catch(Exception e){Logger.LogWarning("Standard landing predictor retained. "+e.Message);}
        try{
            var t=Real("ApproachConflictProtection");
            if(t==null)return;
            var m=AccessTools.Method(t,"Apply",new[]{typeof(Aircraft),typeof(Aircraft[])});
            if(m!=null)h.Patch(m,transpiler:new HarmonyMethod(typeof(Sector),"ForecastSnapshot"));
        }catch(Exception e){Logger.LogWarning("Standard aircraft snapshot retained. "+e.Message);}
    }
    // Produce a fresh array with exactly the same order, without two temporary
    // ToArray calls and a LINQ concatenation on each active approach check.
    static IEnumerable<CodeInstruction> ForecastSnapshot(IEnumerable<CodeInstruction> input){
        var source=AccessTools.Method(typeof(AircraftManager),"GetAircraft");
        var replacement=AccessTools.Method(typeof(Sector),"TrafficArray");
        foreach(var op in input){
            if(op.Calls(source))op.operand=replacement;
            yield return op;
        }
    }
    static Aircraft[] TrafficArray(){
        var mgr=AircraftManager.Instance;
        if(!OurSector(currentSector)||!mgr)return AircraftManager.GetAircraft();
        var arrivals=mgr.inboundAircraft;var deps=mgr.outboundAircraft;
        var copy=new Aircraft[arrivals.Count+deps.Count];
        arrivals.CopyTo(copy,0);deps.CopyTo(copy,arrivals.Count);
        return copy;
    }

    static List<Vector3> StartProjection(Aircraft a,ref Projection view){
        view=new Projection();
        var s=currentSector;
        if(!OurSector(s)||!s.cam||!s.cam.orthographic||a.state!=Aircraft.State.Landing||a.inCommand||
           a.isVIP||a.isEmergency||!a.LandingRunway||Array.IndexOf(s.strips,a.LandingRunway)<0)
            return new List<Vector3>();
        var cam=s.cam;
        view.camera=cam;
        // An orthographic world-to-viewport mapping is affine. Sample the
        // actual camera including its translation, depth and aspect ratio.
        view.origin=cam.WorldToViewportPoint(Vector3.zero);
        view.x=(cam.WorldToViewportPoint(Vector3.right*16)-view.origin)/16;
        view.y=(cam.WorldToViewportPoint(Vector3.up*16)-view.origin)/16;
        view.z=(cam.WorldToViewportPoint(Vector3.forward*16)-view.origin)/16;
        view.valid=true;
        float dist=Vector2.Distance(a.transform.position,a.landingStartPoint);
        float stride=10*Aircraft.SpeedScale*Mathf.Max(1,a.speed);
        int capacity=Mathf.Clamp(Mathf.CeilToInt(dist/Mathf.Max(.001f,stride)*1.12f)+32,64,4000);
        return new List<Vector3>(capacity);
    }
    static Vector3 ForecastPoint(Camera camera,Vector3 p,ref Projection v){
        if(!v.valid||!ReferenceEquals(camera,v.camera))return camera.WorldToViewportPoint(p);
        float x=v.origin.x+v.x.x*p.x+v.y.x*p.y+v.z.x*p.z;
        float y=v.origin.y+v.x.y*p.x+v.y.y*p.y+v.z.y*p.z;
        // The optimized sites only compare x/y against the viewport bounds.
        // Near any edge, use Unity's exact result and rounding.
        if(!(x>.051f&&x<.949f&&y>.091f&&y<.909f))return camera.WorldToViewportPoint(p);
        return new Vector3(x,y,v.origin.z+v.x.z*p.x+v.y.z*p.y+v.z.z*p.z);
    }
    static Vector3 ForwardAt(float heading,ref Projection v){
        if(v.valid&&v.hasHeading&&heading==v.heading)return v.forward;
        v.heading=heading;v.hasHeading=true;
        return v.forward=Quaternion.AngleAxis(heading,Vector3.back)*Vector3.up;
    }
    static IEnumerable<CodeInstruction> ForecastLoop(IEnumerable<CodeInstruction> input,ILGenerator generator){
        var code=new List<CodeInstruction>(input);
        var ctor=typeof(List<Vector3>).GetConstructor(Type.EmptyTypes);
        var viewport=AccessTools.Method(typeof(Camera),"WorldToViewportPoint",new[]{typeof(Vector3)});
        var back=AccessTools.PropertyGetter(typeof(Vector3),"back");
        var angle=AccessTools.Method(typeof(Quaternion),"AngleAxis");
        var up=AccessTools.PropertyGetter(typeof(Vector2),"up");
        var mul=AccessTools.Method(typeof(Quaternion),"op_Multiply",new[]{typeof(Quaternion),typeof(Vector3)});
        var sites=new List<int>();var turns=new List<int>();
        for(int i=0;i<code.Count;i++){
            if(code[i].Calls(viewport))sites.Add(i);
            if(i+4<code.Count&&code[i].Calls(back)&&code[i+1].Calls(angle)&&code[i+2].Calls(up)&&
                code[i+3].operand is MethodInfo&&((MethodInfo)code[i+3].operand).Name=="op_Implicit"&&code[i+4].Calls(mul))turns.Add(i);
        }
        int create=code.FindIndex(op=>op.opcode==OpCodes.Newobj&&Equals(op.operand,ctor));
        if(create<1||code[create-1].opcode!=OpCodes.Ldarg_2||sites.Count!=5||turns.Count!=2||
           turns[1]>=sites[4]||turns[0]<=sites[3]||create>sites[0]){
            Logger.LogWarning("Predictor layout changed. Retaining the native loop.");return code;
        }
        foreach(int index in turns)for(int k=index;k<index+5;k++)
            if(code[k].labels.Count>0||code[k].blocks.Count>0)return code;
        var state=generator.DeclareLocal(typeof(Projection));
        // Only the final bounds check, never the turn-in target calculation.
        int at=sites[4];
        if(code[at].labels.Count>0||code[at].blocks.Count>0)return code;
        code[at]=new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Sector),"ForecastPoint"));
        code.Insert(at,new CodeInstruction(OpCodes.Ldloca,state));
        turns.Reverse();
        foreach(int pos in turns){
            code.RemoveRange(pos,5);
            code.InsertRange(pos,new[]{new CodeInstruction(OpCodes.Ldloca,state),
                new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Sector),"ForwardAt"))});
        }
        code[create]=new CodeInstruction(OpCodes.Ldarg_0);
        code.InsertRange(create+1,new[]{new CodeInstruction(OpCodes.Ldloca,state),
            new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Sector),"StartProjection"))});
        Logger.LogInfo("Landing forecast scratch buffers enabled.");
        return code;
    }
 }
}
