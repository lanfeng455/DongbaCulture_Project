using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace DongbaPrototype {public partial class ObliqueForest {
    readonly Dictionary<Renderer,bool> reelHiddenRenderers=new();
    int reelHiddenPlantCount=-1,reelHiddenAnimalCount=-1;
    Button storySkipButton;Text storySkipLabel;DongbaSceneSkipButton storySkipStyle;float skipConfirmUntil,skipHold;bool skipBReleased=true;
    public bool CanSkipSegment=>StoryModeEnabled&&enabled&&!XRPuzzleActive&&(!HomewardReelActive||ManualStoryDialogueActive||HomewardBankActive)&&(fatherIntroActive||ManualStoryDialogueActive||HomewardBankActive||NarrativeInputLocked||RestorationArrivalLocked||journeyStage==JourneyStage.BoarPass||journeyStage==JourneyStage.Invitation||journeyStage==JourneyStage.ReturnForKnife||journeyStage==JourneyStage.Captured||journeyStage==JourneyStage.WaitingAtHearth||journeyStage==JourneyStage.Realization)&&(reelPortalHost==null||!reelPortalHost.IsBusy);
    public void SkipCurrentSegment(){
        if(!CanSkipSegment)return;
        xrHelpOpen=false;skipHold=skipConfirmUntil=0;
        // A return-reel click belongs only to the current speech. Never run the
        // following arrival chapter in this loop, even if a callback changes phase.
        if(HomewardReelActive){
            if(HomewardBankActive){SkipHomewardBank();return;}
            for(int step=0;step<512&&ManualStoryDialogueActive;step++)AdvanceManualStoryDialogue();
            RefreshForestSubtitles();return;
        }
        // Run authored dialogue callbacks/events; never reset the world or award progress.
        for(int step=0;step<512&&CanSkipSegment;step++){
            if(fatherIntroActive){openingSurveyAge=OpeningSurveySeconds;AdvanceFatherIntro();continue;}
            if(ManualStoryDialogueActive){AdvanceManualStoryDialogue();continue;}
            if(GraphRunning){UpdateForestDialogueGraph(30);continue;}
            if(narrativeBeat!=NarrativeBeat.None&&narrativeBeat!=NarrativeBeat.AwaitWildlife){UpdateNarrativeBeat(30);continue;}
            if(journeyStage==JourneyStage.BoarPass){storyBoar.root.gameObject.SetActive(true);storyBoar.root.position=BoarClearing;storyBoar.art.localPosition=Vector3.zero;boarPassMoving=boarPassComplete=true;journeyStage=JourneyStage.Invitation;}
            if(journeyStage==JourneyStage.Invitation){BeginManualStoryDialogue(HuntInvitationLines,()=>journeyStage=JourneyStage.Boar);continue;}
            if(journeyStage==JourneyStage.ReturnForKnife){
                if(!shuConfrontationStarted){fatherJumpAge=-1;storyFatherRoot.position=knifeDropPoint+Vector3.left*.6f;EnsureStoryShu();shuConfrontationStarted=true;BeginNarrativeConfrontation();continue;}
                if(!shuConfrontationFinished)break;
                if(droppedKnife!=null)droppedKnife.gameObject.SetActive(false);if(storyShu!=null)storyShu.gameObject.SetActive(false);storyFatherRoot.gameObject.SetActive(false);
                journeyStage=JourneyStage.Captured;storyOpeningState=StoryOpeningState.Captured;
                if(!captureEventSent){captureEventSent=true;FatherCaptured?.Invoke();}
            }
            if(journeyStage==JourneyStage.Captured)BeginHearthWaiting();
            if(journeyStage==JourneyStage.WaitingAtHearth){waitingAge=HearthHalfDaySeconds*6;UpdateAfterCaptureStory(0);continue;}
            if(journeyStage==JourneyStage.RestorationArrival){UpdateRestorationEnding(10);continue;}
            break;
        }
        nightAmount=storyCurtain=0;Shader.SetGlobalFloat("_DongbaMRNight",0);
        if(storyNightShade!=null)storyNightShade.color=Color.clear;if(storyCurtainImage!=null)storyCurtainImage.color=Color.clear;
        if(storyTimeSymbols!=null)storyTimeSymbols.SetActive(false);if(afterCaptureCaption!=null)afterCaptureCaption.gameObject.SetActive(false);
        FollowPlayerCamera(100);RefreshForestSubtitles();
    }
    void UpdateStorySkip(){
        if(forestCanvas==null)return;
        if(storySkipButton==null){
            var rect=UIBlock("PICO Skip story",forestCanvas.transform,new Vector2(1,1),new Vector2(1,1),new Vector2(-26,-88),new Vector2(330,52));
            var paper=rect.gameObject.AddComponent<Image>();storySkipButton=rect.gameObject.AddComponent<Button>();storySkipButton.targetGraphic=paper;
            storySkipLabel=UILabel("Skip story label",rect,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(318,48),20,"");storySkipStyle=DongbaSceneSkipButton.Attach(storySkipButton,storySkipLabel);
            storySkipButton.onClick.AddListener(()=>{if(Time.unscaledTime<skipConfirmUntil)SkipCurrentSegment();else skipConfirmUntil=Time.unscaledTime+4;});
        }
        bool show=CanSkipSegment&&(!XRTrackingControlsCamera||XRExperienceReady);
        storySkipButton.gameObject.SetActive(show);if(!show)return;
        if(XRTrackingControlsCamera){
            var rect=(RectTransform)storySkipButton.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(1,0);rect.anchoredPosition=new Vector2(-24,8);rect.sizeDelta=new Vector2(440,60);
            XRReadingText(storySkipLabel,26);storySkipStyle.SetMaterial(xrHudInk);
            storySkipLabel.text=N("Hold B to skip","长按 B 跳过");
        }else {
            var rect=(RectTransform)storySkipButton.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;rect.anchoredPosition=new Vector2(-26,HomewardReelActive?-185:-88);rect.sizeDelta=new Vector2(330,52);
            storySkipLabel.fontSize=20;storySkipStyle.SetMaterial(null);
            storySkipLabel.text=Time.unscaledTime<skipConfirmUntil?N("Click again to confirm","再次点击确认"):N("Skip scene","跳过剧情");
        }
        storySkipStyle.SetPresentation(!XRTrackingControlsCamera&&Time.unscaledTime<skipConfirmUntil,XRTrackingControlsCamera,skipHold/1.3f);
    }
    void ReadStorySkipHold(bool held,bool ready){
        if(!ready||!CanSkipSegment){skipHold=0;skipBReleased=!held;return;}
        if(!held){skipHold=0;skipBReleased=true;return;}
        if(!skipBReleased)return;
        skipHold+=Time.unscaledDeltaTime;
        if(skipHold>=1.3f){skipBReleased=false;SkipCurrentSegment();}
    }
    void RestoreReelEnvironment(){
        foreach(var item in reelHiddenRenderers)if(item.Key!=null)item.Key.forceRenderingOff=item.Value;
        reelHiddenRenderers.Clear();
        reelHiddenPlantCount=reelHiddenAnimalCount=-1;
    }
    void UpdateReelEnvironment(){
        bool hide=ReelPresentationVisible&&journeyReelGroup!=null&&journeyReelGroup.alpha>=.999f;
        if(!hide){if(reelHiddenRenderers.Count>0)RestoreReelEnvironment();return;}
        if(reelHiddenRenderers.Count==0||plants.Count!=reelHiddenPlantCount||animals.Count!=reelHiddenAnimalCount){
            foreach(var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
                if(renderer.gameObject.scene!=gameObject.scene||renderer.transform.IsChildOf(player)||renderer.GetComponentInParent<Canvas>()!=null)continue;
                if(HomewardReelActive&&storyFatherRoot!=null&&renderer.transform.IsChildOf(storyFatherRoot))continue;
                if(!reelHiddenRenderers.ContainsKey(renderer)){
                    bool original=retreatHiddenRenderers.TryGetValue(renderer,out bool saved)?saved:renderer.forceRenderingOff;
                    reelHiddenRenderers[renderer]=original;
                }
            }
            reelHiddenPlantCount=plants.Count;reelHiddenAnimalCount=animals.Count;
        }
        foreach(var item in reelHiddenRenderers)if(item.Key!=null)item.Key.forceRenderingOff=true;
    }
}}
