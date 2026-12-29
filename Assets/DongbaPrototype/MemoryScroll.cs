using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
// Collection belongs to the player, independent of the selected story checkpoint.
public sealed partial class MemoryScroll : MonoBehaviour {
    public enum Sign { Separate, Hear, Divide, Pick, See }
    static readonly int[] Chapter = {1,2,3,5,5};
    // Original dictionary crops. Suffix is the PDF page, not a new translation.
    static readonly string[] Art = {"01-277","02-190","03-329","04-194","06-189"};
    static readonly string[] Chinese = {"分离","听见","刀分物","拾","见"};
    static readonly string[] English = {"Part","Hear","Cut apart","Pick up","See"};
    [Serializable] sealed class Record { public int mask; }
    const string Slot = "memories";
    Record record;
    bool open, dirty, first;
    float age = 10, fold, retry;
    int current;
    RectTransform tab, sheet, trace;
    Text heading, caption;
    readonly Text[] names = new Text[5];
    readonly RawImage[] marks = new RawImage[5];
    readonly Texture2D[] ink = new Texture2D[5];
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
        foreach (var t in ink) if (t!=null) Destroy(t);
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

    public RectTransform Build(Transform parent) {
        scrollCanvas=(RectTransform)parent;
        record=DongbaLocalSave.Load<Record>(Slot)??new Record();
        tab=Rect("Memory scroll",parent,Corner,Corner,new Vector2(32,-181),new Vector2(246,48));
        var paper=Plate(tab,Paper,true);
        var button=tab.gameObject.AddComponent<Button>();
        button.targetGraphic=paper;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        button.onClick.AddListener(Toggle);
        Stroke(tab,new Vector2(12,-9),new Vector2(4,30),Accent);
        heading=Label("Open memories",tab,"",new Vector2(23,0),new Vector2(219,48),19);
        heading.alignment=TextAnchor.MiddleLeft;
        heading.color=Accent;

        sheet=Rect("Collected signs",tab,Corner,Corner,new Vector2(0,-47),new Vector2(494,166));
        Plate(sheet,Paper);
        destination=Label("Destination",sheet,"",new Vector2(12,-119),new Vector2(470,32),17);
        destination.alignment=TextAnchor.MiddleCenter;
        destination.color=Accent;
        sheetFade=sheet.gameObject.AddComponent<CanvasGroup>();
        for(int i=0;i<5;i++) {
            float x=55+i*96;
            marks[i]=Brush(sheet,x,-50);
            names[i]=Label("Meaning",sheet,"",new Vector2(x-47,-85),new Vector2(94,32),18);
            names[i].alignment=TextAnchor.MiddleCenter;
            if(i>0) Stroke(sheet,new Vector2(x-48,-20),new Vector2(1,90),new Color(.4f,.25f,.12f,.23f));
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
        if (!visible) return;
        float dt=Time.unscaledDeltaTime;
        if (dirty && (retry-=dt)<=0) Save();
        if (Keyboard.current!=null && Keyboard.current.gKey.wasPressedThisFrame &&
            !DialogueAdvanceInput.GameplayInputBlocked && !DialogueAdvanceInput.DialogueActive) Toggle();
        bool zh=DongbaLanguage.Chinese;
        var words=zh?Chinese:English;
        destination.text=offered?(zh?"署已看过经卷。带着它回家。":"Shu has seen the scroll. Carry it home."):
            (zh?"山路上留下的字，到了第五座山，展开给署看。":"On the fifth hill, show Shu what happened along the way.");
        int count=0;
        for(int i=0;i<5;i++) {
            bool known=(record.mask&(1<<i))!=0;
            if (known) count++;
            if (known && marks[i].texture==null) Fit(marks[i],Glyph(i),75,61);
            marks[i].enabled=known;
            names[i].text=known?words[i]:"·";
            names[i].color=known?Ink:Muted;
        }
        string title=dirty?(zh?"未保存 · 重试":"Retry save"):(zh?"记忆经卷":"Memories");
        heading.text=$"G    {title}   {count}/5   {(open?"−":"+")}";
        fold=Mathf.MoveTowards(fold,open?1:0,dt*6);
        sheet.gameObject.SetActive(fold>0);
        sheetFade.alpha=fold;
        sheet.anchoredPosition=new Vector2(0,-30-17*fold);
        age+=dt;
        bool active=age<(first?2.15f:.48f);
        trace.gameObject.SetActive(active);
        if (!active) return;
        float fade=first?Mathf.SmoothStep(0,1,(age-1.58f)/.57f):age/.48f;
        float reveal=first?Mathf.SmoothStep(0,1,age/.52f):1;
        traceFade.alpha=(1-fade)*Mathf.Clamp01(age*12);
        trace.anchoredPosition=Vector2.Lerp(new Vector2(Mathf.Lerp(350,590,fold),-65),new Vector2(125,-24),fade);
        trace.localScale=Vector3.one*(first?1-.74f*fade:.55f);
        var glyph=Glyph(current);
        Fit(underprint,glyph,128,79);
        underprint.color=new Color(Accent.r,Accent.g,Accent.b,.23f*(1-reveal));
        Fit(writing,glyph,128,79);
        writing.color=Color.Lerp(Accent,Ink,reveal);
        var size=writing.rectTransform.sizeDelta;
        writing.uvRect=new Rect(0,0,reveal,1);
        writing.rectTransform.sizeDelta=new Vector2(size.x*reveal,size.y);
        writing.rectTransform.anchoredPosition=new Vector2(88-size.x*(1-reveal)*.5f,-55);
        caption.text=words[current];
    }
}
}
