using System;
using UnityEngine;
using UnityEngine.UI;

namespace KLAX {
 // Separate screen-space controls also work on guest seats, where the local
 // game HUD is hidden. The layout uses pixels so CanvasScaler cannot double it.
 internal sealed class Controls : MonoBehaviour {
    internal RectTransform left,right,calls,options,logs;
    Image shield;
    string language;
    static RectTransform Child(Transform parent,string name){
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
        return r;
    }
    internal static Controls Make(){
        var go=new GameObject("KLAX controls",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        var canvas=go.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=2200;
        var c=go.AddComponent<Controls>();
        var blocker=Child(c.transform,"Room input shield");
        blocker.anchorMin=Vector2.zero;blocker.anchorMax=Vector2.one;
        blocker.offsetMin=blocker.offsetMax=Vector2.zero;
        c.shield=blocker.gameObject.AddComponent<Image>();
        c.shield.color=new Color(0,0,0,.18f);
        blocker.gameObject.SetActive(false);
        return c;
    }
    internal RectTransform Add(string text,UnityEngine.Events.UnityAction action){
        var root=Child(transform,text);
        var bg=root.gameObject.AddComponent<Image>();
        var b=root.gameObject.AddComponent<Button>();
        b.targetGraphic=bg;
        var colors=b.colors;
        colors.normalColor=colors.selectedColor=new Color(.205f,.205f,.205f,.96f);
        colors.highlightedColor=new Color(.32f,.32f,.32f);
        colors.pressedColor=new Color(.13f,.13f,.13f);
        colors.fadeDuration=.07f;b.colors=colors;
        b.navigation=new Navigation{mode=Navigation.Mode.None};
        b.onClick.AddListener(action);
        var r=Child(root,"Label");
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=new Vector2(2,0);r.offsetMax=new Vector2(-2,0);
        var t=r.gameObject.AddComponent<Text>();
        t.alignment=TextAnchor.MiddleCenter;t.fontStyle=FontStyle.Bold;
        t.color=Color.white;t.raycastTarget=false;t.supportRichText=false;
        t.resizeTextForBestFit=true;t.resizeTextMinSize=8;
        t.horizontalOverflow=HorizontalWrapMode.Wrap;
        return root;
    }
    internal void Refresh(){
        var code=Ui.Language;
        if(code==language)return;
        language=code;
        Translate(left);Translate(right);if(calls)Translate(calls);if(options)Translate(options);if(logs)Translate(logs);
    }
    static void Translate(RectTransform root){
        var t=root.GetComponentInChildren<Text>(true);
        t.font=Ui.Face;t.text=root.name=="KLAX Logs"?LogWords.Text(0):root.name=="KLAX F6"?"KLAX   /   F6":Ui.T(root.name);
    }
    internal void Modal(bool visible){
        if(shield.gameObject.activeSelf!=visible)shield.gameObject.SetActive(visible);
    }
    internal static void Place(RectTransform r,bool show,float x,float y,float w,float h,float size){
        if(r.gameObject.activeSelf!=show)r.gameObject.SetActive(show);
        if(!show)return;
        var dimensions=new Vector2(Mathf.Round(w),Mathf.Round(h));
        if(r.sizeDelta!=dimensions){
            r.sizeDelta=dimensions;
            var t=r.GetComponentInChildren<Text>(true);
            t.resizeTextMaxSize=t.fontSize=Mathf.Max(9,Mathf.RoundToInt(size));
        }
        var target=new Vector2(Mathf.Round(x),-Mathf.Round(y));
        if(r.anchoredPosition!=target)r.anchoredPosition=target;
    }
    internal bool Contains(Vector2 pos){
        pos.y=Screen.height-pos.y;
        return (logs&&logs.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(logs,pos)) || (options&&options.gameObject.activeInHierarchy&&RectTransformUtility.RectangleContainsScreenPoint(options,pos)) || (calls && calls.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(calls,pos)) ||
               (left && left.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(left,pos)) ||
               (right && right.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(right,pos));
    }
 }

 public sealed partial class Room {
    Controls bar;
    float nextBlankCheck;
    bool empty;
    readonly Vector3[] corners=new Vector3[4];
    void LateUpdate(){
        if(instance!=this || !editor || playing || starting)return;
        var input=editor.MapName;
        if(!input || !input.textComponent)return;
        if(!bar){
            bar=Controls.Make();
            bar.left=bar.Add("KLAX Solo",delegate{Solo(true);});
            bar.right=bar.Add("KLAX Multiplayer",Toggle);
        }
        bar.Refresh();bar.Modal(open);
        // Never load over an edit. Check again at the moment of activation.
        if(Time.realtimeSinceStartup>=nextBlankCheck){
            empty=Blank();nextBlankCheck=Time.realtimeSinceStartup+.25f;
        }
        bool show=!open && empty && input.text.Length==0 && input.gameObject.activeInHierarchy;
        var rect=(RectTransform)input.transform;
        rect.GetWorldCorners(corners);
        var canvas=input.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        Vector2 hi=RectTransformUtility.WorldToScreenPoint(cam,corners[2]);
        Vector2 lo=RectTransformUtility.WorldToScreenPoint(cam,corners[0]);
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        float gap=6*scale,h=Mathf.Max(26,26*scale),w=200*scale;
        float x=hi.x+gap,y=Screen.height-(hi.y+lo.y+h)*.5f;
        // Narrow displays may have no unused space before Play. Use the
        // strip above the editor's green boundary only on a blank canvas.
        if(scale<.74f || y<0 || x+w>Screen.width-180*(hi.x-lo.x)/500f || hi.x<=lo.x){
            x=10*scale;y=Screen.height-lo.y+16*scale;w=Mathf.Min(Screen.width-2*x,Mathf.Max(205,270*scale));
        }
        float first=w*.36f;
        Controls.Place(bar.left,show&&!lobby.IsValid()&&pending==0,x,y,first,h,12*scale);
        Controls.Place(bar.right,show,x+first+gap,y,w-first-gap,h,12*scale);
    }
 }

 public sealed partial class Sector {
    Controls controls;
    int controlsWidth,controlsHeight,controlsState=-1;
    void UpdateControls(){
        bool active=level && cam && !failed && (clock!=null||guest);
        if(!active){if(controls)controls.gameObject.SetActive(false);return;}
        bool shared=mode=="host"||guest;
        if(!controls){
            controlsState=-1;controls=Controls.Make();
            const string shortcut="KLAX F6";controls.options=controls.Add(shortcut,delegate{panel=!panel;placing=false;toolsPage=false;logQuestion=0;});
            controls.logs=controls.Add("KLAX Logs",OpenLogs);
            controls.left=controls.Add("Full View",Expand);
            controls.right=controls.Add("Multiplayer",Room.Toggle);
            if(shared)controls.calls=controls.Add("Callsigns",delegate{showCalls=!showCalls;});
        }
        bool available=!level.ShowingPauseMenu && !level.ShowingOptions &&
            !(UpgradeManager.Instance && UpgradeManager.Instance.HasShowingUpgradePanel) && !PairSelection;
        bool show=available && !Room.Visible&&!panel&&!ReportPaused&&(!guest||ScopeReady&&!YieldControls());
        if(controls.gameObject.activeSelf!=available)controls.gameObject.SetActive(available);
        controls.Refresh();
        int state=(available?1:0)|(show?2:0)|(shared?4:0)|(guest?8:0)|(fullView?16:0)|((Room.Visible||panel||ReportPaused)?32:0);
        if(controlsState==state&&controlsWidth==Screen.width&&controlsHeight==Screen.height)return;
        controlsWidth=Screen.width;controlsHeight=Screen.height;controlsState=state;
        controls.Modal((state&32)!=0);
        float s=Mathf.Clamp(Mathf.Min(Screen.width/1280f,Screen.height/720f),.85f,3f);
        float y=Screen.height-68*s;
        Controls.Place(controls.logs,show,10*s,y-(shared?136:68)*s,116*s,29*s,13*s);
        Controls.Place(controls.options,show,10*s,y-(shared?102:34)*s,116*s,29*s,13*s);
        Controls.Place(controls.left,show&&!guest&&!fullView,10*s,y,116*s,29*s,13*s);
        if(controls.calls)Controls.Place(controls.calls,show&&shared,10*s,y-68*s,116*s,29*s,13*s);
        Controls.Place(controls.right,show&&shared,10*s,y-34*s,116*s,29*s,13*s);
    }
 }
}
