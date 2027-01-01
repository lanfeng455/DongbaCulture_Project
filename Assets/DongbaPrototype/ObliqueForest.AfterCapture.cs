using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongbaPrototype {
public partial class ObliqueForest {
    [Header("After-capture story")]
    [Range(1.5f,5f)] public float HearthHalfDaySeconds=2.4f;
    [Tooltip("Optional teammate rescue scene, included in Build Settings. Empty uses the playable scroll staging area.")]
    public string RescueScrollScene="";
    public event Action RescueScrollEntered;
    float afterCaptureAge,waitingAge,realizationAge,scrollFadeAge,nightAmount,storyCurtain;
    int waitingBeat=-1,waitingBeatsShown;
    bool scrollEntered,scrollRelocated;
    Image storyNightShade,storyCurtainImage,storySunImage,storyMoonImage,storyCaptionPaper,storySkyRod;
    GameObject storyTimeSymbols,scrollWorld;
    RectTransform xrDayNightSlot;
    Text afterCaptureCaption;
    GameObject eastPaperContinuation;
    float eastPaperProgress;
    SpriteRenderer[] retreatSprites;float[] retreatSpriteAlpha;
    Graphic[] retreatGraphics;float[] retreatGraphicAlpha;
    LineRenderer[] retreatLines;Color[] retreatLineStart,retreatLineEnd;
    MeshRenderer retreatRiverMesh;Color retreatRiverColor;
    readonly System.Collections.Generic.Dictionary<Renderer,bool> retreatHiddenRenderers=new();
    int retreatPlantCount=-1,retreatAnimalCount=-1;
    bool retreatApplied;
    const float EastFadeStart=18f,EastFadeEnd=29.5f,EastTransitionX=44;
    static readonly Vector3 ScrollArrival=new Vector3(96,0,70);
    bool AfterCaptureLocked { get { return StoryModeEnabled&&(journeyStage==JourneyStage.Captured||journeyStage==JourneyStage.WaitingAtHearth||journeyStage==JourneyStage.Realization||journeyStage==JourneyStage.ScrollTransition); } }
    bool InScrollWorld { get { return scrollRelocated&&(journeyStage==JourneyStage.ScrollTransition||journeyStage==JourneyStage.ScrollWalk); } }
    bool AfterCapturePeaceful { get { return HomewardReelActive||AfterCaptureLocked||InScrollWorld; } }

    Image StoryOverlay(string name,Transform parent,Color color){
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=false;return image;
    }
    void EnsureAfterCapturePresentation(){
        if(storyNightShade!=null||forestCanvas==null)return;
        storyNightShade=StoryOverlay("Story night / smooth cool dimming",forestCanvas.transform,Color.clear);storyNightShade.transform.SetAsFirstSibling();
        storyTimeSymbols=new GameObject("Dictionary day and night glyphs",typeof(RectTransform));storyTimeSymbols.transform.SetParent(forestCanvas.transform,false);
        var symbols=(RectTransform)storyTimeSymbols.transform;symbols.anchorMin=symbols.anchorMax=new Vector2(.72f,1);symbols.pivot=new Vector2(.5f,1);symbols.anchoredPosition=new Vector2(0,140);symbols.sizeDelta=new Vector2(130,100);
        var rod=UIBlock("Stage suspension rod / ordinary prop, not a Dongba stroke",symbols,new Vector2(.5f,1),new Vector2(.5f,0),new Vector2(0,-20),new Vector2(3,400));storySkyRod=rod.gameObject.AddComponent<Image>();storySkyRod.color=new Color(.208f,.153f,.094f,.92f);storySkyRod.raycastTarget=false;
        storySunImage=StoryOverlay("Sun / PDF77 printed5",symbols,Color.white);storySunImage.sprite=Get("story_sun");storySunImage.preserveAspect=true;
        storyMoonImage=StoryOverlay("Moon / PDF82 printed10",symbols,Color.white);storyMoonImage.sprite=Get("story_moon");storyMoonImage.preserveAspect=true;
        afterCaptureCaption=UILabel("After-capture story caption",forestCanvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,48),new Vector2(944,88),24,"");afterCaptureCaption.alignment=TextAnchor.MiddleCenter;
        var backing=UIBlock("Story caption paper",forestCanvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,28),new Vector2(1000,128));storyCaptionPaper=QuietPaper(backing,.98f);backing.SetSiblingIndex(afterCaptureCaption.transform.GetSiblingIndex());
        storyCurtainImage=StoryOverlay("Story cut / blackout",forestCanvas.transform,Color.clear);
        storyTimeSymbols.SetActive(false);afterCaptureCaption.gameObject.SetActive(false);
        if(XRTrackingControlsCamera)EnsureXRDayNightSlot();
    }
    void EnsureXRDayNightSlot(){
        if(xrDayNightSlot!=null||storyTimeSymbols==null)return;
        xrDayNightSlot=UIBlock("PICO hanging day-night slot",forestCanvas.transform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-30),new Vector2(180,270));
        xrDayNightSlot.gameObject.AddComponent<RectMask2D>();
        var symbol=(RectTransform)storyTimeSymbols.transform;symbol.SetParent(xrDayNightSlot,false);
        symbol.anchorMin=symbol.anchorMax=new Vector2(.5f,1);symbol.pivot=new Vector2(.5f,1);symbol.sizeDelta=new Vector2(110,95);
    }
    void UpdateXRDayNight(){
        EnsureXRDayNightSlot();
        if(xrDayNightSlot==null)return;
        bool waiting=journeyStage==JourneyStage.WaitingAtHearth;
        xrDayNightSlot.gameObject.SetActive(waiting);storyTimeSymbols.SetActive(waiting);
        // Only the tabletop lighting changes; the real room and text stay readable.
        Shader.SetGlobalFloat("_DongbaMRNight",nightAmount);
    }
    void ResetAfterCapture(){
        RestoreJourneyInk();RestoreRetreatHiddenRenderers();retreatSprites=null;retreatGraphics=null;retreatLines=null;retreatRiverMesh=null;eastPaperProgress=0;if(eastPaperContinuation!=null)eastPaperContinuation.SetActive(false);
        afterCaptureAge=waitingAge=realizationAge=scrollFadeAge=nightAmount=storyCurtain=0;waitingBeat=-1;waitingBeatsShown=0;Shader.SetGlobalFloat("_DongbaMRNight",0);scrollEntered=scrollRelocated=false;
        if(storyNightShade!=null)storyNightShade.color=Color.clear;if(storyCurtainImage!=null)storyCurtainImage.color=Color.clear;
        if(storyCaptionPaper!=null)storyCaptionPaper.gameObject.SetActive(false);if(storyTimeSymbols!=null)storyTimeSymbols.SetActive(false);if(scrollWorld!=null)scrollWorld.SetActive(false);
        if(afterCaptureCaption!=null)afterCaptureCaption.gameObject.SetActive(false);
        if(playerImage!=null)playerImage.enabled=true;
    }
    void BeginHearthWaiting(){
        PrepareJourneyDestination();
        journeyStage=JourneyStage.WaitingAtHearth;waitingAge=0;waitingBeat=-1;waitingBeatsShown=0;
        player.position=ForestSpawn;lastDryPosition=Feet;heading=Vector3.right;facing=1;jumpAge=attackAge=-1;axe.gameObject.SetActive(false);body.localPosition=Vector3.zero;
        foreach(var animal in animals)animal.angry=false;
        playerImage.enabled=true;FollowPlayerCamera(100);
    }
    void UpdateAfterCapturePose(){
        if(storyCaptionPaper!=null)storyCaptionPaper.gameObject.SetActive(afterCaptureCaption.gameObject.activeSelf);
        playerImage.enabled=true;
        ApplyJourneyInk();
    }
    bool UpdateAfterCaptureStory(float dt){
        if(journeyStage!=JourneyStage.Captured&&journeyStage!=JourneyStage.WaitingAtHearth&&journeyStage!=JourneyStage.Realization&&journeyStage!=JourneyStage.EastJourney&&journeyStage!=JourneyStage.ScrollTransition&&journeyStage!=JourneyStage.ScrollWalk)return false;
        EnsureAfterCapturePresentation();
        if(journeyStage==JourneyStage.Captured){
            afterCaptureAge+=dt;storyCurtain=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1.5f,afterCaptureAge));
            if(afterCaptureAge>=1.6f)BeginHearthWaiting();
        }else if(journeyStage==JourneyStage.WaitingAtHearth){
            waitingAge+=dt;storyCurtain=1-Mathf.SmoothStep(0,1,waitingAge/.7f);
            int beat=Mathf.Min(5,Mathf.FloorToInt(waitingAge/HearthHalfDaySeconds));
            if(beat!=waitingBeat){waitingBeat=beat;waitingBeatsShown++;}
            bool night=(beat&1)==1;
            float daylightPhase=Mathf.Repeat(waitingAge,HearthHalfDaySeconds)/HearthHalfDaySeconds;
            float previousLight=beat==0?0:night?0:1;
            // Let the prop finish its descent (.28) and settle before it changes the light.
            nightAmount=Mathf.Lerp(previousLight,night?1:0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,.68f,daylightPhase)));
            storyTimeSymbols.SetActive(true);storySunImage.gameObject.SetActive(!night);storyMoonImage.gameObject.SetActive(night);
            storySunImage.color=storyMoonImage.color=new Color(1,1,1,.92f);
            float dropY;
            if(daylightPhase<.28f){float t=Mathf.Clamp01(daylightPhase/.28f)-1;const float spring=1.25f;float ease=1+(spring+1)*t*t*t+spring*t*t;dropY=Mathf.LerpUnclamped(140,-140,ease);}
            else if(daylightPhase<.72f)dropY=-140;
            else dropY=Mathf.Lerp(-140,140,Mathf.SmoothStep(0,1,(daylightPhase-.72f)/.28f));
            ((RectTransform)storyTimeSymbols.transform).anchoredPosition=new Vector2(0,dropY);
            storySkyRod.rectTransform.anchoredPosition=new Vector2(night?3.2f:-.2f,night?-4.8f:-21.2f);
            afterCaptureCaption.gameObject.SetActive(true);afterCaptureCaption.text=WaitingNarration;
            if(waitingAge>=HearthHalfDaySeconds*6){journeyStage=JourneyStage.Realization;realizationAge=0;storyTimeSymbols.SetActive(false);BeginRealizationDialogue();}
        }else if(journeyStage==JourneyStage.Realization){
            realizationAge+=dt;nightAmount=Mathf.MoveTowards(nightAmount,0,dt/1.1f);storyCurtain=0;
            afterCaptureCaption.text=RealizationLines[0].Substring("Gaolequ: ".Length)+"\n"+RealizationLines[1].Substring("Gaolequ: ".Length);

        }else if(journeyStage==JourneyStage.EastJourney){
            nightAmount=Mathf.MoveTowards(nightAmount,0,dt);storyCurtain=0;
            eastPaperProgress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(EastFadeStart,EastFadeEnd,Feet.x));
            if(eastPaperProgress<=0){RestoreRetreatHiddenRenderers();retreatSprites=null;retreatGraphics=null;retreatLines=null;retreatRiverMesh=null;}
            // The source reel and its reviewed portal now control the handoff.
        }else if(journeyStage==JourneyStage.ScrollTransition){
            storyCurtain=0; // ReelPortalHost owns the cross-scene paper fade.
        }
        storyNightShade.color=new Color(.10f,.16f,.27f,nightAmount*.56f);storyCurtainImage.color=new Color(.045f,.035f,.025f,storyCurtain);storyCurtainImage.transform.SetAsLastSibling();
        return true;
    }
    // Continue the same paper tile past the map edge, without an entrance prop or doorway.
    void EnsureEastPaperContinuation(){
        if(eastPaperContinuation==null){var source=GameObject.Find("Stationary paper ground");eastPaperContinuation=Instantiate(source,new Vector3(92,0,0),source.transform.rotation);eastPaperContinuation.name="Eastward paper continuation / no glyphs";}
        eastPaperContinuation.SetActive(!XRTrackingControlsCamera);
    }
    void RestoreRetreatHiddenRenderers(){
        foreach(var item in retreatHiddenRenderers)if(item.Key!=null)item.Key.forceRenderingOff=item.Value;
        retreatHiddenRenderers.Clear();
    }
    void CacheRetreatInk(){
        var all=FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        var selected=new System.Collections.Generic.List<SpriteRenderer>();foreach(var image in all)if(image.gameObject.scene==gameObject.scene&&!image.transform.IsChildOf(player))selected.Add(image);
        retreatSprites=selected.ToArray();retreatSpriteAlpha=new float[retreatSprites.Length];
        var graphics=forestCanvas.GetComponentsInChildren<Graphic>(true);var selectedUI=new System.Collections.Generic.List<Graphic>();
        foreach(var graphic in graphics){
            if(graphic==storyCurtainImage||graphic==storyNightShade)continue;
            // Keep the unified top-left objective bookmark crisp across the forest-to-scroll transition.
            if(uiObjectivePanel!=null&&(graphic.gameObject==uiObjectivePanel||graphic.transform.IsChildOf(uiObjectivePanel.transform)))continue;
            // Persistent desktop controls own their fade as groups. Never bake a
            // transition frame into the individual ink colours of inactive children.
            if(!XRTrackingControlsCamera && (graphic.transform.IsChildOf(promptPanel.transform)
                ||graphic.transform.IsChildOf(uiHelpShortcut.transform)
                ||(openingTab!=null&&graphic.transform.IsChildOf(openingTab))))continue;
            selectedUI.Add(graphic);
        }
        retreatGraphics=selectedUI.ToArray();retreatGraphicAlpha=new float[retreatGraphics.Length];
        retreatLines=System.Array.FindAll(FindObjectsByType<LineRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None),line=>line.gameObject.scene==gameObject.scene);retreatLineStart=new Color[retreatLines.Length];retreatLineEnd=new Color[retreatLines.Length];
        var riverObj=GameObject.Find("Stationary river wash / full map");
        retreatRiverMesh=riverObj!=null?riverObj.GetComponent<MeshRenderer>():null;
        retreatPlantCount=plants.Count;retreatAnimalCount=animals.Count;
    }
    // Undo only our last-frame multiplier before gameplay updates its own colors, preventing cumulative fading.
    void RestoreJourneyInk(){
        if(!retreatApplied)return;
        for(int i=0;i<retreatSprites.Length;i++)if(retreatSprites[i]!=null){var color=retreatSprites[i].color;color.a=retreatSpriteAlpha[i];retreatSprites[i].color=color;}
        for(int i=0;i<retreatGraphics.Length;i++)if(retreatGraphics[i]!=null){var color=retreatGraphics[i].color;color.a=retreatGraphicAlpha[i];retreatGraphics[i].color=color;}
        for(int i=0;i<retreatLines.Length;i++)if(retreatLines[i]!=null){retreatLines[i].startColor=retreatLineStart[i];retreatLines[i].endColor=retreatLineEnd[i];}
        if(retreatRiverMesh!=null&&retreatRiverMesh.sharedMaterial!=null)retreatRiverMesh.sharedMaterial.color=retreatRiverColor;
        retreatApplied=false;
    }
    void ApplyJourneyInk(){
        RestoreJourneyInk(); // Also balance a second presentation pass without an intervening Update.
        if(!StoryModeEnabled||InScrollWorld||(journeyStage!=JourneyStage.EastJourney&&journeyStage!=JourneyStage.ScrollTransition)||eastPaperProgress<=0){
            if(retreatHiddenRenderers.Count>0)RestoreRetreatHiddenRenderers();
            return;
        }
        // Recache if any plants/animals were added since the first east-fade frame.
        if(retreatSprites==null||plants.Count!=retreatPlantCount||animals.Count!=retreatAnimalCount)CacheRetreatInk();
        float visible=1-eastPaperProgress;
        for(int i=0;i<retreatSprites.Length;i++)if(retreatSprites[i]!=null){var color=retreatSprites[i].color;retreatSpriteAlpha[i]=color.a;color.a*=visible;retreatSprites[i].color=color;}
        for(int i=0;i<retreatGraphics.Length;i++)if(retreatGraphics[i]!=null){var color=retreatGraphics[i].color;retreatGraphicAlpha[i]=color.a;color.a*=visible;retreatGraphics[i].color=color;}
        for(int i=0;i<retreatLines.Length;i++)if(retreatLines[i]!=null){retreatLineStart[i]=retreatLines[i].startColor;retreatLineEnd[i]=retreatLines[i].endColor;var a=retreatLineStart[i];var z=retreatLineEnd[i];a.a*=visible;z.a*=visible;retreatLines[i].startColor=a;retreatLines[i].endColor=z;}
        if(retreatRiverMesh!=null&&retreatRiverMesh.sharedMaterial!=null){retreatRiverColor=retreatRiverMesh.sharedMaterial.color;var rc=retreatRiverColor;rc.a*=visible;retreatRiverMesh.sharedMaterial.color=rc;}
        // Once forest ink has fully faded (before the scroll starts at x=30), explicitly hide all
        // forest world renderers (trees, leaves, ground rings, river wash, animals) while keeping
        // the blank warm paper ground and player intact so zero trees can linger into the scroll.
        if(eastPaperProgress>=.999f){
            if(retreatHiddenRenderers.Count==0){
                foreach(var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                    if(r.gameObject.scene!=gameObject.scene||r.transform.IsChildOf(player)||r.GetComponentInParent<Canvas>()!=null)continue;
                    if(r.gameObject.name=="Stationary paper ground"||(eastPaperContinuation!=null&&r.gameObject==eastPaperContinuation))continue;
                    retreatHiddenRenderers[r]=r.forceRenderingOff;
                }
            }
            foreach(var item in retreatHiddenRenderers)if(item.Key!=null)item.Key.forceRenderingOff=true;
        }else if(retreatHiddenRenderers.Count>0){
            RestoreRetreatHiddenRenderers();
        }
        retreatApplied=true;
    }
    void EnsureScrollWorld(){
        if(scrollWorld!=null){scrollWorld.SetActive(true);return;}scrollWorld=new GameObject("Playable rescue scroll staging area / puzzle scene integration pending");
        var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Scroll paper ground";ground.transform.SetParent(scrollWorld.transform);ground.transform.position=new Vector3(108,-.015f,70);ground.transform.localScale=new Vector3(6,1,3);var material=new Material(groundMaterial);material.SetFloat("_Decline",0);ground.GetComponent<Renderer>().sharedMaterial=material;ground.GetComponent<Renderer>().sortingOrder=-10000;
        for(int i=0;i<6;i++){var tree=Billboard("Existing dictionary tree on scroll",scrollWorld.transform,dictionarySprites["plant_"+(i%3).ToString("00")],2.8f+(i%2)*.3f);tree.position=new Vector3(99+i*4.5f,0,70+(i%2==0?5:-5));tree.GetComponent<SpriteRenderer>().sortingOrder=DepthOrder(tree.position.z);}
    }
    string AfterCaptureObjective(){
        if(journeyStage==JourneyStage.Captured||journeyStage==JourneyStage.WaitingAtHearth)return "STORY  Waiting for Father — three days and three nights";
        if(journeyStage==JourneyStage.Realization)return "STORY  Father has not returned";
        if(journeyStage==JourneyStage.EastJourney)return "STORY  Go east through the woods to find Father";
        if(journeyStage==JourneyStage.ScrollTransition)return "STORY  Entering the scroll";
        if(journeyStage==JourneyStage.ScrollWalk)return "STORY  Rescue journey — continue east within the scroll";
        return "";
    }
}
}
