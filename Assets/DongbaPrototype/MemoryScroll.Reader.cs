using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
public sealed partial class MemoryScroll {
    static MemoryScroll reader;
    internal static int ListeningSign=>reader && reader.listening?reader.selected:-1;
    bool listening;
    RectTransform listenButton;
    Text listenLabel;
    Image listenPaper;
    RawImage listenGlyph;
    Texture2D instrument;
    void ToggleListening(){
        if(reader!=this || selected<0)return;
        listening=!listening;
        RefreshListening();
    }
    void RefreshListening(){
        listenButton.gameObject.SetActive(selected>=0);
        bool zh=DongbaLanguage.Chinese;
        listenLabel.text=listening?(zh?"回到此刻":"Stop"):(zh?"听听那时的山林":"Listen");
        listenGlyph.color=listenLabel.color=listening?Paper:Accent;
        listenPaper.color=listening?Accent:new Color(.87f,.78f,.61f,.48f);
    }
    internal static bool Reading=>reader!=null;
    static readonly string[] Places={"第一山 · 双蛇","第二山 · 白狐","第三山 · 熊与白猪","第四山 · 松鼠","第四山 · 神鸟","入林 · 父子","入林 · 父子"};
    static readonly string[] PlacesEn={"Hill I   /   The snakes","Hill II   /   The fox","Hill III   /   Bear and boar","Hill IV   /   The squirrel","Hill IV   /   The sacred bird","Into the forest   /   Father and son","Into the forest   /   Father and son"};
    static readonly string[] Recalled={
        "两条蛇缠得紧紧的。我把它们解开了，又把它们各自送回了洞。",
        "白狐看见双蛇归洞了。白归高处，黑归低处，是爹教我的。",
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
    static RectTransform ActionArea(Transform parent,string id,float x,float y,float w,float h,UnityEngine.Events.UnityAction action){
        var box=Rect(id,parent,Corner,Corner,new Vector2(x,-y),new Vector2(w,h));
        var image=box.gameObject.AddComponent<Image>();image.color=Color.clear;
        var button=box.gameObject.AddComponent<Button>();button.targetGraphic=image;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        var colors=button.colors;colors.normalColor=Color.clear;
        colors.highlightedColor=new Color(.5f,.23f,.12f,.055f);
        colors.pressedColor=new Color(.5f,.23f,.12f,.12f);colors.fadeDuration=.08f;
        button.colors=colors;image.color=Color.white;image.canvasRenderer.SetColor(Color.clear);
        button.onClick.AddListener(action);
        return box;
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
        listenButton=ActionArea(leaf,"Listen",749,23,292,64,ToggleListening);
        listenPaper=Plate(Rect("Slip",listenButton,Corner,Corner,Vector2.zero,new Vector2(292,64)),Paper);
        // Gourd mouth organ, dictionary PDF p.291 / print p.219.
        listenGlyph=Brush(listenButton,49,-32);
        instrument=ReadInk(Resources.Load<TextAsset>("MemoryGlyphs/sheng-291"),out _,false);
        Fit(listenGlyph,instrument,72,49);
        listenLabel=BookText(listenButton,"Listen label",83,0,191,64,24,TextAnchor.MiddleCenter);
        listenLabel.raycastTarget=false;
        for(int j=0;j<Order.Length;j++){
            int i=Order[j];float y=143+j*79;
            numbers[i]=BookText(leaf,"Number",48,y,64,68,20);
            numbers[i].text=(j+1).ToString("00");
            entries[i]=BookText(leaf,"Entry",130,y,233,68,27);
            strokes[i]=Stroke(leaf,new Vector2(24,-y-12),new Vector2(5,44),Accent);
            buttons[i]=ActionArea(leaf,"Read "+i,22,y,348,68,()=>SelectPage(i));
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

    readonly RectTransform[] buttons=new RectTransform[7];
    readonly Texture2D[] pageInk=new Texture2D[7];
    Texture2D PageGlyph(int i){
        if(pageInk[i]!=null)return pageInk[i];
        if(i<5)return pageInk[i]=LoadInk(i,out _,true);
        var source=Glyph(i);
        if(!source || !source.isReadable)return source;
        return pageInk[i]=EnlargeInk(source.GetPixels32(),source.width,source.height);
    }

    // Reconstruct a continuous contour from the scan coverage, only for the large reader view.
    static Texture2D EnlargeInk(Color32[] pixels,int w,int h){
        const int scale=6;
        var smooth=new float[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float sum=0;
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                int k=Mathf.Clamp(y+dy,0,h-1)*w+Mathf.Clamp(x+dx,0,w-1);
                sum+=pixels[k].a*(dx==0?3:1)*(dy==0?3:1);
            }
            smooth[y*w+x]=sum/(25*255);
        }
        int width=w*scale,height=h*scale;
        var result=new Color32[width*height];
        for(int y=0;y<height;y++){
            float v=Mathf.Clamp((y+.5f)/scale-.5f,0,h-1);
            int row=(int)v*w,next=Mathf.Min(row+w,(h-1)*w);
            for(int x=0;x<width;x++){
                float u=Mathf.Clamp((x+.5f)/scale-.5f,0,w-1);
                int l=(int)u,r=Mathf.Min(l+1,w-1);
                float a=Mathf.LerpUnclamped(smooth[row+l],smooth[row+r],u-l);
                float b=Mathf.LerpUnclamped(smooth[next+l],smooth[next+r],u-l);
                float coverage=Mathf.LerpUnclamped(a,b,v-(int)v);
                float alpha=Mathf.SmoothStep(0,1,(coverage-.26f)/.38f);
                result[y*width+x]=new Color32(255,255,255,(byte)(alpha*255));
            }
        }
        var tex=new Texture2D(width,height,TextureFormat.RGBA32,true);
        tex.wrapMode=TextureWrapMode.Clamp;
        tex.SetPixels32(result);
        tex.Apply(true,true);
        return tex;
    }

    void SelectPage(int i){
        int mask=Mask;
        if(i<0 || (mask&(1<<i))==0){
            i=-1;
            foreach(int id in Order)if((mask&(1<<id))!=0)i=id;
        }
        if(i!=selected)listening=false;
        selected=i;entered=Time.unscaledTime;
        RefreshListening();
        bool zh=lastLanguage=DongbaLanguage.Chinese;
        var words=zh?Chinese:English;
        int count=0;
        foreach(int id in Order){
            bool known=(mask&(1<<id))!=0;
            foreach(var item in new[]{buttons[id],numbers[id].rectTransform,entries[id].rectTransform,strokes[id].rectTransform}){
                item.gameObject.SetActive(known);
                if(known)item.anchoredPosition=new Vector2(item.anchoredPosition.x,-143-count*79-(item==strokes[id].rectTransform?12:0));
            }
            if(!known)continue;
            numbers[id].text=(++count).ToString("00");
            entries[id].text=words[id];
            strokes[id].enabled=id==i;
            entries[id].color=id==i?Accent:Ink;
            numbers[id].color=id==i?Accent:Muted;
        }
        bool found=i>=0;
        bookTitle.text=zh?"山林行记":"Forest journal";
        back.text=zh?"返回游戏   Esc":"Back to game   Esc";
        progress.text=zh?$"已收录   {count} 字":$"Recorded   {count}";
        folio.text=count>1?numbers[i].text+"   /   "+count.ToString("00"):"";
        hint.text=count<2?"":zh?"点击目录或按左右键翻页":"Choose an entry or use the arrow keys";
        location.text=found?(zh?Places:PlacesEn)[i]:"";
        meaning.text=found?words[i]:(zh?"尚无记录":"No entries yet");
        recollection.text=found?(zh?Recalled:RecalledEn)[i]:(zh?"走过的路，会留在这里。":"Your journey will be recorded here.");
        specimen.enabled=found;
        if(found)Fit(specimen,PageGlyph(i),402,232);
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
        if(!tabEnabled || pendingSign>=0 || Reading || Presenting || DongbaInterface.GameplayBlocked || DialogueAdvanceInput.GameplayInputBlocked)return;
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
        listening=false;reader=null;open=false;lastTick=Time.frameCount;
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
            if(delta!=0 && selected>=0){
                int j=System.Array.IndexOf(Order,selected);
                for(int k=1;k<Order.Length;k++){
                    int id=Order[(j+delta*k+Order.Length)%Order.Length];
                    if((Mask&(1<<id))!=0){SelectPage(id);break;}
                }
            }
        }
        if(lastLanguage!=DongbaLanguage.Chinese)SelectPage(selected);
        AnimatePage();
    }
}
}
