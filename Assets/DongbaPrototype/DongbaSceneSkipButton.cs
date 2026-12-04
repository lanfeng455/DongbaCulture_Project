using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DongbaPrototype {
// Interface decoration, not a Dongba pictograph. Both skip entry points keep
// their existing hit rectangles and actions; this component is presentation only.
[DisallowMultipleComponent]
public sealed class DongbaSceneSkipButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler {
    Button button; Image paper, top, bottom, left, right, holdTrack, holdFill;
    Text caption; SceneSkipMark mark; Shadow paperShadow;
    bool hover, selected, pressed, confirming, holdMode;
    float focus, press, confirmation, holdProgress;
    Graphic[] graphics; Material appliedMaterial;

    public bool ConfirmationVisible => confirming;
    public float HoldProgress => holdProgress;
    public static DongbaSceneSkipButton Attach(Button button, Text label) {
        var style=button.GetComponent<DongbaSceneSkipButton>();
        if(style==null)style=button.gameObject.AddComponent<DongbaSceneSkipButton>();
        style.Initialize(button,label);return style;
    }
    void Initialize(Button source, Text label) {
        if(button!=null)return;
        button=source;caption=label;
        paper=button.GetComponent<Image>();if(paper==null)paper=button.gameObject.AddComponent<Image>();
        paper.sprite=DongbaUIStyle.PaperSprite;paper.type=Image.Type.Sliced;
        paper.color=Color.white;paper.raycastTarget=true;paper.raycastPadding=Vector4.zero;
        button.targetGraphic=paper;button.transition=Selectable.Transition.None;
        paperShadow=paper.gameObject.AddComponent<Shadow>();
        paperShadow.effectColor=new Color(.18f,.115f,.06f,.2f);
        paperShadow.effectDistance=new Vector2(2,-3);paperShadow.useGraphicAlpha=true;

        top=Rule("Upper ink edge",new Vector2(0,1),Vector2.one,new Vector2(5,-5),new Vector2(-5,-3.6f));
        bottom=Rule("Lower ink edge",Vector2.zero,new Vector2(1,0),new Vector2(5,3.6f),new Vector2(-5,5));
        left=Rule("Left ink edge",Vector2.zero,new Vector2(0,1),new Vector2(3.6f,5),new Vector2(5,-5));
        right=Rule("Right ink edge",new Vector2(1,0),Vector2.one,new Vector2(-5,5),new Vector2(-3.6f,-5));
        var icon=DongbaUIStyle.Rect("Skip forward / UI symbol",transform,new Vector2(0,.5f),new Vector2(.5f,.5f),new Vector2(28,0),new Vector2(23,23));
        mark=icon.gameObject.AddComponent<SceneSkipMark>();mark.raycastTarget=false;

        caption.raycastTarget=false;caption.alignment=TextAnchor.MiddleLeft;
        caption.horizontalOverflow=HorizontalWrapMode.Wrap;caption.verticalOverflow=VerticalWrapMode.Truncate;
        caption.resizeTextForBestFit=false;
        var textRect=caption.rectTransform;textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;
        textRect.offsetMin=new Vector2(54,7);textRect.offsetMax=new Vector2(-14,-7);
        caption.transform.SetAsLastSibling();
        holdTrack=Rule("Hold B track",Vector2.zero,new Vector2(1,0),new Vector2(14,7),new Vector2(-14,9.5f));
        var fill=DongbaUIStyle.Rect("Hold B progress",holdTrack.transform,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);
        fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;
        holdFill=fill.gameObject.AddComponent<Image>();holdFill.raycastTarget=false;
        graphics=GetComponentsInChildren<Graphic>(true);
        Render();
    }
    Image Rule(string title,Vector2 min,Vector2 max,Vector2 insetMin,Vector2 insetMax) {
        var rect=DongbaUIStyle.Rect(title,transform,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);
        rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=insetMin;rect.offsetMax=insetMax;
        var image=rect.gameObject.AddComponent<Image>();image.sprite=DongbaUIStyle.BrushSprite;image.raycastTarget=false;return image;
    }
    // The caller supplies the existing hold timer. Never synthesize clicks or
    // advance the skip timer here, including when the app loses focus.
    public void SetPresentation(bool confirm, bool headsetHold, float normalizedHold=0) {
        confirming=confirm;holdMode=headsetHold;holdProgress=Mathf.Clamp01(normalizedHold);Render();
    }
    public void SetMaterial(Material material) {
        if(appliedMaterial==material||graphics==null)return;
        appliedMaterial=material;foreach(var graphic in graphics)if(graphic!=null)graphic.material=material;
    }
    void OnEnable(){hover=selected=pressed=false;focus=press=confirmation=0;}
    void OnDisable(){hover=selected=pressed=false;holdProgress=0;}
    void Update(){
        bool enabled=button!=null&&button.IsInteractable();float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*18);
        focus=Mathf.Lerp(focus,enabled&&(hover||selected)?1:0,blend);
        press=Mathf.Lerp(press,enabled&&(pressed||holdProgress>0)?1:0,blend);
        confirmation=Mathf.Lerp(confirmation,enabled&&confirming?1:0,blend);Render();
    }
    void Render(){
        if(button==null||caption==null)return;
        bool enabled=button.IsInteractable();
        Color quiet=new Color(.99f,.985f,.97f,1),warm=new Color(1,.93f,.84f,1);
        paper.color=enabled?Color.Lerp(Color.Lerp(quiet,Color.white,focus),warm,Mathf.Max(confirmation*.7f,press*.8f)):new Color(.95f,.95f,.93f,.96f);
        var edge=enabled?Color.Lerp(new Color(.37f,.255f,.15f,.56f),new Color(.56f,.22f,.105f,.90f),Mathf.Max(focus*.75f,confirmation)):new Color(.40f,.36f,.30f,.32f);
        top.color=bottom.color=left.color=right.color=edge;
        mark.color=enabled?Color.Lerp(DongbaUIStyle.Accent,new Color(.40f,.13f,.065f,1),Mathf.Max(press,confirmation)):new Color(.47f,.42f,.35f,.8f);
        caption.color=enabled?Color.Lerp(DongbaUIStyle.Ink,DongbaUIStyle.Accent,Mathf.Max(focus*.5f,confirmation)):new Color(.47f,.42f,.35f,1);
        paperShadow.effectDistance=Vector2.Lerp(new Vector2(2,-3),new Vector2(1,-1),press);
        holdTrack.gameObject.SetActive(holdMode&&holdProgress>0&&enabled);
        holdTrack.color=new Color(.42f,.28f,.16f,.18f);holdFill.color=DongbaUIStyle.Accent;
        holdFill.rectTransform.anchorMax=new Vector2(holdProgress,1);
    }
    public void OnPointerEnter(PointerEventData e){hover=true;}
    public void OnPointerExit(PointerEventData e){hover=false;pressed=false;}
    public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)pressed=true;}
    public void OnPointerUp(PointerEventData e){pressed=false;}
    public void OnSelect(BaseEventData e){selected=true;}
    public void OnDeselect(BaseEventData e){selected=false;pressed=false;}
}

// A conventional double triangle and stop bar; deliberately not a script asset.
sealed class SceneSkipMark : MaskableGraphic {
    protected override void OnPopulateMesh(VertexHelper vh) {
        vh.Clear();var r=rectTransform.rect;
        Triangle(vh,r,new Vector2(.08f,.22f),new Vector2(.08f,.78f),new Vector2(.39f,.5f));
        Triangle(vh,r,new Vector2(.38f,.22f),new Vector2(.38f,.78f),new Vector2(.69f,.5f));
        int start=vh.currentVertCount;
        Vertex(vh,r,new Vector2(.78f,.22f));Vertex(vh,r,new Vector2(.78f,.78f));
        Vertex(vh,r,new Vector2(.87f,.78f));Vertex(vh,r,new Vector2(.87f,.22f));
        vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start+2,start+3,start);
    }
    void Triangle(VertexHelper vh,Rect r,Vector2 a,Vector2 b,Vector2 c){int i=vh.currentVertCount;Vertex(vh,r,a);Vertex(vh,r,b);Vertex(vh,r,c);vh.AddTriangle(i,i+1,i+2);}
    void Vertex(VertexHelper vh,Rect r,Vector2 p){var v=UIVertex.simpleVert;v.position=new Vector3(r.xMin+r.width*p.x,r.yMin+r.height*p.y,0);v.color=color;vh.AddVert(v);}
}
}
