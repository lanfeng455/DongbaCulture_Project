using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Ivan.Scroll;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
public sealed partial class MemoryScroll {
    static readonly string[] WitnessZh={"解开双蛇","听白狐说话","分板栗","拾松子","看清山路"};
    static readonly string[] WitnessEn={"Free the snakes","Hear the fox","Share the nut","Gather nuts","See the path"};
    public bool Presenting {get; private set;}
    public bool HasSigns => (record.mask&31)!=0;
    RectTransform scrollCanvas;
    bool offered;
    void ReadOfferingInput(){
        var kb=Keyboard.current;
        if(!offered && kb!=null && !DongbaInterface.GameplayBlocked && !DialogueAdvanceInput.GameplayInputBlocked &&
           (kb.gKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) offered=true;
    }
    Text destination;

    // Called inside the authored sequence's movement lock, after both physical gifts.
    public static async Awaitable ShowToShu(StorySequencePlayer sequence) {
        if(MRPuzzleInput.Active || CurrentSceneSkip.Executing) return;
        foreach(var root in sequence.gameObject.scene.GetRootGameObjects()) {
            if(!root.TryGetComponent<MemoryScroll>(out var scroll) || scroll.record==null || !scroll.HasSigns) continue;
            await scroll.Present(sequence);
            return;
        }
    }

    async Awaitable Present(StorySequencePlayer sequence) {
        Presenting=true;
        offered=false;
        open=false;
        tab.gameObject.SetActive(false);
        int mask=record.mask&31, count=0;
        for(int i=0;i<5;i++) if((mask&(1<<i))!=0) count++;
        float width=Mathf.Max(520,156*count+72);
        var anchor=new Vector2(.5f,0);
        var page=Rect("Witnesses before Shu",scrollCanvas,anchor,anchor,new Vector2(0,84),new Vector2(width,98));
        var fade=page.gameObject.AddComponent<CanvasGroup>();
        var paper=Plate(page,Paper,true);
        var press=page.gameObject.AddComponent<Button>();
        press.targetGraphic=paper;
        press.navigation=new Navigation{mode=Navigation.Mode.None};
        press.onClick.AddListener(()=>{if(!DongbaInterface.GameplayBlocked)offered=true;});
        var line=Label("Shu",page,"",new Vector2(16,-10),new Vector2(width-32,68),23);
        line.alignment=TextAnchor.MiddleCenter;
        line.color=Accent;
        Stroke(page,new Vector2(20,-15),new Vector2(4,62),Accent);
        var signs=new CanvasGroup[5];
        var labels=new Text[5];
        int index=0;
        for(int i=0;i<5;i++) {
            if((mask&(1<<i))==0)continue;
            float x=width*.5f+(index++-(count-1)*.5f)*156;
            var cell=Rect("Witness "+i,page,Corner,Corner,new Vector2(x-78,-79),new Vector2(156,124));
            signs[i]=cell.gameObject.AddComponent<CanvasGroup>();
            signs[i].alpha=0;
            Fit(Brush(cell,78,-43),Glyph(i),107,74);
            labels[i]=Label("Deed",cell,"",new Vector2(0,-85),new Vector2(156,35),18);
            labels[i].alignment=TextAnchor.MiddleCenter;
        }
        float age=0;
        try {
            while(this!=null && sequence!=null && sequence.isActiveAndEnabled && isActiveAndEnabled) {
                if(CurrentSceneSkip.Executing || MRPuzzleInput.Active) break;
                bool paused=DongbaInterface.GameplayBlocked;
                fade.alpha=paused?0:1;
                fade.blocksRaycasts=!paused;
                if(!paused) {
                    bool zh=DongbaLanguage.Chinese;
                    var kb=Keyboard.current;
                    if(!offered) {
                        line.text=zh?"白石和金粮已献上\n点击或按 G，向署展开经卷":"The stone and grain lie before Shu.\nTap here or press G to unroll the scroll";
                    } else {
                        age+=Time.unscaledDeltaTime;
                        float t=Mathf.SmoothStep(0,1,age/.34f);
                        page.sizeDelta=new Vector2(width,98+122*t);
                        line.text=zh?"署：你在山里做的事，都记在这里了？":"Shu: Is this the story of your journey?";
                        index=0;
                        for(int i=0;i<5;i++) if(signs[i]!=null) {
                            labels[i].text=zh?WitnessZh[i]:WitnessEn[i];
                            signs[i].alpha=Mathf.SmoothStep(0,1,(age-.28f-index++*.19f)/.32f);
                        }
                        if(age>=2.55f+count*.19f) break;
                        if(age>1.2f && kb!=null && kb.gKey.wasPressedThisFrame) break;
                    }
                }
                await Awaitable.NextFrameAsync();
            }
            if(this!=null && sequence!=null && offered) {
                var forest=FindFirstObjectByType<ObliqueForest>(FindObjectsInactive.Include);
                if(forest!=null) forest.ShownToShu=mask;
            }
        } finally {
            if(page!=null) Destroy(page.gameObject);
            Presenting=false;
        }
    }
}
}
