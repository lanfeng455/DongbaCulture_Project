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
        Check(HomewardProgress>=.44f&&HomewardFatherAlpha>.99f,"Father remains fully present during the manuscript journey");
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
        Check(storyFatherImage.sprite==fatherGlyph,"Original father glyph is retained throughout the journey");
        Check(damageCount==damageBefore&&careCount==careBefore&&stumps.All(t=>t.health<=0),"Return movement and disappearance do not change ecology or stumps");
        until=Time.realtimeSinceStartup+15;
        Vector3 previousScreen=cam.WorldToViewportPoint(body.position);float rebaseJump=0,rebaseSizeChange=0;
        float previousHeight=playerImage.sprite.bounds.size.y*Mathf.Abs(body.localScale.y)/(2*cam.orthographicSize);
        while(HomewardReelActive&&!HomewardRevealing&&Time.realtimeSinceStartup<until){
            EndingKeys(Key.A);yield return new WaitForEndOfFrame();
            var next=cam.WorldToViewportPoint(body.position);float nextHeight=playerImage.sprite.bounds.size.y*Mathf.Abs(body.localScale.y)/(2*cam.orthographicSize);
            if(HomewardRevealing){rebaseJump=Vector2.Distance(next,previousScreen);rebaseSizeChange=Mathf.Abs(nextHeight-previousHeight);}previousScreen=next;previousHeight=nextHeight;
        }
        Check(HomewardRevealing&&forestReelExitRecorded&&Mathf.Abs(Feet.z-1.25f)<.01f&&Mathf.Abs(Feet.x-forestReelExit.x)<.2f,"Return uses the recorded first forest exit, including its nonzero Z");
        Check(rebaseJump<.015f,"Opaque-reel rebase preserves visible foot position / viewport delta="+rebaseJump);
        Check(rebaseSizeChange<.005f,"Rebase also preserves actor height / viewport delta="+rebaseSizeChange);
        var paperSize=journeyReelRoot.rect.size;float maxCurtain=0;int blendFrames=0;bool decreasing=true;float lastAlpha=1;
        until=Time.realtimeSinceStartup+15;
        while(HomewardRevealing&&homewardRevealProgress<.45f&&Time.realtimeSinceStartup<until){
            EndingKeys(Key.A);yield return new WaitForEndOfFrame();blendFrames++;
            maxCurtain=Mathf.Max(maxCurtain,storyCurtain,storyCurtainImage.color.a);
            decreasing&=journeyReelGroup.alpha<=lastAlpha+.001f;lastAlpha=journeyReelGroup.alpha;
        }
        EndingKeys();yield return null;yield return new WaitForEndOfFrame();
        float frozenBlend=homewardRevealProgress;var frozenFeet=Feet;var frozenCamera=cam.transform.position;float frozenZoom=cam.orthographicSize;
        yield return new WaitForSecondsRealtime(.7f);
        Check(HomewardRevealing&&journeyReelGroup.alpha>.1f&&journeyReelGroup.alpha<.9f,"Forest and manuscript genuinely overlap during the walking transition");
        Check(Vector3.Distance(Feet,frozenFeet)<.002f&&Mathf.Abs(homewardRevealProgress-frozenBlend)<.001f&&Vector3.Distance(cam.transform.position,frozenCamera)<.002f&&Mathf.Abs(cam.orthographicSize-frozenZoom)<.002f,"Stopping also stops the reveal and camera movement");
        SkipCurrentSegment();SkipCurrentSegment();
        Check(HomewardRevealing&&!CanSkipSegment&&!HomewardInputLocked&&homewardRevealProgress==frozenBlend,"Skip cannot consume the playable return or its later arrival dialogue");
        while(HomewardRevealing&&Time.realtimeSinceStartup<until){
            EndingKeys(Key.A);yield return new WaitForEndOfFrame();blendFrames++;
            maxCurtain=Mathf.Max(maxCurtain,storyCurtain,storyCurtainImage.color.a);
            decreasing&=journeyReelGroup.alpha<=lastAlpha+.001f;lastAlpha=journeyReelGroup.alpha;
        }
        EndingKeys();yield return null;yield return null;
        Check(HomewardForestWalk&&blendFrames>50&&decreasing&&maxCurtain<.001f,"Distance-driven continuous reveal has no blackout and finishes in ordinary forest movement");
        Check(journeyReelRoot.rect.size==paperSize&&!reelPlayerStyled&&journeyReelGroup.alpha<.001f,"Manuscript fades at fixed size; actor and normal camera finish their continuous handoff");
        Check(Vector3.Distance(Feet,ForestSpawn)>20&&!IsRestorationEnding&&!ForestCareAvailable,"Reentering the eastern forest never teleports home or prematurely unlocks care");
        Check(storyFatherRoot.gameObject.activeSelf&&HomewardFatherAlpha>.99f,"Both father and son enter the actual forest before the loss");
        if(capture==null)yield return HomewardScreenShot(folder+"/04-original-exit.png");
        yield return CheckHomewardBankWalk(false,Check);
        yield return WalkHomeFromExitForCheck(false,Check);
        Check(IsRestorationEnding&&!HomewardReelActive&&Vector3.Distance(Feet,ForestSpawn)<1.25f,"Player actually walks and jumps back to the original hearth");
        Check(storyCurtain<.001f&&storyCurtainImage.color.a<.001f,"Reaching home does not introduce a second fade-to-black");
        Check(damageCount==damageBefore&&careCount==careBefore&&stumps.All(t=>t.health<=0),"Same forest retains earlier damage after the handoff");
        Check(!ManualStoryDialogueActive,"Arrival does not repeat an extra death narration");
        until=Time.realtimeSinceStartup+8;
        while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<until)yield return null;
        Check(ManualStoryDialogueActive&&manualStoryLines.Length==2,"The damaged clearing leads into the established restoration lines");
        yield return new WaitForSecondsRealtime(1.4f);yield return AdvanceHomewardDialoguePC(1f);
        yield return new WaitForSecondsRealtime(.35f);
        yield return CheckRestorationOffering(false,Check);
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
    void HomewardCheckInput(bool mr,float x){
#if UNITY_EDITOR
        if(mr){xrSimStick=new Vector2(x,0);return;}
#endif
        if(x<0)EndingKeys(Key.A);else if(x>0)EndingKeys(Key.D);else EndingKeys();
    }
    IEnumerator HomewardCheckAdvance(bool mr){
#if UNITY_EDITOR
        if(mr){yield return AdvanceHomewardDialogueMR();yield break;}
#endif
        yield return AdvanceHomewardDialoguePC(.7f);
    }
    IEnumerator CheckHomewardBankWalk(bool mr,Action<bool,string> check){
        float deadline=Time.realtimeSinceStartup+12;
        while(HomewardForestWalk&&!homewardBankStarted&&Time.realtimeSinceStartup<deadline){HomewardCheckInput(mr,-1);yield return null;}
        HomewardCheckInput(mr,0);yield return null;yield return null;
        check(homewardPhase==HomewardPhase.BankInvitation&&ManualStoryDialogueActive&&manualStoryLines[0]=="Gaolequ: Father, let's go home."&&!HomewardPaperVisible,"The first farewell line starts on the real riverbank, not on the reel");
        check(HomewardFatherAlpha>.99f&&storyFatherRoot.gameObject.activeSelf&&!storyFatherKnifeImage.enabled,"Father arrives alive without resuming hunting or drawing his knife");
        yield return HomewardCheckAdvance(mr);
        float initialGap=storyFatherRoot.position.x-Feet.x;
        deadline=Time.realtimeSinceStartup+5;
        while(homewardPhase==HomewardPhase.BankWalking&&homewardBankFade<.55f&&Time.realtimeSinceStartup<deadline){HomewardCheckInput(mr,-1);yield return null;}
        HomewardCheckInput(mr,0);yield return null;yield return null;
        check(homewardBankFade>.4f&&HomewardFatherAlpha>.05f&&HomewardFatherAlpha<.8f&&storyFatherRoot.position.x-Feet.x>initialGap+.15f,"Actual westward footsteps make father fall behind and gradually disappear");
        float fade=homewardBankFade;var position=Feet;
        yield return new WaitForSecondsRealtime(.65f);
        check(Mathf.Abs(fade-homewardBankFade)<.001f&&Vector3.Distance(position,Feet)<.002f,"Standing still holds the riverbank disappearance");
        if(!mr){
            yield return PressStoryKey(Key.Escape);float pauseFade=homewardBankFade;
            yield return new WaitForSecondsRealtime(.4f);
            check(DongbaInterface.Instance.CurrentPage==DongbaInterface.Page.Pause&&Mathf.Abs(homewardBankFade-pauseFade)<.001f,"Pause freezes the riverbank farewell");
            yield return PressStoryKey(Key.Escape);
        }
        deadline=Time.realtimeSinceStartup+5;
        while(homewardPhase==HomewardPhase.BankWalking&&Time.realtimeSinceStartup<deadline){HomewardCheckInput(mr,-1);yield return null;}
        HomewardCheckInput(mr,0);yield return null;yield return null;
        check(homewardPhase==HomewardPhase.BankLooking&&!ManualStoryDialogueActive&&facing==1&&!storyFatherRoot.gameObject.activeSelf,"Gaolequ stops and turns toward the empty space before asking");
        deadline=Time.realtimeSinceStartup+4;while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline)yield return null;
        check(ManualStoryDialogueActive&&manualStoryLines[0]=="Gaolequ: Father?","His question follows the disappearance and quiet turn");
        yield return HomewardCheckAdvance(mr);
        check(homewardPhase==HomewardPhase.BankSilence&&!ManualStoryDialogueActive,"A quiet beat separates the question from the narration");
        deadline=Time.realtimeSinceStartup+4;while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline)yield return null;
        check(ManualStoryDialogueActive&&manualStoryLines[0]=="His father's lost soul had never found its way home.","The soul narration is the final farewell line");
        yield return HomewardCheckAdvance(mr);
        check(HomewardForestWalk&&homewardLossSpoken&&!HomewardInputLocked&&!ForestCareAvailable,"Farewell releases ordinary riverbank movement but not repair");
        var after=Feet;HomewardCheckInput(mr,1);yield return new WaitForSecondsRealtime(.3f);HomewardCheckInput(mr,0);yield return null;
        check(Feet.x>after.x+.3f&&!storyFatherRoot.gameObject.activeSelf&&homewardBankFade==1,"Backtracking after the loss cannot resurrect the father");
    }
    IEnumerator WalkHomeFromExitForCheck(bool mr,Action<bool,string> check){
        // Real input only. Cross the same river using the existing jump, then approach
        // the hearth. No fixture teleport, direct stage completion or collision bypass.
        var liveTree=plants.FirstOrDefault(p=>p.tree&&p.health>0&&Mathf.Abs(p.home.x)<29);
        check(liveTree!=null&&!Free(liveTree.home)&&!Free(new Vector3(RiverX(Feet.z),0,Feet.z)),"Returned forest restores its tree and river collision rules");
        var start=Feet;float until=Time.realtimeSinceStartup+35;bool jumpedAcross=false;bool crossing=true;
        while(HomewardForestWalk&&Time.realtimeSinceStartup<until){
            var target=crossing?new Vector3(-4,0,forestReelExit.z):ForestSpawn;
            if(crossing&&Feet.x<-3.8f){crossing=false;target=ForestSpawn;}
            var delta=target-Feet;float x=Mathf.Abs(delta.x)>.12f?Mathf.Sign(delta.x):0,z=Mathf.Abs(delta.z)>.12f?Mathf.Sign(delta.z):0;
            bool jump=jumpAge<0&&x<0&&Feet.x-RiverX(Feet.z)<1.45f&&Feet.x>RiverX(Feet.z)+1.0f;
            if(mr){
#if UNITY_EDITOR
                xrSimStick=new Vector2(x,z).normalized;xrSimA=jump;
#endif
            }
            else {var keys=new System.Collections.Generic.List<Key>();if(x<0)keys.Add(Key.A);else if(x>0)keys.Add(Key.D);if(z<0)keys.Add(Key.S);else if(z>0)keys.Add(Key.W);if(jump)keys.Add(Key.Space);EndingKeys(keys.ToArray());}
            yield return null;jumpedAcross|=jumpAge>=0&&River(Feet);
        }
        if(mr){
#if UNITY_EDITOR
            xrSimStick=Vector2.zero;xrSimA=false;
#endif
        }else EndingKeys();yield return null;yield return null;
        check(jumpedAcross&&Vector3.Distance(start,Feet)>8,"Actual return input traverses the forest and jumps across the river");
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
        check(HomewardProgress>.44f&&HomewardFatherAlpha>.99f,"MR left stick walks with father still present on the manuscript");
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
        while(HomewardReelActive&&!HomewardRevealing&&Time.realtimeSinceStartup<deadline){xrSimStick=Vector2.left;yield return null;}
        check(HomewardRevealing&&Mathf.Abs(Feet.z-forestReelExit.z)<.01f&&Mathf.Abs(forestReelExit.z-1.25f)<.01f,"MR reenters at the recorded outbound forest position");
        while(HomewardRevealing&&homewardRevealProgress<.45f&&Time.realtimeSinceStartup<deadline){xrSimStick=Vector2.left;yield return null;}
        xrSimStick=Vector2.zero;yield return null;yield return null;
        float heldReveal=homewardRevealProgress;var returnFeet=Feet;
        yield return new WaitForSecondsRealtime(.6f);SkipCurrentSegment();SkipCurrentSegment();
        check(HomewardRevealing&&homewardRevealProgress==heldReveal&&Vector3.Distance(Feet,returnFeet)<.001f&&!HomewardInputLocked&&!CanSkipSegment,"MR stop and Skip cannot auto-complete the walking reveal");
        check(storyCurtain<.001f&&journeyReelGroup.alpha>.1f&&journeyReelGroup.alpha<.9f,"MR manuscript crossfades into the actual tabletop without blackout");
        yield return shot("05-reentry-blend");
        while(HomewardRevealing&&Time.realtimeSinceStartup<deadline){xrSimStick=Vector2.left;yield return null;}
        xrSimStick=Vector2.zero;yield return null;yield return null;
        check(HomewardForestWalk&&Vector3.Distance(Feet,ForestSpawn)>20&&!ForestCareAvailable&&!IsRestorationEnding,"MR returns to the forest exit, not the hearth; repair remains locked");
        yield return CheckHomewardBankWalk(true,check);
        yield return WalkHomeFromExitForCheck(true,check);
        check(IsRestorationEnding&&!storyFatherRoot.gameObject.activeSelf&&Vector3.Distance(Feet,ForestSpawn)<1.25f&&storyCurtain<.001f,"MR walks and jumps home alone with no second blackout");
        check(damageCount==damageBefore&&careCount==careBefore&&stumps.All(t=>t.health<=0),"MR preserves ecology and original damaged trees");
        check(Vector3.Distance(cam.transform.position,headPosition)<.001f&&Quaternion.Angle(cam.transform.rotation,headRotation)<.01f,"Forest return also preserves headset tracking pose");
        deadline=Time.realtimeSinceStartup+8;while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return AdvanceHomewardDialogueMR();yield return null;yield return null;
        yield return CheckRestorationOffering(true,check);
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
