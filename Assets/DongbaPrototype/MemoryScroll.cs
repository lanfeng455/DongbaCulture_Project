using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
// Each entrance restores a working journal shared by the forest and its additive scenes.
public sealed partial class MemoryScroll : MonoBehaviour {
    public enum Sign { Separate, Hear, Divide, Pick, See, Fell, Hunt }
    // Keep the original five save bits unchanged.
    static readonly int[] Order={5,6,0,1,2,3,4};
    public int Mask => (record?.mask??0)&127;
    Vector2 source;
    public void RecordOpening(bool animal,Vector3 origin,Camera camera){Collect((int)(animal?Sign.Hunt:Sign.Fell),origin,camera);}
    static readonly int[] Chapter = {1,2,3,5,5};
    // Original dictionary crops. Suffix is the PDF page, not a new translation.
    static readonly string[] Art = {"01-277","02-190","03-329","04-194","06-189"};
    static readonly string[] Chinese = {"分离","听见","刀分物","拾","见","砍林","狩猎"};
    static readonly string[] English = {"Part","Hear","Cut apart","Pick up","See","Fell a tree","Hunt"};
    [Serializable] sealed class Record { public int mask; }
    const string Slot = "memories";
    Record record;
    static Record activeJournal;
    static string activeDirectory;
    static bool exhibition;
    static Record Current => activeJournal!=null && activeDirectory==DongbaLocalSave.DirectoryPath &&
        exhibition==DongbaChapterSettings.Exhibition ? activeJournal : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearJournalSession(){activeJournal=null;activeDirectory=null;}

    internal static int StoredMask => (DongbaLocalSave.Load<Record>(Slot)?.mask??0)&127;
    internal static int JourneyMask => Current?.mask??StoredMask;
    // A safe entrance precedes its own puzzle. Missing signs are never filled in.
    internal static int AtEntrance(int node,int earned){
        if(node<=0)return 0;
        int allowed=96;
        for(int i=0;i<Chapter.Length;i++)if(Chapter[i]<node)allowed|=1<<i;
        return earned & allowed;
    }
    internal static void StartJournal(int mask){
        activeDirectory=DongbaLocalSave.DirectoryPath;
        exhibition=DongbaChapterSettings.Exhibition;
        activeJournal=new Record{mask=mask&127};
    }
    internal static void PersistJournal(){
        if(Current!=null && !exhibition && !DongbaLocalSave.IsVerificationRun)
            DongbaLocalSave.Save(Slot,activeJournal);
    }
    bool open, dirty, first;
    float age = 10, retry;
    int current;
    RectTransform tab, sheet, trace;
    Text heading;
    int lastTick=-1;
    internal bool IsOpen=>open && sheet.gameObject.activeInHierarchy;
    readonly Texture2D[] ink = new Texture2D[7];
    RawImage writing, underprint;
    CanvasGroup traceFade;
    static readonly Vector2 Corner = new Vector2(0,1);

    int pendingSign=-1;
    Image wash;
    Sprite tint;
    internal float LandscapeFade {get; private set;}
    // Lift the ink most where the player and the central glyph overlap.
    static Sprite LandscapeTint(){
        const int n=128;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float dx=((x+.5f)/n-.5f)*1.78f, dy=(y+.5f)/n-.5f;
            float r=Mathf.Sqrt(dx*dx+dy*dy);
            float opacity=Mathf.SmoothStep(1,.49f,(r-.08f)/.37f);
            pixels[y*n+x]=new Color32(255,255,255,(byte)(255*opacity));
        }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new UnityEngine.Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
    }
    const float ChapterPause=.45f, InkRise=.52f, InkHold=.50f, JourneyFlight=.69f;
    void SetWash(float strength){
        LandscapeFade=strength;
        if(strength<=0){
            if(wash)wash.enabled=false;
            return;
        }
        if(!wash){
            var rect=new GameObject("Fading landscape",typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(tab.parent,false);
            rect.SetAsFirstSibling();
            rect.anchorMin=Vector2.zero;
            rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            wash=rect.gameObject.AddComponent<Image>();
            wash.raycastTarget=false;
            wash.sprite=tint=LandscapeTint();
        }
        wash.enabled=true;
        wash.color=new Color(.964f,.925f,.831f,.91f*strength);
    }
    internal static Ivan.Scroll.StorySequencePlayer SquirrelPause { get; private set; }
    internal static async Awaitable SquirrelFarewell(Ivan.Scroll.StorySequencePlayer scene){
        SquirrelPause=scene;
        try{
            while(scene && scene.isActiveAndEnabled && !FinishChapter(scene,Sign.Pick))
                await Awaitable.NextFrameAsync();
            if(scene && scene.isActiveAndEnabled)DongbaStoryBgm.BirdArrives();
        }finally{
            if(SquirrelPause==scene)SquirrelPause=null;
        }
    }
    internal static bool FinishChapter(Component sender,Sign sign){
        var scene=sender.gameObject.scene;
        if(scene.name!=DongbaStorySave.Scenes[Chapter[(int)sign]])return true;
        foreach(var root in scene.GetRootGameObjects()){
            if(!root.TryGetComponent<MemoryScroll>(out var journal))continue;
            if(journal.record==null || journal.IsOpen)return false;
            int id=(int)sign;
            if((journal.Mask&(1<<id))!=0)return true;
            if(MRPuzzleInput.Active){
                journal.record.mask|=1<<id;
                journal.Save();
                return true;
            }
            if(journal.pendingSign<0){
                journal.pendingSign=journal.current=id;
                journal.first=true;
                journal.age=0;
            }
            return false;
        }
        return true;
    }

    void Collect(int i,Vector3 point,Camera camera) {
        if(i>=5 && (record.mask & (1<<i))!=0)return;
        source=camera?(Vector2)camera.WorldToScreenPoint(point):new Vector2(Screen.width*.5f,Screen.height*.5f);

        current=i;selected=i;
        if(i>=5)DongbaStoryBgm.Opening(i);
        first=(record.mask & (1<<i))==0;
        age=0;
        if (!first) return;
        record.mask |= 1<<i;
        Save();
    }

    void Save() {
        if (DongbaLocalSave.IsVerificationRun || DongbaChapterSettings.Exhibition) return;
        dirty=!DongbaLocalSave.Save(Slot,record);
        retry=5;
    }

    // Preserve the scan's soft ink edges but let the game's paper show through.
    readonly RectInt[] inkBounds=new RectInt[7];
    Texture2D Glyph(int i) {
        return ink[i]!=null?ink[i]:ink[i]=LoadInk(i,out inkBounds[i]);
    }
    internal static Texture2D LoadInk(int i) => LoadInk(i,out _);
    static Texture2D LoadInk(int i,out RectInt bounds,bool large=false) {
        bounds=default;
        if(i>=5)return Resources.Load<Texture2D>("ApprovedArt/"+(i==5?"cut_forest_glyph":"hunt_glyph"));
        var data=Resources.Load<TextAsset>("MemoryGlyphs/"+Art[i]);
        if (data==null) { Debug.LogError("Missing memory glyph "+Art[i]); return null; }
        return ReadInk(data,out bounds,large);
    }
    static Texture2D ReadInk(TextAsset data,out RectInt bounds,bool large){
        bounds=default;
        if(!data)return null;
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
        t.LoadImage(data.bytes);
        var pixels=t.GetPixels32();
        int w=t.width,h=t.height,left=w,right=-1,bottom=h,top=-1;
        for (int j=0;j<pixels.Length;j++) {
            var p=pixels[j];
            pixels[j]=new Color32(255,255,255,(byte)((255-p.r)*p.a/255));
            if(pixels[j].a<64)continue;
            int x=j%w,y=j/w;
            left=Mathf.Min(left,x);right=Mathf.Max(right,x);
            bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);
        }
        if(right>=left){
            // Leave two texels around the strokes for antialiased edges.
            left=Mathf.Max(0,left-2); bottom=Mathf.Max(0,bottom-2);
            bounds=new RectInt(left,bottom,Mathf.Min(w,right+3)-left,Mathf.Min(h,top+3)-bottom);
        }else bounds=new RectInt(0,0,w,h);
        if(large){Destroy(t);return EnlargeInk(pixels,w,h);}
        t.SetPixels32(pixels);
        t.wrapMode=TextureWrapMode.Clamp;
        t.Apply(false,true);
        return t;
    }
    void OnDestroy() {
        if(tint){Destroy(tint.texture);Destroy(tint);}
        CloseBook();
        if(instrument)Destroy(instrument);
        if(sheet!=null)Destroy(sheet.gameObject);
        foreach(var page in pageInk)if(page!=null)Destroy(page);
        for(int i=0;i<5;i++)if(ink[i]!=null)Destroy(ink[i]);
    }

    static RawImage Brush(Transform parent,float x,float y) {
        var image=Rect("Ink",parent,Corner,new Vector2(.5f,.5f),new Vector2(x,y),Vector2.one).gameObject.AddComponent<RawImage>();
        image.raycastTarget=false;
        image.color=Ink;
        return image;
    }
    static void Fit(RawImage image,Texture2D t,float w,float h) {
        if (t==null) return;
        image.texture=t;
        image.rectTransform.sizeDelta=new Vector2(t.width,t.height)*Mathf.Min(w/t.width,h/t.height);
    }

    public void ResetOpening(){
        if(Current!=null){record=Current;dirty=false;}
        else if(!dirty)record=DongbaLocalSave.Load<Record>(Slot)??new Record();
        pendingSign=-1;SetWash(0);
        if(traceFade)traceFade.alpha=0;
        CloseBook();selected=-1;age=10;
        tab.gameObject.SetActive(false);
    }
    public RectTransform Build(Transform parent) {
        scrollCanvas=(RectTransform)parent;
        record=Current??DongbaLocalSave.Load<Record>(Slot)??new Record();
        tab=Rect("Memory scroll",parent,Corner,Corner,new Vector2(32,-181),new Vector2(160,51));
        var paper=Plate(tab,Paper,true);
        var button=tab.gameObject.AddComponent<Button>();
        button.targetGraphic=paper;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        button.onClick.AddListener(OpenBook);
        EdgeShadow(paper,.08f);
        var seal=Rect("Seal",tab,Corner,Corner,new Vector2(12,-8),new Vector2(35,35));
        Plate(seal,Accent);
        var key=Label("Key",seal,"G",Vector2.zero,new Vector2(35,35),19);
        key.alignment=TextAnchor.MiddleCenter;
        key.color=Color.white;
        heading=Label("Open memories",tab,"",new Vector2(55,0),new Vector2(106,51),20);
        heading.alignment=TextAnchor.MiddleLeft;
        Serif(heading);heading.color=Ink;

        trace=Rect("Writing",tab,Corner,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
        traceFade=trace.gameObject.AddComponent<CanvasGroup>();
        underprint=Brush(trace,0,0);
        writing=Brush(trace,0,0);
        tab.gameObject.SetActive(false);
        return tab;
    }

    bool tabEnabled;
    public void Tick(bool visible,bool interactive=true) {
        tabEnabled=visible && interactive && !Presenting && !DialogueAdvanceInput.DialogueActive && !DialogueAdvanceInput.GameplayInputBlocked;
        tab.GetComponent<Button>().interactable=tabEnabled && pendingSign<0;
        tab.gameObject.SetActive(visible);
        if(!visible){SetWash(0);return;}
        if(lastTick==Time.frameCount)return;
        lastTick=Time.frameCount;
        float dt=Time.unscaledDeltaTime;
        if (dirty && (retry-=dt)<=0) Save();
        if (tabEnabled && Keyboard.current!=null && Keyboard.current.gKey.wasPressedThisFrame &&
            !DialogueAdvanceInput.GameplayInputBlocked && !DialogueAdvanceInput.DialogueActive) OpenBook();
        bool zh=DongbaLanguage.Chinese;
        string title=dirty?(zh?"重试":"Retry save"):(zh?"行记":"Journal");
        heading.text=title;
        age+=dt;
        bool chapter=pendingSign>=0;
        float pause=ChapterPause;
        float launch=pause+InkRise+InkHold;
        float duration=chapter?launch+JourneyFlight:(first?1.42f:.48f);
        if(chapter){
            float dim=Mathf.SmoothStep(0,1,(age-.16f)/.60f);
            dim*=1-Mathf.SmoothStep(0,1,(age-launch)/JourneyFlight);
            SetWash(dim);
            if(age>=duration){
                selected=pendingSign;
                record.mask|=1<<pendingSign;
                pendingSign=-1;
                Save();
            }
        }else SetWash(0);
        bool active=!open && age<duration;
        trace.gameObject.SetActive(active);
        if (!active) return;
        float fade=chapter?Mathf.SmoothStep(0,1,(age-launch)/JourneyFlight):
            first?Mathf.SmoothStep(0,1,(age-.76f)/.66f):age/.48f;
        float reveal=chapter?1:first?Mathf.SmoothStep(0,1,age/.34f):1;
        float density=chapter?Mathf.SmoothStep(0,1,(age-pause)/InkRise):Mathf.Clamp01(age*12);
        traceFade.alpha=(1-Mathf.SmoothStep(0,1,(fade-.72f)/.28f))*density;
        var canvas=tab.GetComponentInParent<Canvas>();
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        float scale=canvas.scaleFactor;
        var screen=new Vector2(Mathf.Clamp(source.x,112*scale,Screen.width-112*scale),Mathf.Clamp(source.y+142*scale,200*scale,Screen.height-105*scale));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(tab,screen,camera,out var start);
        if(chapter){
            var position=new Vector2(Screen.width*.5f,Screen.height*.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(tab,position,camera,out start);
        }else if(start.x<480 && start.y>-143){
            start.y=-78;
            start.x=Mathf.Max(start.x,205);
        }
        trace.anchoredPosition=Vector2.Lerp(start,new Vector2(29.5f,-25.5f),fade)+Vector2.up*(Mathf.Sin(fade*Mathf.PI)*45);
        float scaleAtRest=chapter?Mathf.Lerp(1.12f,1.6f,density):1f;
        trace.localScale=Vector3.one*(first?Mathf.Lerp(scaleAtRest,.26f,fade):.55f);
        var glyph=Glyph(current);
        Fit(underprint,glyph,128,79);
        underprint.color=new Color(Accent.r,Accent.g,Accent.b,.23f*(1-reveal));
        Fit(writing,glyph,128,79);
        writing.color=Accent;
        var size=writing.rectTransform.sizeDelta;
        writing.uvRect=new Rect(0,0,reveal,1);
        writing.rectTransform.sizeDelta=new Vector2(size.x*reveal,size.y);
        writing.rectTransform.anchoredPosition=new Vector2(-size.x*(1-reveal)*.5f,0);
    }
}
}
