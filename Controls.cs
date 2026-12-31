using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace KLAX {
 // Separate screen-space controls also work on guest seats, where the local
 // game HUD is hidden. The layout uses pixels so CanvasScaler cannot double it.
 internal sealed class Controls : MonoBehaviour {
    internal RectTransform left,right;
    Image shield;
    TMP_FontAsset font;
    static RectTransform Child(Transform parent,string name){
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
        return r;
    }
    internal static Controls Make(TMP_FontAsset font){
        var go=new GameObject("KLAX controls",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        var canvas=go.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=2200;
        var c=go.AddComponent<Controls>();
        c.font=font;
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
        r.offsetMin=new Vector2(4,0);r.offsetMax=new Vector2(-4,0);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        if(font)t.font=font;
        t.text=text;t.alignment=TextAlignmentOptions.Center;t.fontStyle=FontStyles.Bold;
        t.color=Color.white;t.raycastTarget=false;t.enableWordWrapping=false;
        t.enableAutoSizing=true;t.fontSizeMin=8;
        return root;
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
            r.GetComponentInChildren<TMP_Text>().fontSizeMax=Mathf.Round(size);
        }
        r.anchoredPosition=new Vector2(Mathf.Round(x),-Mathf.Round(y));
    }
    internal bool Contains(Vector2 pos){
        pos.y=Screen.height-pos.y;
        return (left && left.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(left,pos)) ||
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
            bar=Controls.Make(input.textComponent.font);
            bar.left=bar.Add("KLAX Solo",delegate{Solo(true);});
            bar.right=bar.Add("KLAX Multiplayer",Toggle);
        }
        bar.Modal(open);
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
        if(y<0 || x+w>Screen.width-180*(hi.x-lo.x)/500f || hi.x<=lo.x){
            x=10*scale;y=Screen.height-lo.y+16*scale;
        }
        Controls.Place(bar.left,show&&!lobby.IsValid()&&pending==0,x,y,74*scale,h,12*scale);
        Controls.Place(bar.right,show,x+74*scale+gap,y,w-74*scale-gap,h,12*scale);
    }
 }

 public sealed partial class Sector {
    Controls controls;
    void UpdateControls(){
        bool active=level && cam && !failed && (clock!=null||guest);
        if(!active){if(controls)controls.gameObject.SetActive(false);return;}
        bool shared=mode=="host"||guest;
        if(!controls){
            var label=level.GuiRT?level.GuiRT.GetComponentInChildren<TMP_Text>(true):null;
            controls=Controls.Make(label?label.font:null);
            controls.left=controls.Add("Full View",Expand);
            controls.right=controls.Add("Multiplayer",Room.Toggle);
        }
        bool available=!level.ShowingPauseMenu && !level.ShowingOptions &&
            !(UpgradeManager.Instance && UpgradeManager.Instance.HasShowingUpgradePanel) && !wasChoosing;
        bool show=available && !Room.Visible;
        controls.gameObject.SetActive(available);
        controls.Modal(Room.Visible);
        float s=Mathf.Clamp(Mathf.Min(Screen.width/1280f,Screen.height/720f),.85f,3f);
        float y=Screen.height-68*s;
        Controls.Place(controls.left,show&&!guest&&!fullView,10*s,y,82*s,29*s,13*s);
        Controls.Place(controls.right,show&&shared,10*s,y-34*s,99*s,29*s,13*s);
    }
 }
}
