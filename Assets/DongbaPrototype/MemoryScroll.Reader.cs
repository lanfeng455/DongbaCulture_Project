using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
public sealed partial class MemoryScroll {
    static MemoryScroll reader;
    internal static bool Reading=>reader!=null;
    static readonly string[] Clues={"双蛇","白狐","熊与白猪","松鼠","神鸟","林中树木","林中走兽"};
    static readonly string[] CluesEn={"Two snakes","White fox","Bear and boar","Squirrel","Sacred bird","Trees","Wild animals"};
    static readonly string[] Places={"第一山 · 双蛇","第二山 · 白狐","第三山 · 熊与白猪","第四山 · 松鼠","第四山 · 神鸟","入林 · 父子","入林 · 父子"};
    static readonly string[] PlacesEn={"Hill I   /   The snakes","Hill II   /   The fox","Hill III   /   Bear and boar","Hill IV   /   The squirrel","Hill IV   /   The sacred bird","Into the forest   /   Father and son","Into the forest   /   Father and son"};
    static readonly string[] Recalled={
        "两条蛇缠得紧紧的。我把它们解开了，又把它们各自送回了洞。",
        "白狐说，它看见两条蛇各自回了洞。白归高处，黑归低处，爹也这样教过我。",
        "板栗裂成了两半。正好，黑熊一半，白猪一半。",
        "草叶底下的松子都找回来了。松鼠有了过冬的口粮。",
        "神鸟借我一双眼。雾里的路，一直都在。",
        "树倒下时，我只听见斧头的响声。",
        "猎物倒下时，我只想着自家的火塘。"
    };
    static readonly string[] RecalledEn={
        "I untangled the two snakes. I helped each one find its way home.",
        "The fox saw both snakes reach their dens. White high, black low. Dad taught me that.",
        "The chestnut split in two. Half for the bear, half for the boar.",
        "I found the lost pine nuts in the grass. The squirrel has food for winter.",
        "The bird lent me its eyes. The path had been there all along.",
        "When the tree fell, all I heard was my axe.",
        "When the animal fell, all I thought of was our hearth."
    };

    int selected=-1, pageFrame;
    float previousScale, entered;
    bool lastLanguage;
    RectTransform leaf;
    Text bookTitle, back, location, meaning, recollection, progress, hint, folio;
    RawImage specimen;
    readonly Text[] entries=new Text[7], numbers=new Text[7];
    readonly Image[] strokes=new Image[7];

    static Text BookText(Transform parent,string id,float x,float y,float w,float h,int size,TextAnchor align=TextAnchor.MiddleLeft){
        var text=Label(id,parent,"",new Vector2(x,-y),new Vector2(w,h),size);
        text.alignment=align;
        Serif(text);
        return text;
    }
    static void ActionArea(Transform parent,string id,float x,float y,float w,float h,UnityEngine.Events.UnityAction action){
        var box=Rect(id,parent,Corner,Corner,new Vector2(x,-y),new Vector2(w,h));
        var image=box.gameObject.AddComponent<Image>();image.color=Color.clear;
        var button=box.gameObject.AddComponent<Button>();button.targetGraphic=image;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        var colors=button.colors;colors.normalColor=Color.clear;
        colors.highlightedColor=new Color(.5f,.23f,.12f,.055f);
        colors.pressedColor=new Color(.5f,.23f,.12f,.12f);colors.fadeDuration=.08f;
        button.colors=colors;image.color=Color.white;image.canvasRenderer.SetColor(Color.clear);
        button.onClick.AddListener(action);
    }
    void Ornament(string resource,float x,float y,float w,float h,float alpha){
        var tex=Resources.Load<Texture2D>("ApprovedArt/"+resource);
        if(tex==null)return;
        var picture=Brush(leaf,x,-y);Fit(picture,tex,w,h);picture.color=new Color(.55f,.4f,.24f,alpha);
    }
    CanvasGroup parchment;
    float opacity;
    void BuildReader(){
        sheet=Rect("Memory manuscript",null,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
        parchment=sheet.gameObject.AddComponent<CanvasGroup>();
        var canvas=sheet.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting=true;canvas.sortingOrder=32750;
        sheet.gameObject.AddComponent<GraphicRaycaster>();
        var block=sheet.gameObject.AddComponent<Image>();block.color=new Color(.945f,.899f,.789f);
        var ground=Rect("Paper",sheet,Vector2.zero,Vector2.zero,new Vector2(-32,-32),Vector2.zero);
        ground.anchorMax=Vector2.one;ground.offsetMax=new Vector2(32,32);
        var grain=ground.gameObject.AddComponent<RawImage>();grain.texture=PaperSprite.texture;
        grain.uvRect=new Rect(.055f,.055f,.89f,.89f);grain.raycastTarget=false;grain.color=new Color(1,1,1,.46f);
        leaf=Rect("Journey",sheet,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(1400,810));
        var rule=new Color(.4f,.26f,.14f,.32f);
        Ornament("ambient_tree_left",1330,525,198,515,.16f);
        Ornament("ambient_tree_mid_left",1220,636,146,285,.13f);
        Ornament("ambient_cloud",1110,156,240,68,.18f);
        Ornament("ambient_cloud_v2",565,246,185,62,.13f);
        Stroke(leaf,new Vector2(24,-109),new Vector2(1352,2),rule);
        Stroke(leaf,new Vector2(405,-145),new Vector2(2,554),rule);
        Stroke(leaf,new Vector2(24,-728),new Vector2(1352,2),rule);
        var seal=Rect("Seal",leaf,Corner,Corner,new Vector2(34,-25),new Vector2(45,61));
        Plate(seal,Accent);
        var stamp=BookText(seal,"Seal letter",0,0,45,61,24,TextAnchor.MiddleCenter);
        stamp.text="G";stamp.color=Paper;
        bookTitle=BookText(leaf,"Title",105,14,620,82,41);
        back=BookText(leaf,"Back",1090,22,265,66,24,TextAnchor.MiddleRight);back.color=Accent;
        ActionArea(leaf,"Close",1080,20,295,72,CloseBook);
        for(int j=0;j<Order.Length;j++){
            int i=Order[j];float y=143+j*79;
            numbers[i]=BookText(leaf,"Number",48,y,64,68,20);
            numbers[i].text=(j+1).ToString("00");
            entries[i]=BookText(leaf,"Entry",130,y,233,68,27);
            strokes[i]=Stroke(leaf,new Vector2(24,-y-12),new Vector2(5,44),Accent);
            ActionArea(leaf,"Read "+i,22,y,348,68,()=>SelectPage(i));
        }
        const TextAnchor mid=TextAnchor.MiddleCenter;
        location=BookText(leaf,"Chapter",480,142,764,55,23,mid);location.color=Accent;
        specimen=Brush(leaf,862,-369);
        meaning=BookText(leaf,"Sign name",460,531,804,76,46,mid);
        recollection=BookText(leaf,"Recollection",472,605,780,92,25,mid);
        progress=BookText(leaf,"Progress",40,743,358,56,21);progress.color=Muted;
        hint=BookText(leaf,"Guide",405,743,770,56,20,mid);hint.color=Muted;
        folio=BookText(leaf,"Folio",1190,743,165,56,22,TextAnchor.MiddleRight);folio.color=Accent;
    }

    void SelectPage(int i){
        selected=i;entered=Time.unscaledTime;
        bool zh=lastLanguage=DongbaLanguage.Chinese;
        var words=zh?Chinese:English;
        int count=0;
        foreach(int id in Order){
            bool known=(Mask&(1<<id))!=0;
            if(known)count++;
            entries[id].text=known?words[id]:(zh?Clues:CluesEn)[id];
            strokes[id].enabled=id==i;
            entries[id].color=id==i?Accent:known?Ink:new Color(.4f,.32f,.23f,.56f);
            numbers[id].color=id==i?Accent:Muted;
        }
        bool found=(Mask&(1<<i))!=0;
        bookTitle.text=zh?"山林行记":"Forest journal";
        back.text=zh?"返回游戏   Esc":"Back to game   Esc";
        progress.text=zh?$"已收录   {count} / 7":$"Recorded   {count} / 7";
        folio.text=(System.Array.IndexOf(Order,i)+1).ToString("00")+"   /   07";
        hint.text=zh?"点击目录或按左右键翻页":"Choose an entry or use the arrow keys";
        location.text=(zh?Places:PlacesEn)[i];
        meaning.text=found?words[i]:(zh?"未落墨":"Unwritten");
        recollection.text=found?(zh?Recalled:RecalledEn)[i]:(zh?"这一页还空着。旅途中，有些动作会在这里留下字迹。":"This page is blank. Your actions on the journey leave signs here.");
        specimen.enabled=found;
        if(found)Fit(specimen,Glyph(i),468,262);
        meaning.color=i>=5 && found?Accent:Ink;
        if(!found){meaning.rectTransform.anchoredPosition=new Vector2(460,-325);recollection.rectTransform.anchoredPosition=new Vector2(472,-411);}
        else{meaning.rectTransform.anchoredPosition=new Vector2(460,-531);recollection.rectTransform.anchoredPosition=new Vector2(472,-605);}
        AnimatePage();
    }
    void AnimatePage(){
        leaf.localScale=Vector3.one*Mathf.Min(Screen.width/1440f,Screen.height/844f);
        float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-entered)/.24f);
        var c=selected>=5?Accent:Ink;c.a=t;specimen.color=c;
        specimen.rectTransform.anchoredPosition=new Vector2(862,-369-10*(1-t));
    }
    void OpenBook(){
        if(pendingSign>=0 || Reading || Presenting || DongbaInterface.GameplayBlocked || DialogueAdvanceInput.GameplayInputBlocked)return;
        if(dirty)Save();
        if(sheet==null)BuildReader();
        sheet.gameObject.SetActive(true);
        parchment.blocksRaycasts=true;
        parchment.alpha=opacity=0;
        reader=this;open=true;age=10;pageFrame=Time.frameCount;
        previousScale=Time.timeScale;Time.timeScale=0;
        if(selected<0){
            selected=Order[0];
            foreach(int id in Order)if((Mask&(1<<id))!=0)selected=id;
        }
        SelectPage(selected);
    }
    void CloseBook(){
        if(reader!=this)return;
        reader=null;open=false;lastTick=Time.frameCount;
        Time.timeScale=previousScale;
        if(parchment!=null)parchment.blocksRaycasts=false;
    }
    void OnDisable(){CloseBook();if(sheet!=null)sheet.gameObject.SetActive(false);}
    void Update(){
        if(sheet!=null && sheet.gameObject.activeSelf){
            opacity=Mathf.MoveTowards(opacity,open?1:0,Time.unscaledDeltaTime*(open?5:8));
            parchment.alpha=Mathf.SmoothStep(0,1,opacity);
            if(!open && opacity<=0)sheet.gameObject.SetActive(false);
        }
        if(!open || reader!=this || Time.frameCount==pageFrame)return;
        var kb=Keyboard.current;
        if(kb!=null){
            if(kb.escapeKey.wasPressedThisFrame||kb.gKey.wasPressedThisFrame||kb.mKey.wasPressedThisFrame){CloseBook();return;}
            int delta=kb.leftArrowKey.wasPressedThisFrame||kb.upArrowKey.wasPressedThisFrame?-1:
                kb.rightArrowKey.wasPressedThisFrame||kb.downArrowKey.wasPressedThisFrame?1:0;
            if(delta!=0)SelectPage(Order[(System.Array.IndexOf(Order,selected)+delta+7)%7]);
        }
        if(lastLanguage!=DongbaLanguage.Chinese)SelectPage(selected);
        AnimatePage();
    }
}
}
