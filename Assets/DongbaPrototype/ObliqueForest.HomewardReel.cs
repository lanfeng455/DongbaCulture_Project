using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace DongbaPrototype {public partial class ObliqueForest {
    // Temporary authored bridge after Beat6; a future rescue level calls the same hook.
    // Its narration is an adaptation, not a quotation or a claim of implemented rescue gameplay.
    enum HomewardPhase {Intro,Walking,Remembering,Returning,ForestWalk,BankInvitation,BankWalking,BankLooking,BankQuestion,BankSilence,BankNarration}
    HomewardPhase homewardPhase;
    const float HomewardTravel=48f;
    float homewardAge,homewardStartX,homewardStartProgress,homewardProgress;
    bool homewardLossSpoken,homewardPreview;
    Material homewardFatherInk,homewardOriginalFatherInk;
    Vector3 homewardOriginalFatherScale;
    Text homewardGuide;
    public bool HomewardReelActive=>StoryModeEnabled&&journeyStage==JourneyStage.HomewardReel;
    bool HomewardInputLocked=>HomewardReelActive&&(homewardPhase==HomewardPhase.Intro||homewardPhase==HomewardPhase.Remembering||HomewardBankLocked);
    float HomewardProgress=>homewardProgress;
    float HomewardFatherAlpha=>Mathf.SmoothStep(0,1,homewardAge/.9f)*(1-Mathf.SmoothStep(0,1,homewardBankFade));
    float HomewardScrollPosition=>HomewardRevealing?Mathf.Max(0,homewardRevealPage-(forestReelExit.x-Feet.x)*JourneyReelPixelsPerUnit):Mathf.Lerp(homewardStartProgress,0,Mathf.Clamp01((homewardStartX-Feet.x)/HomewardTravel));
    static readonly string[] HomewardRescueLines={
        "Gaolequ brought his father out at last. Together, they turned toward home."
    };
    bool homewardDialogueDeferred;
    bool rescueCutsceneMaskActive;
    float rescueCutscenePlayerAlpha=1,rescueCutsceneFatherAlpha=1;
    public SpriteRenderer HomewardFatherRenderer=>storyFatherImage;
    public Transform HomewardFatherArtTransform=>storyFatherArt;
    public Texture2D ForestPaperTexture=>paper;
    public float ForestPaperDecline=>groundMaterial!=null?groundMaterial.GetFloat("_Decline"):0;
    public void SetRescueCutsceneActorAlphas(bool active,float playerAlpha,float fatherAlpha){
        rescueCutsceneMaskActive=active;
        rescueCutscenePlayerAlpha=Mathf.Clamp01(playerAlpha);
        rescueCutsceneFatherAlpha=Mathf.Clamp01(fatherAlpha);
        if(playerImage!=null)playerImage.color=active?new Color(1,1,1,rescueCutscenePlayerAlpha):Color.white;
        if(storyFatherImage!=null&&HomewardReelActive)storyFatherImage.color=new Color(1,1,1,active?rescueCutsceneFatherAlpha:HomewardFatherAlpha);
    }
    public void BeginHomewardReel(bool preview=false,bool deferDialogue=false){
        if(HomewardReelActive)return;
        if(!StoryModeEnabled)return;
        if(storyFatherRoot==null)CreateStoryFather();
        RestoreJourneyInk();RestoreRetreatHiddenRenderers();ResetForestSubtitles();ResetNarrativePreview();ResetRestorationEnding();
        fatherIntroActive=false;fatherHuntTarget=null;fatherSwingAge=fatherJumpAge=-1;fatherAIFacing=-1;
        storyOpeningState=StoryOpeningState.Off;storyFather.route.Clear();storyFatherKnifeImage.enabled=false;
        homewardOriginalFatherInk=storyFatherImage.sharedMaterial;homewardOriginalFatherScale=storyFatherArt.localScale;
        ResetHomewardBank();homewardAge=homewardProgress=homewardRevealProgress=0;homewardLossSpoken=false;homewardPreview=preview;homewardPhase=HomewardPhase.Intro;homewardDialogueDeferred=deferDialogue;
        if(Feet.x<JourneyReelStart+2)player.position=new Vector3(JourneyReelStart+58,0,0);
        homewardStartX=Feet.x;homewardStartProgress=JourneyReelProgress;
        journeyStage=JourneyStage.HomewardReel;eastPaperProgress=1;nightAmount=storyCurtain=0;
        jumpAge=attackAge=-1;axe.gameObject.SetActive(false);playerImage.forceRenderingOff=false;
        facing=-1;heading=Vector3.left;notice="";noticeTime=0;
        storyFatherRoot.gameObject.SetActive(true);storyFatherImage.color=Color.clear;
        EnsureAfterCapturePresentation();EnsureJourneyReel();EnsureEastPaperContinuation();
        if(storyTimeSymbols!=null)storyTimeSymbols.SetActive(false);
        if(afterCaptureCaption!=null)afterCaptureCaption.gameObject.SetActive(false);
        storyNightShade.color=Color.clear;storyCurtainImage.color=Color.clear;
        if(!deferDialogue)BeginManualStoryDialogue(HomewardRescueLines,()=>homewardPhase=HomewardPhase.Walking);
        if(!preview&&!deferDialogue&&!storySaveLoading)SaveStoryCheckpoint(DongbaStorySave.RestorationNode);
        FollowPlayerCamera(100);
    }
    public void ReturnAfterShu(){
        homewardDialogueDeferred=false;
        CompleteHomewardBank();
        homewardPhase=HomewardPhase.Intro;
        soulPhase=SoulPhase.Summoning;
    }
    public void StartDeferredHomewardDialogue(){
        if(!HomewardReelActive||!homewardDialogueDeferred)return;
        homewardDialogueDeferred=false;
        BeginManualStoryDialogue(HomewardRescueLines,()=>homewardPhase=HomewardPhase.Walking);
    }
    void ResetHomewardReel(){
        ClearSoul();
        RestoreCharacterTurnScales();
        if(homewardOriginalFatherInk!=null&&storyFatherImage!=null){
            storyFatherImage.sharedMaterial=homewardOriginalFatherInk;storyFatherImage.color=Color.white;
            storyFatherArt.localScale=homewardOriginalFatherScale;storyFatherArt.localPosition=Vector3.zero;
            storyFatherImage.forceRenderingOff=false;
        }
        homewardOriginalFatherInk=null;homewardProgress=homewardAge=homewardRevealProgress=0;homewardLossSpoken=homewardPreview=homewardDialogueDeferred=false;rescueCutsceneMaskActive=false;rescueCutscenePlayerAlpha=rescueCutsceneFatherAlpha=1;if(playerImage!=null)playerImage.color=Color.white;ResetHomewardBank();
        if(homewardGuide!=null)homewardGuide.gameObject.SetActive(false);
    }
    bool UpdateHomewardReel(float dt){
        if(!HomewardReelActive)return false;
        homewardAge+=dt;
        if((homewardPhase==HomewardPhase.Walking||homewardPhase==HomewardPhase.BankWalking)&&!ManualStoryDialogueActive){
            homewardProgress=Mathf.Max(homewardProgress,Mathf.Clamp01((homewardStartX-Feet.x)/HomewardTravel));
            if(homewardLossSpoken&&homewardProgress>=.999f)BeginHomewardForestReveal();
        }
        UpdateHomewardForestReturn();
        UpdateHomewardBank(dt);
        storyCurtain=0;storyCurtainImage.color=Color.clear;
        return true;
    }
    void ApplyHomewardPose(){
        if(!HomewardReelActive)return;
        if(HomewardForestVisible){ApplyHomewardBankPose();return;}
        if(soulPhase!=SoulPhase.None||!rescueCutsceneMaskActive&&(homewardLossSpoken||homewardBankFade>=1||HomewardRevealing)){
            if(storyFatherRoot!=null)storyFatherRoot.gameObject.SetActive(false);
        }else{
            storyFatherKnifeImage.enabled=false;storyFatherImage.forceRenderingOff=false;
            if(homewardFatherInk==null){
                homewardFatherInk=new Material(Resources.Load<Shader>("ReelPlayerInk"));
                homewardFatherInk.SetTexture("_PaperTex",paper);homewardFatherInk.SetFloat("_GlyphEnvelope",1);
                var size=storyFatherImage.sprite.bounds.size;homewardFatherInk.SetVector("_GlyphSize",new Vector4(size.x,size.y,0,0));
            }
            homewardFatherInk.SetFloat("_Blend",1);homewardFatherInk.SetFloat("_PaperDecline",groundMaterial.GetFloat("_Decline"));
            storyFatherImage.sharedMaterial=homewardFatherInk;
            storyFatherImage.color=new Color(1,1,1,rescueCutsceneMaskActive?rescueCutsceneFatherAlpha:HomewardFatherAlpha);storyFatherImage.sortingOrder=k_reelActorSortingOrder-1;
            float height=playerImage.sprite.bounds.size.y*Mathf.Abs(body.localScale.y);
            float scale=height*.93f/Mathf.Max(.01f,storyFatherImage.sprite.bounds.size.y);
            storyFatherRoot.position=Feet+Vector3.right*1.5f;
            var right=XRTrackingControlsCamera?Vector3.right:cam.transform.right;
            var up=XRTrackingControlsCamera?Vector3.up:cam.transform.up;
            float fadeEase=Mathf.SmoothStep(0,1,homewardBankFade);
            float bounce=Mathf.Abs(Mathf.Sin(reelStepPhase+.8f))*height*.009f*reelWalkWeight*(1-fadeEase);
            float lag=height*(.90f+.48f*fadeEase);
            storyFatherArt.position=body.position+right*lag+up*bounce;
            storyFatherArt.rotation=(XRTrackingControlsCamera?Quaternion.identity:billboard)*Quaternion.Euler(0,0,Mathf.Sin(reelStepPhase+.8f)*1.1f*reelWalkWeight*(1-fadeEase));
            storyFatherArt.localScale=new Vector3(scale*(facing<0?-1:1),scale,scale);
        }
        if(rescueCutsceneMaskActive&&playerImage!=null)playerImage.color=new Color(1,1,1,rescueCutscenePlayerAlpha);
        if(homewardGuide==null){
            homewardGuide=UILabel("Homeward movement / only while learning",journeyReelRoot,new Vector2(.04f,.96f),new Vector2(0,1),Vector2.zero,new Vector2(580,44),24,"");
            homewardGuide.color=new Color(.96f,.92f,.79f);homewardGuide.raycastTarget=false;
            if(XRTrackingControlsCamera){homewardGuide.gameObject.layer=30;EnsureXRNotes();XRReadingText(homewardGuide,24);}
        }
        homewardGuide.gameObject.SetActive(homewardPhase==HomewardPhase.Walking&&homewardProgress<.08f);
        homewardGuide.text=XRTrackingControlsCamera?N("Left stick left  ·  Return home","左摇杆向左  ·  归家"):N("A / ←  ·  Return home","A / ←  ·  归家");
    }
    IEnumerator PreviewHomewardReel(){yield return new WaitForSeconds(1);PrepareHomewardPreview();}
    void PrepareHomewardPreview(){
        // Only this developer entry stages damage. Normal Beat6 return never resets the forest.
        PrepareRestorationPreview();ResetForestSubtitles();
        // Preview follows the normal first-exit recorder, including a nonzero Z.
        journeyStage=JourneyStage.EastJourney;player.position=new Vector3(35,0,1.25f);RememberForestReelExit();
        player.position=new Vector3(JourneyReelStart+58,0,0);journeyReelNextDestination=JourneyDestinations.Length;
        BeginHomewardReel(true);
    }
}}
