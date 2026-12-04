#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Ivan.Puzzle;

namespace DongbaPrototype { public partial class ObliqueForest {
    // Focused presentation/input verification. Run with the existing
    // --mr-journey-check plus --mr-skip-ui-only; nothing is enabled in a player build.
    IEnumerator VerifyMRSkipUI(Action<bool,string> check,Func<string,IEnumerator> shot) {
        IEnumerator Wait(Func<bool> condition,float seconds=10) {
            float until=Time.realtimeSinceStartup+seconds;
            while(!condition()&&Time.realtimeSinceStartup<until)yield return null;
        }
        bool Fits(Text text) {
            Canvas.ForceUpdateCanvases();
            return text!=null&&text.preferredHeight<=text.rectTransform.rect.height+2;
        }
        void LookAt(RectTransform rect) {cam.transform.LookAt(rect.TransformPoint(rect.rect.center));}

        SetStoryModeEnabled(true);RestartRun();SkipOpeningForVerification();ResetForestSubtitles();
        xrSimStick=Vector2.zero;xrSimA=xrSimTrigger=xrSimX=false;
        MRPuzzleInput.Simulate=false;MRPuzzleInput.TestB=false;MRPuzzleInput.MenuOpen=false;
        cam.transform.position=new Vector3(0,46,-55);cam.transform.LookAt(new Vector3(0,2,0));cam.fieldOfView=63;
        var originalEyeRotation=cam.transform.rotation;
        BeginHearthWaiting();DongbaLanguage.Set(DongbaLocale.Chinese,false);
        yield return new WaitForSecondsRealtime(.35f);UpdateStorySkip();Canvas.ForceUpdateCanvases();
        check(XRTrackingControlsCamera&&XRExperienceReady,"MR skip fixture uses placed spatial forest");
        check(storySkipButton!=null&&storySkipStyle!=null&&storySkipButton.gameObject.activeInHierarchy,"Forest skip has shared button presentation during hearth scene");
        if(storySkipButton==null||storySkipStyle==null)yield break;
        var forestRect=(RectTransform)storySkipButton.transform;
        LookAt(forestRect);yield return null;
        check(forestCanvas.renderMode==RenderMode.WorldSpace&&!forestCanvas.transform.IsChildOf(cam.transform),"Forest skip stays on fixed world-space UI side");
        check(forestRect.sizeDelta==new Vector2(440,60)&&storySkipLabel.text=="长按 B 跳过"&&Fits(storySkipLabel),"Forest MR Chinese label fits unchanged 440x60 hit area");
        check(storySkipButton.targetGraphic is Image&&((Image)storySkipButton.targetGraphic).sprite==DongbaUIStyle.PaperSprite&&storySkipButton.targetGraphic.color.a>.95f,"Forest skip has visible shared paper face");
        yield return shot("01-forest-skip-zh");
        DongbaLanguage.Set(DongbaLocale.English,false);yield return new WaitForSecondsRealtime(.15f);UpdateStorySkip();
        check(storySkipLabel.text=="Hold B to skip"&&Fits(storySkipLabel),"Forest MR English hold label fits without scaling text down");
        yield return shot("02-forest-skip-en");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);ReadStorySkipHold(false,true);
        float totalHeld=0,until=Time.realtimeSinceStartup+3;
        while(skipHold<.65f&&Time.realtimeSinceStartup<until){totalHeld+=Time.unscaledDeltaTime;ReadStorySkipHold(true,true);yield return null;}
        UpdateStorySkip();
        check(journeyStage==JourneyStage.WaitingAtHearth&&CanSkipSegment,"Forest half hold does not advance or skip the hearth scene");
        check(storySkipStyle.HoldProgress>=.45f&&storySkipStyle.HoldProgress<=.65f,"Forest half hold displays roughly half progress ("+storySkipStyle.HoldProgress.ToString("F3")+")");
        yield return shot("03-forest-skip-half-hold");
        until=Time.realtimeSinceStartup+3;
        while(CanSkipSegment&&Time.realtimeSinceStartup<until){totalHeld+=Time.unscaledDeltaTime;ReadStorySkipHold(true,true);yield return null;}
        ReadStorySkipHold(false,true);UpdateStorySkip();
        check(totalHeld>=1.3f&&journeyStage==JourneyStage.EastJourney&&!CanSkipSegment&&Feet.x<JourneyReelStart,"Forest 1.3-second hold skips only current hearth sequence, leaving eastward walking playable");
        check(!xrHelpOpen&&!MRPuzzleInput.MenuOpen,"Forest skip hold does not open controls menu");

        cam.transform.rotation=originalEyeRotation;JumpToDeveloperReel();yield return new WaitForSecondsRealtime(.8f);
        xrSimStick=Vector2.right;yield return Wait(()=>reelPortalHost!=null&&reelPortalHost.InLevel,55);xrSimStick=Vector2.zero;
        check(reelPortalHost!=null&&reelPortalHost.InLevel,"Focused skip test enters native Beat2 through existing reel handoff");
        if(reelPortalHost==null||!reelPortalHost.InLevel)yield break;
        MRPuzzleInput.Simulate=true;MRPuzzleInput.TestB=false;MRPuzzleInput.TestMove=Vector2.zero;
        yield return Wait(()=>reelPortalHost.MRStage!=null&&reelPortalHost.MRStage.Ready&&CurrentSceneSkip.Available,12);
        var nativeSkip=FindFirstObjectByType<CurrentSceneSkip>();
        var nativeButton=nativeSkip!=null?nativeSkip.GetComponentInChildren<Button>(true):null;
        var nativeStyle=nativeButton!=null?nativeButton.GetComponent<DongbaSceneSkipButton>():null;
        var nativeLabel=nativeButton!=null?nativeButton.GetComponentInChildren<Text>(true):null;
        check(CurrentSceneSkip.Available&&nativeButton!=null&&nativeStyle!=null,"Native MR intro exposes same skip button while a sequence is active");
        if(!CurrentSceneSkip.Available||nativeButton==null||nativeStyle==null){MRPuzzleInput.Simulate=false;yield break;}
        // Explicit release arms the existing hold reader; this is not a click or a skip call.
        yield return null;yield return null;
        var nativeRect=(RectTransform)nativeButton.transform;LookAt(nativeRect);DongbaLanguage.Set(DongbaLocale.Chinese,false);
        yield return new WaitForSecondsRealtime(.15f);
        var nativeCanvas=nativeButton.GetComponentInParent<Canvas>();
        check(nativeCanvas.renderMode==RenderMode.WorldSpace&&!nativeCanvas.transform.IsChildOf(cam.transform),"Native skip is spatial and outside the eye hierarchy");
        check(nativeRect.sizeDelta==new Vector2(360,64)&&nativeRect.anchoredPosition.x<=-230&&nativeLabel.text=="长按 B 跳过"&&Fits(nativeLabel),"Native MR skip reserves location-label space and fits Chinese text");
        yield return shot("04-native-skip-zh");
        DongbaLanguage.Set(DongbaLocale.English,false);yield return new WaitForSecondsRealtime(.15f);
        check(nativeLabel.text=="Hold B to skip"&&Fits(nativeLabel),"Native MR English hold label fits unchanged hit rectangle");
        yield return shot("05-native-skip-en");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);
        float savedTimeScale=Time.timeScale;MRPuzzleInput.TestB=true;float pressStart=Time.realtimeSinceStartup;
        yield return new WaitForSecondsRealtime(.6f);
        check(!CurrentSceneSkip.Executing&&CurrentSceneSkip.Available,"Native simulated B half hold does not skip early");
        check(nativeStyle.HoldProgress>=.40f&&nativeStyle.HoldProgress<=.65f,"Native half hold displays progress from the actual B reader ("+nativeStyle.HoldProgress.ToString("F3")+")");
        check(!MRPuzzleInput.MenuOpen,"B remains owned by skip rather than opening the MR help menu");
        yield return shot("06-native-skip-half-hold");
        yield return Wait(()=>CurrentSceneSkip.Executing,3);float elapsed=Time.realtimeSinceStartup-pressStart;
        float actualHold=(float)SecondField(nativeSkip,"hold");check(CurrentSceneSkip.Executing&&actualHold>=1.3f,"Native continuous simulated B reaches the existing 1.3-second threshold (counter "+actualHold.ToString("F3")+"s, wall "+elapsed.ToString("F3")+"s)");
        MRPuzzleInput.TestB=false;yield return Wait(()=>!CurrentSceneSkip.Executing,15);yield return null;
        var puzzle=FindFirstObjectByType<Puzzle1Director>();
        check(!CurrentSceneSkip.Executing&&Mathf.Abs(Time.timeScale-savedTimeScale)<.001f,"Native skip completes and restores prior TimeScale");
        check(reelPortalHost.InLevel&&puzzle!=null&&!puzzle.IsCompleted,"Native skip leaves player in unsolved Beat2, never solves the puzzle or jumps chapters");
        check(!MRPuzzleInput.MenuOpen,"Native skip completion does not leak held B into opening controls");
        MRPuzzleInput.TestB=false;MRPuzzleInput.TestMove=Vector2.zero;MRPuzzleInput.Simulate=false;
    }
}}
#endif
