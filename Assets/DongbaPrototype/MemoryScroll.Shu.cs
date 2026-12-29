using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Ivan.Scroll;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
public sealed partial class MemoryScroll {
    public bool Presenting {get; private set;}
    public bool HasSigns => Mask!=0;
    RectTransform scrollCanvas;
    bool offered;
    void ReadOfferingInput(){
        var kb=Keyboard.current;
        if(!offered && kb!=null && !DongbaInterface.GameplayBlocked && !DialogueAdvanceInput.GameplayInputBlocked &&
           (kb.gKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) offered=true;
    }


    // Called inside the authored sequence's movement lock, after both physical gifts.
    public static async Awaitable ShowToShu(StorySequencePlayer sequence) {
        if(MRPuzzleInput.Active || CurrentSceneSkip.Executing) return;
        foreach(var root in sequence.gameObject.scene.GetRootGameObjects()) {
            if(!root.TryGetComponent<MemoryScroll>(out var scroll) || scroll.record==null || !scroll.HasSigns) continue;
            await scroll.Present(sequence);
            return;
        }
    }

    internal static string Testimony(int mask,bool reply,bool zh){
        int loss=mask&96;
        if(!reply){
            if(loss==96)return zh?"署：你砍倒的树，猎走的兽，也都记下了？":"Shu: The trees you felled, the animals you hunted… did you write those down too?";
            if(loss==32)return zh?"署：树倒下的时候，你可听见了什么？":"Shu: What did you hear when the tree fell?";
            if(loss==64)return zh?"署：你把猎物带回家。它的家呢？":"Shu: You took your prey home. What of its home?";
            return zh?"署：这一路遇见的生灵，你还记得吗？":"Shu: Do you remember whom you met on the way here?";
        }
        if(loss==96)return zh?"高勒趣：记下了。那时我只想着，家里还缺多少。":"Gaolequ: I did. All I thought about then was what we needed at home.";
        if(loss==32)return zh?"高勒趣：斧头的响声。后来才发觉，鸟不叫了。":"Gaolequ: My axe. Only later did I notice the birds had gone quiet.";
        if(loss==64)return zh?"高勒趣：我只想着自家的火塘，没想过还有谁在等它。":"Gaolequ: I thought of our hearth. I never wondered who waited for it.";
        if((mask&1)!=0)return zh?"高勒趣：记得。那两条蛇缠在一起，我亲手把它们解开了。":"Gaolequ: Yes. Those two snakes were tangled together. I freed them with my own hands.";
        if((mask&2)!=0)return zh?"高勒趣：记得。白狐说，白归高处，黑归低处。":"Gaolequ: The fox told me, white above, black below.";
        if((mask&4)!=0)return zh?"高勒趣：记得。黑熊和白猪都等着带吃的回家。":"Gaolequ: The bear and the boar both needed food to take home.";
        if((mask&8)!=0)return zh?"高勒趣：记得。我给松鼠拾松子，它帮我请来了神鸟。":"Gaolequ: I gathered nuts for the squirrel. It called the sacred bird for me.";
        if((mask&16)!=0)return zh?"高勒趣：记得。神鸟借我一双眼，我才看清了路。":"Gaolequ: The sacred bird lent me its eyes. Only then could I see the path.";
        return zh?"高勒趣：记得。这一路，我也受过它们的照应。":"Gaolequ: Yes. They looked after me on the way here.";
    }

    async Awaitable Present(StorySequencePlayer sequence) {
        Presenting=true;
        offered=false;
        CloseBook();
        tab.gameObject.SetActive(false);
        int mask=Mask;
        int focus=mask&96;
        if(focus==0)focus=mask&-mask;
        int count=focus==96?2:1;
        const float width=920;
        var anchor=new Vector2(.5f,0);
        var page=Rect("Witnesses before Shu",scrollCanvas,anchor,anchor,new Vector2(0,84),new Vector2(width,98));
        var fade=page.gameObject.AddComponent<CanvasGroup>();
        var paper=Plate(page,Paper,true);
        var press=page.gameObject.AddComponent<Button>();
        press.targetGraphic=paper;
        press.navigation=new Navigation{mode=Navigation.Mode.None};
        bool tapped=false;
        press.onClick.AddListener(()=>{
            if(DongbaInterface.GameplayBlocked)return;
            if(offered)tapped=true;
            else offered=true;
        });
        var line=Label("Shu",page,"",new Vector2(16,-10),new Vector2(width-32,68),23);
        line.alignment=TextAnchor.MiddleCenter;
        Serif(line);
        line.color=Accent;
        EdgeShadow(paper,.1f);
        Stroke(page,new Vector2(20,-15),new Vector2(4,62),Accent);
        var signs=Rect("Ink beside the testimony",page,Corner,Corner,new Vector2(32,0),new Vector2(90*count,114));
        var signsFade=signs.gameObject.AddComponent<CanvasGroup>();
        signsFade.alpha=0;
        int index=0;
        foreach(int i in Order){
            if((focus&(1<<i))==0)continue;
            var glyph=Brush(signs,45+90*index++, -58);
            glyph.color=i>=5?Accent:Ink;
            Fit(glyph,Glyph(i),80,69);
        }
        Stroke(signs,new Vector2(count*90+14,-22),new Vector2(1,72),new Color(.39f,.21f,.09f,.4f));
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
                        page.sizeDelta=new Vector2(width,98+20*t);
                        signsFade.alpha=t;
                        float left=70+count*90;
                        line.rectTransform.anchoredPosition=new Vector2(left,-8);
                        line.rectTransform.sizeDelta=new Vector2(width-left-30,100);
                        line.alignment=TextAnchor.MiddleLeft;
                        bool reply=age>=3.8f;
                        line.color=reply?Ink:Accent;
                        line.text=Testimony(mask,reply,zh);
                        if(age>=7.8f) break;
                        bool advance=tapped || (kb!=null && kb.gKey.wasPressedThisFrame);
                        tapped=false;
                        if(age>1.6f && advance){if(reply)break;age=3.8f;}
                    }
                }
                await Awaitable.NextFrameAsync();
            }
            if(this!=null && sequence!=null && offered) {
                var forest=FindFirstObjectByType<ObliqueForest>(FindObjectsInactive.Include);
                if(forest!=null) forest.ShownToShu=mask&31;
            }
        } finally {
            if(page!=null) Destroy(page.gameObject);
            Presenting=false;
        }
    }
}
}
