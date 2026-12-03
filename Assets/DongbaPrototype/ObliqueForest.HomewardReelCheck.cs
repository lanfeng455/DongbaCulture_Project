using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongbaPrototype { public partial class ObliqueForest {
    // Opt-in only. Preview creates initial damage; all travel after it uses ordinary input.
    IEnumerator CheckHomewardReel(){
        const string folder="Verification/homeward-reel";
        Directory.CreateDirectory(folder);File.WriteAllText(folder+"/checks.txt","");
        bool passed=true;
        void Check(bool ok,string message){passed&=ok;string line=(ok?"PASS ":"FAIL ")+message;File.AppendAllText(folder+"/checks.txt",line+"\n");Debug.Log("[HomewardCheck] "+line);}
        void Error(string message,string trace,LogType kind){if(kind==LogType.Error||kind==LogType.Exception)Check(false,"Runtime: "+message);}
        Application.logMessageReceived+=Error;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        yield return new WaitForSecondsRealtime(1);
        DongbaLanguage.Set(DongbaLocale.Chinese,false);PrepareHomewardPreview();
        float visibleUntil=Time.realtimeSinceStartup+5;
        while(HomewardFatherAlpha<.95f&&Time.realtimeSinceStartup<visibleUntil)yield return null;
        yield return new WaitForEndOfFrame();
        var stumps=plants.Where(t=>t.tree&&t.health<=0).ToArray();
        int damageBefore=damageCount,careBefore=careCount;float startPage=JourneyReelProgress;
        var fatherGlyph=storyFatherImage.sprite;
        Check(HomewardReelActive&&ManualStoryDialogueActive,"Return begins in authored reunion dialogue");
        Check(damageBefore>0&&stumps.Length>0,"Preview stages real prior damage before the return");
        Check(storyFatherRoot.gameObject.activeInHierarchy&&storyFatherImage.enabled&&!storyFatherImage.forceRenderingOff&&HomewardFatherAlpha>.9f,"Father is actually rendered beside the son / active="+storyFatherRoot.gameObject.activeInHierarchy+" enabled="+storyFatherImage.enabled+" hidden="+storyFatherImage.forceRenderingOff+" alpha="+HomewardFatherAlpha);
        Check(!ForestCareAvailable&&!ForestDamageAvailable&&!storyFatherKnifeImage.enabled,"Return puts away both weapons and forest interactions");
        Check(journeyReelGroup!=null&&journeyReelGroup.alpha>.99f,"Continuous reel covers forest ground");
        Check(hudHealth==null||!hudHealth.transform.parent.gameObject.activeInHierarchy,"No forest health UI over return reel");
        Check(JourneyReelProgress>1000,"Return starts on an existing later part of the reel");
        // Text screenshots are outside recording so synchronous readback cannot create video stalls.
        yield return HomewardScreenShot(folder+"/01-reunion-zh.png");
        DongbaLanguage.Set(DongbaLocale.English,false);yield return new WaitForSecondsRealtime(.25f);
        Check(forestSubtitles!=null&&forestSubtitles.SubtitleText.text.Any(c=>c>='A'&&c<='z'),"English reunion subtitle is visible");
        yield return HomewardScreenShot(folder+"/02-reunion-en.png");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);yield return new WaitForSecondsRealtime(.25f);
        ChapterVideoCapture capture=null;
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--record-homeward")>=0){capture=new GameObject("Homeward real-time recording").AddComponent<ChapterVideoCapture>();capture.Begin(folder+"/film");}
        yield return new WaitForSecondsRealtime(1.4f);
        yield return AdvanceHomewardDialoguePC(1.1f);
        Check(HomewardReelActive&&!HomewardInputLocked&&!ManualStoryDialogueActive,"Dialogue releases player-controlled return");
        var releasedFeet=Feet;yield return new WaitForSecondsRealtime(.35f);
        Check(Vector3.Distance(releasedFeet,Feet)<.002f&&jumpAge<0&&attackAge<0,"Dialogue confirm does not move, jump or attack");
        float until=Time.realtimeSinceStartup+12;
        while(HomewardReelActive&&HomewardProgress<.46f&&Time.realtimeSinceStartup<until){EndingKeys(Key.A);yield return null;}
        EndingKeys();yield return null;yield return null;
        Check(HomewardProgress>=.44f&&HomewardFatherAlpha>.05f&&HomewardFatherAlpha<.95f,"Real leftward walking gradually fades the father");
        var heldFeet=Feet;float heldProgress=HomewardProgress,heldAlpha=HomewardFatherAlpha;
        yield return new WaitForSecondsRealtime(1.1f);
        Check(Vector3.Distance(Feet,heldFeet)<.002f&&Mathf.Abs(HomewardProgress-heldProgress)<.001f&&Mathf.Abs(HomewardFatherAlpha-heldAlpha)<.002f,"Stopping freezes travel and disappearance progress");
        yield return PressStoryKey(Key.Escape);
        Check(DongbaInterface.Instance.CurrentPage==DongbaInterface.Page.Pause,"Escape opens the regular pause menu during return");
        float pausedProgress=HomewardProgress,pausedAlpha=HomewardFatherAlpha;
        yield return new WaitForSecondsRealtime(.65f);
        Check(Mathf.Abs(HomewardProgress-pausedProgress)<.001f&&Mathf.Abs(HomewardFatherAlpha-pausedAlpha)<.002f,"Pause menu freezes the father's disappearance");
        yield return PressStoryKey(Key.Escape);yield return new WaitForSecondsRealtime(.15f);
        float backwardUntil=Time.realtimeSinceStartup+.45f;var reverseStart=Feet;
        while(Time.realtimeSinceStartup<backwardUntil){EndingKeys(Key.D);yield return null;}
        EndingKeys();yield return null;yield return null;
        Check(Feet.x>reverseStart.x+.4f&&HomewardFatherAlpha<=heldAlpha+.002f,"Walking back is real movement and cannot resurrect the father");
        until=Time.realtimeSinceStartup+18;
        while(HomewardReelActive&&!ManualStoryDialogueActive&&HomewardProgress<.9f&&Time.realtimeSinceStartup<until){EndingKeys(Key.A);yield return null;}
        EndingKeys();yield return null;yield return null;
        Check(HomewardReelActive&&ManualStoryDialogueActive&&HomewardFatherAlpha<.01f,"Father fully disappears before the brief loss lines");
        Check(storyFatherImage.sprite==fatherGlyph,"Original father glyph is retained throughout the fade");
        Check(damageCount==damageBefore&&careCount==careBefore&&stumps.All(t=>t.health<=0),"Return movement and disappearance do not change ecology or stumps");
        yield return new WaitForSecondsRealtime(1.2f);yield return AdvanceHomewardDialoguePC(1f);
        until=Time.realtimeSinceStartup+15;
        while(HomewardReelActive&&homewardPhase!=HomewardPhase.Fade&&Time.realtimeSinceStartup<until){if(!HomewardInputLocked)EndingKeys(Key.A);else EndingKeys();yield return null;}
        EndingKeys();UpdateStorySkip();
        Check(HomewardReelActive&&homewardPhase==HomewardPhase.Fade&&!CanSkipSegment&&!storySkipButton.gameObject.activeSelf,"Return fade hides Skip instead of offering to skip the following chapter");
        float fadeBeforeSkip=homewardFade;SkipCurrentSegment();SkipCurrentSegment();
        Check(HomewardReelActive&&homewardPhase==HomewardPhase.Fade&&Mathf.Approximately(homewardFade,fadeBeforeSkip)&&!ManualStoryDialogueActive,"Repeated Skip during the actual fade cannot advance arrival or consume its dialogue");
        while(HomewardReelActive&&Time.realtimeSinceStartup<until)yield return null;
        EndingKeys();yield return null;yield return null;
        Check(IsRestorationEnding&&!HomewardReelActive,"Walking to the end transitions into the existing restoration forest");
        Check(!storyFatherRoot.gameObject.activeSelf,"Gaolequ arrives home alone");
        Check(Vector3.Distance(Feet,ForestSpawn)<.1f,"Return arrives at the original home foot anchor");
        Check(damageCount==damageBefore&&careCount==careBefore&&stumps.All(t=>t.health<=0),"Same forest retains earlier damage after the handoff");
        Check(!ManualStoryDialogueActive,"Arrival does not repeat an extra death narration");
        until=Time.realtimeSinceStartup+8;
        while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<until)yield return null;
        Check(ManualStoryDialogueActive&&manualStoryLines.Length==2,"The damaged clearing leads into the established restoration lines");
        yield return new WaitForSecondsRealtime(1.4f);yield return AdvanceHomewardDialoguePC(1f);
        yield return new WaitForSecondsRealtime(.35f);
        Check(journeyStage==JourneyStage.RestorationPlay&&ForestCareAvailable&&!ForestDamageAvailable,"Restoration play is unlocked after the actual arrival dialogue");
        Check(journeyReelGroup.alpha<.01f&&!reelPlayerStyled,"Return restores normal forest material and hides the reel");
        if(capture!=null){yield return capture.Finish();Check(capture.SuccessfulFrames>300&&!capture.HasCaptureErrors,"Normal-speed video contains real frames and audio without capture errors");Destroy(capture.gameObject);}
        yield return HomewardScreenShot(folder+"/03-home-alone.png");
        // New fixture checks only cancellation/reset, not story completion or ecology recovery.
        PrepareHomewardPreview();yield return new WaitForSecondsRealtime(.4f);int beforeSkip=damageCount;SkipCurrentSegment();yield return null;yield return null;
        Check(HomewardReelActive&&!ManualStoryDialogueActive&&!HomewardInputLocked,"Skip dismisses reunion speech but does not skip playable return");
        Check(damageCount==beforeSkip&&!ForestCareAvailable,"Skipping dialogue awards no ecology or restoration unlock");
        yield return PressStoryKey(Key.R);yield return null;
        Check(DongbaInterface.Instance.CurrentPage==DongbaInterface.Page.Restart,"R requests restart confirmation during the return");
        DongbaInterface.Instance.Close();RestartFromInterface();yield return null;yield return null;
        Check(!HomewardReelActive&&journeyStage==JourneyStage.Hunting&&Balance==0,"Confirmed restart clears return state and restores the opening");
        Check(storyFatherRoot.gameObject.activeSelf&&storyFatherImage.color.a>.99f&&journeyReelGroup.alpha<.01f,"Restart restores the living father and removes return presentation");
        EndingKeys();Application.logMessageReceived-=Error;File.AppendAllText(folder+"/checks.txt",passed?"RESULT PASS\n":"RESULT FAIL\n");Application.Quit(passed?0:1);
    }
    IEnumerator HomewardScreenShot(string path){
        yield return new WaitForEndOfFrame();
        var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(path,image.EncodeToPNG());Destroy(image);
    }
    IEnumerator AdvanceHomewardDialoguePC(float readingSeconds){
        float deadline=Time.realtimeSinceStartup+20;
        while(ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline){
            yield return new WaitForSecondsRealtime(readingSeconds);
            yield return PressStoryKey(Key.Enter);
        }
        EndingKeys();yield return null;yield return null;
    }

#if UNITY_EDITOR
    IEnumerator VerifyHomewardMR(Action<bool,string> check,Func<string,IEnumerator> shot){
        // The existing MR runner owns the camera/controller simulation. No real headset claim.
        xrSimulating=true;xrSimStick=Vector2.zero;xrSimA=xrSimTrigger=xrSimX=false;
        cam.transform.position=new Vector3(0,46,-55);cam.transform.LookAt(XRStageCentre);cam.fieldOfView=63;
        var headPosition=cam.transform.position;var headRotation=cam.transform.rotation;
        DongbaLanguage.Set(DongbaLocale.Chinese,false);PrepareHomewardPreview();float visibleUntil=Time.realtimeSinceStartup+5;while(HomewardFatherAlpha<.95f&&Time.realtimeSinceStartup<visibleUntil)yield return null;yield return null;yield return null;
        var paperPosition=journeyReelRoot.position;var paperRotation=journeyReelRoot.rotation;var paperScale=journeyReelRoot.lossyScale;
        int damageBefore=damageCount,careBefore=careCount;var stumps=plants.Where(t=>t.tree&&t.health<=0).ToArray();
        check(XRTrackingControlsCamera&&XRExperienceReady&&HomewardReelActive,"MR starts the same return chapter");
        check(journeyReelCanvas.renderMode==RenderMode.WorldSpace&&!journeyReelRoot.IsChildOf(cam.transform),"MR return uses the existing fixed world-space reel");
        check(storyFatherRoot.gameObject.activeInHierarchy&&!storyFatherImage.forceRenderingOff&&HomewardFatherAlpha>.9f,"MR shows both actual actors on the reel");
        check(Mathf.Abs(storyFatherArt.position.z-body.position.z)<.4f,"Father and son share the fixed reading plane");
        yield return shot("01-return-zh");
        DongbaLanguage.Set(DongbaLocale.English,false);yield return new WaitForSecondsRealtime(.3f);yield return shot("02-return-en");
        yield return AdvanceHomewardDialogueMR();
        check(!HomewardInputLocked&&!ManualStoryDialogueActive&&jumpAge<0&&attackAge<0,"MR A advances dialogue without leaking jump or attack");
        float deadline=Time.realtimeSinceStartup+12;
        while(HomewardProgress<.46f&&HomewardReelActive&&Time.realtimeSinceStartup<deadline){xrSimStick=Vector2.left;yield return null;}
        xrSimStick=Vector2.zero;yield return null;yield return null;
        check(HomewardProgress>.44f&&HomewardFatherAlpha>.02f&&HomewardFatherAlpha<.95f,"MR left stick actually walks and fades the father");
        float heldProgress=HomewardProgress,heldAlpha=HomewardFatherAlpha;var heldFeet=Feet;
        yield return new WaitForSecondsRealtime(.6f);
        check(Vector3.Distance(Feet,heldFeet)<.002f&&Mathf.Abs(HomewardProgress-heldProgress)<.001f&&Mathf.Abs(HomewardFatherAlpha-heldAlpha)<.002f,"MR releasing the stick freezes travel and fading");
        yield return shot("03-father-fading");
        check(Vector3.Distance(cam.transform.position,headPosition)<.001f&&Quaternion.Angle(cam.transform.rotation,headRotation)<.01f,"Return never moves the tracked head");
        check(Vector3.Distance(journeyReelRoot.position,paperPosition)<.001f&&Quaternion.Angle(journeyReelRoot.rotation,paperRotation)<.01f&&Vector3.Distance(journeyReelRoot.lossyScale,paperScale)<.001f,"Reel remains fixed while only its contents progress");
        float reverseUntil=Time.realtimeSinceStartup+.35f;
        while(Time.realtimeSinceStartup<reverseUntil){xrSimStick=Vector2.right;yield return null;}
        xrSimStick=Vector2.zero;yield return null;yield return null;
        check(HomewardFatherAlpha<=heldAlpha+.002f,"MR reverse walking cannot make the father return");
        deadline=Time.realtimeSinceStartup+18;
        while(HomewardReelActive&&!ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline){xrSimStick=Vector2.left;yield return null;}
        xrSimStick=Vector2.zero;yield return null;yield return null;
        check(ManualStoryDialogueActive&&HomewardFatherAlpha<.01f,"MR loss dialogue follows complete disappearance");
        yield return AdvanceHomewardDialogueMR();deadline=Time.realtimeSinceStartup+15;
        while(HomewardReelActive&&homewardPhase!=HomewardPhase.Fade&&Time.realtimeSinceStartup<deadline){xrSimStick=HomewardInputLocked?Vector2.zero:Vector2.left;yield return null;}
        xrSimStick=Vector2.zero;UpdateStorySkip();
        check(HomewardReelActive&&homewardPhase==HomewardPhase.Fade&&!CanSkipSegment&&!storySkipButton.gameObject.activeSelf,"MR return fade also hides Skip at the chapter boundary");
        float fadeBeforeSkip=homewardFade;SkipCurrentSegment();SkipCurrentSegment();
        check(HomewardReelActive&&homewardPhase==HomewardPhase.Fade&&Mathf.Approximately(homewardFade,fadeBeforeSkip)&&!ManualStoryDialogueActive,"MR repeated Skip cannot consume the next arrival chapter");
        while(HomewardReelActive&&Time.realtimeSinceStartup<deadline)yield return null;
        xrSimStick=Vector2.zero;yield return null;yield return null;
        check(IsRestorationEnding&&!storyFatherRoot.gameObject.activeSelf&&Vector3.Distance(Feet,ForestSpawn)<.1f,"MR returns alone to the original forest home");
        check(damageCount==damageBefore&&careCount==careBefore&&stumps.All(t=>t.health<=0),"MR preserves ecology and original damaged trees");
        check(Vector3.Distance(cam.transform.position,headPosition)<.001f&&Quaternion.Angle(cam.transform.rotation,headRotation)<.01f,"Forest return also preserves headset tracking pose");
        deadline=Time.realtimeSinceStartup+8;while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return AdvanceHomewardDialogueMR();yield return null;yield return null;
        check(journeyStage==JourneyStage.RestorationPlay&&ForestCareAvailable&&!ForestDamageAvailable,"MR arrival unlocks the existing peaceful restoration chapter");
        yield return shot("04-home-alone");
        xrSimStick=Vector2.zero;xrSimA=xrSimX=xrSimTrigger=false;
    }
    IEnumerator AdvanceHomewardDialogueMR(){
        float deadline=Time.realtimeSinceStartup+20;
        while(ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline){
            xrSimA=false;yield return new WaitForSecondsRealtime(.4f);
            xrSimA=true;yield return null;yield return null;
            xrSimA=false;yield return null;yield return null;
        }
        yield return null;yield return null;
    }
#endif
}}
