using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
// Collection belongs to the player, independent of the selected story checkpoint.
public sealed partial class MemoryScroll : MonoBehaviour {
    public enum Sign { Separate, Hear, Divide, Pick, See, Fell, Hunt }
    // Keep the original five save bits unchanged.
    static readonly int[] Order={5,6,0,1,2,3,4};
    public int Mask => (record?.mask??0)&127;
    public void RecordOpening(bool animal){Collect((int)(animal?Sign.Hunt:Sign.Fell));}
    static readonly int[] Chapter = {1,2,3,5,5};
    // Original dictionary crops. Suffix is the PDF page, not a new translation.
    static readonly string[] Art = {"01-277","02-190","03-329","04-194","06-189"};
    static readonly string[] Chinese = {"分离","听见","刀分物","拾","见","砍林","狩猎"};
    static readonly string[] English = {"Part","Hear","Cut apart","Pick up","See","Fell","Hunt"};
    [Serializable] sealed class Record { public int mask; }
    const string Slot = "memories";
    Record record;
    bool open, dirty, first;
    float age = 10, fold, retry;
    int current;
    RectTransform tab, sheet, trace;
    Text heading, caption;
    int lastTick=-1;
    internal bool IsOpen=>open && sheet.gameObject.activeInHierarchy;
    readonly RawImage[] small=new RawImage[7];
    readonly Image[] rests=new Image[7];
    readonly Text[] names = new Text[7];
    readonly RawImage[] marks = new RawImage[7];
    readonly Texture2D[] ink = new Texture2D[7];
    RawImage writing, underprint;
    CanvasGroup sheetFade, traceFade;
    static readonly Vector2 Corner = new Vector2(0,1);

    public static void Mark(Component sender, Sign sign) {
        var scene = sender.gameObject.scene;
        if (scene.name != DongbaStorySave.Scenes[Chapter[(int)sign]]) return;
        foreach (var root in scene.GetRootGameObjects()) {
            if (!root.TryGetComponent<MemoryScroll>(out var scroll)) continue;
            scroll.Collect((int)sign);
            return;
        }
    }

    void Collect(int i) {
        if(i>=5 && (record.mask&(1<<i))!=0)return;
        current=i;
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
    Texture2D Glyph(int i) {
        return ink[i]!=null?ink[i]:ink[i]=LoadInk(i);
    }
    internal static Texture2D LoadInk(int i) {
        if(i>=5)return Resources.Load<Texture2D>("ApprovedArt/"+(i==5?"cut_forest_glyph":"hunt_glyph"));
        var data=Resources.Load<TextAsset>("MemoryGlyphs/"+Art[i]);
        if (data==null) { Debug.LogError("Missing memory glyph "+Art[i]); return null; }
        var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
        t.LoadImage(data.bytes);
        var pixels=t.GetPixels32();
        for (int j=0;j<pixels.Length;j++) {
            var p=pixels[j];
            pixels[j]=new Color32(255,255,255,(byte)((255-p.r)*p.a/255));
        }
        t.SetPixels32(pixels);
        t.wrapMode=TextureWrapMode.Clamp;
        t.Apply(false,true);
        return t;
    }
    void OnDestroy() {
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
        if(!dirty)record=DongbaLocalSave.Load<Record>(Slot)??new Record();
        open=false;age=10;fold=0;
        tab.gameObject.SetActive(false);
    }
    public RectTransform Build(Transform parent) {
        scrollCanvas=(RectTransform)parent;
        record=DongbaLocalSave.Load<Record>(Slot)??new Record();
        tab=Rect("Memory scroll",parent,Corner,Corner,new Vector2(32,-181),new Vector2(436,51));
        var paper=Plate(tab,Paper,true);
        var button=tab.gameObject.AddComponent<Button>();
        button.targetGraphic=paper;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        button.onClick.AddListener(Toggle);
        EdgeShadow(paper,.08f);
        var seal=Rect("Seal",tab,Corner,Corner,new Vector2(12,-8),new Vector2(35,35));
        Plate(seal,Accent);
        var key=Label("Key",seal,"G",Vector2.zero,new Vector2(35,35),19);
        key.alignment=TextAnchor.MiddleCenter;
        key.color=Color.white;
        heading=Label("Open memories",tab,"",new Vector2(55,0),new Vector2(106,51),20);
        heading.alignment=TextAnchor.MiddleLeft;
        Serif(heading);heading.color=Ink;

        sheet=Rect("Collected signs",tab,Corner,Corner,new Vector2(0,-50),new Vector2(612,170));
        EdgeShadow(Plate(sheet,Paper),.12f);
        Stroke(sheet,new Vector2(24,-113),new Vector2(564,1),new Color(.4f,.25f,.12f,.28f));
        destination=Label("Destination",sheet,"",new Vector2(12,-119),new Vector2(588,32),17);
        destination.alignment=TextAnchor.MiddleCenter;
        destination.color=Accent;
        sheetFade=sheet.gameObject.AddComponent<CanvasGroup>();
        for(int j=0;j<Order.Length;j++) {
            int i=Order[j];
            float x=60+j*82;
            float pos=159+j*41;
            small[i]=Brush(tab,pos,-25);
            rests[i]=Stroke(tab,new Vector2(pos-6,-25),new Vector2(12,3),Muted);
            marks[i]=Brush(sheet,x,-50);
            names[i]=Label("Meaning",sheet,"",new Vector2(x-40,-77),new Vector2(80,32),18);
            names[i].alignment=TextAnchor.MiddleCenter;
            Serif(names[i]);
            if(j==2) Stroke(sheet,new Vector2(x-41,-25),new Vector2(1,76),new Color(.5f,.19f,.08f,.4f));
        }
        trace=Rect("Writing",tab,Corner,new Vector2(.5f,.5f),Vector2.zero,new Vector2(176,144));
        Plate(trace,Paper);
        traceFade=trace.gameObject.AddComponent<CanvasGroup>();
        underprint=Brush(trace,88,-55);
        writing=Brush(trace,88,-55);
        caption=Label("New sign",trace,"",new Vector2(3,-98),new Vector2(170,31),21);
        caption.alignment=TextAnchor.MiddleCenter;
        caption.color=Accent;
        tab.gameObject.SetActive(false);
        return tab;
    }

    void Toggle() {
        open=!open;
        if (dirty) Save();
    }

    public void Tick(bool visible) {
        if(Presenting){ReadOfferingInput();return;}
        tab.gameObject.SetActive(visible);
        if (!visible || lastTick==Time.frameCount) return;
        lastTick=Time.frameCount;
        float dt=Time.unscaledDeltaTime;
        if (dirty && (retry-=dt)<=0) Save();
        if (Keyboard.current!=null && Keyboard.current.gKey.wasPressedThisFrame &&
            !DialogueAdvanceInput.GameplayInputBlocked && !DialogueAdvanceInput.DialogueActive) Toggle();
        bool zh=DongbaLanguage.Chinese;
        var words=zh?Chinese:English;
        destination.text=offered?(zh?"署已看过经卷。带着它回家。":"Shu has seen the scroll. Carry it home."):
            (zh?"从入林那天起，做过的事都留在了纸上。到第五座山，给署看。":"On the fifth hill, show Shu what happened along the way.");

        for(int i=0;i<Order.Length;i++) {
            bool known=(record.mask&(1<<i))!=0;

            if (known && marks[i].texture==null) Fit(marks[i],Glyph(i),75,61);
            marks[i].enabled=known;
            rests[i].enabled=!known;
            small[i].enabled=known;
            small[i].color=i>=5?Accent:Ink;
            if(known && small[i].texture==null)Fit(small[i],Glyph(i),33,28);
            marks[i].color=i>=5?Accent:Ink;
            names[i].text=known?words[i]:"·";
            names[i].color=known?(i>=5?Accent:Ink):Muted;
        }
        string title=dirty?(zh?"重试":"Retry save"):(zh?"经卷":"Scroll");
        heading.text=title;
        fold=Mathf.MoveTowards(fold,open?1:0,dt*6);
        sheet.gameObject.SetActive(fold>0);
        sheetFade.alpha=fold;
        sheet.anchoredPosition=new Vector2(0,-33-17*fold);
        age+=dt;
        bool active=!open && age<(first?2.15f:.48f);
        trace.gameObject.SetActive(active);
        if (!active) return;
        float fade=first?Mathf.SmoothStep(0,1,(age-1.58f)/.57f):age/.48f;
        float reveal=first?Mathf.SmoothStep(0,1,age/.52f):1;
        traceFade.alpha=(1-fade)*Mathf.Clamp01(age*12);
        trace.anchoredPosition=Vector2.Lerp(new Vector2(Mathf.Lerp(528,716,fold),-65),new Vector2(150,-24),fade);
        trace.localScale=Vector3.one*(first?1-.74f*fade:.55f);
        var glyph=Glyph(current);
        Fit(underprint,glyph,128,79);
        underprint.color=new Color(Accent.r,Accent.g,Accent.b,.23f*(1-reveal));
        Fit(writing,glyph,128,79);
        writing.color=Color.Lerp(Accent,current>=5?Accent:Ink,reveal);
        var size=writing.rectTransform.sizeDelta;
        writing.uvRect=new Rect(0,0,reveal,1);
        writing.rectTransform.sizeDelta=new Vector2(size.x*reveal,size.y);
        writing.rectTransform.anchoredPosition=new Vector2(88-size.x*(1-reveal)*.5f,-55);
        caption.text=words[current];
    }
}
}
