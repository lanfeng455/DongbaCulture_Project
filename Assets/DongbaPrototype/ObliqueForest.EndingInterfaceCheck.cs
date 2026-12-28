#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace DongbaPrototype { public partial class ObliqueForest {
    IEnumerator VerifyRestorationMR(Action<bool,string> check,Func<string,IEnumerator> shot){
        SetStoryModeEnabled(true);RestartRun();SkipOpeningForVerification();ResetForestSubtitles();
        cam.transform.position=new Vector3(0,46,-55);cam.transform.LookAt(new Vector3(0,2,0));cam.fieldOfView=63;
        xrSimulating=true;xrSimStick=Vector2.zero;xrSimA=xrSimTrigger=xrSimX=false;
        var headPosition=cam.transform.position;var headRotation=cam.transform.rotation;
        PrepareRestorationPreview();yield return new WaitForSecondsRealtime(.3f);
        check(XRTrackingControlsCamera&&XRExperienceReady&&ManualStoryDialogueActive,"MR enters the same authored return narration");
        SkipCurrentSegment();yield return null;yield return null;
        check(RestorationOfferingActive&&!ForestCareAvailable&&!ForestDamageAvailable,"MR skip releases the introduction but waits for the player's axe offering");
        yield return CheckRestorationOffering(true,check);
        DongbaLanguage.Set(DongbaLocale.English,false);
        check(RestorationObjective().Contains("R trigger  Replant"),"MR replant objective names the right trigger");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);
        check(RestorationObjective().Contains("右扳机  在原来的树桩旁补种"),"Chinese MR replant objective names the right trigger");
        DongbaLanguage.Set(DongbaLocale.English,false);
        var tree=restorationStumps[0];player.position=tree.home+Vector3.left*.85f;interactionTarget=null;int before=careCount;
        xrSimX=false;yield return null;yield return null;xrSimX=true;yield return null;yield return null;xrSimX=false;yield return null;
        check(tree.health>0&&careCount==before+1,"MR simulated right trigger actually replants an original stump through normal input");
        check(Vector3.Distance(cam.transform.position,headPosition)<.001f&&Quaternion.Angle(cam.transform.rotation,headRotation)<.01f,"MR return and replant never move the tracked head");
        // Finale-only fixture: score/growth staged, but motion and controller dialogue use runtime paths.
        foreach(var t in restorationStumps){t.health=3;t.targetScale=1;t.art.localScale=t.initialScale;}
        careCount=damageCount+FlourishThreshold;ecologyVisual=1;player.position=ForestSpawn;lastDryPosition=Feet;
        journeyStage=JourneyStage.RestorationComplete;BeginNarrativeClosing();
        check(CircleCapacity==6,"MR shares the six-animal restored-forest circle");
        narrativeBeat=NarrativeBeat.None;narrativeClosingDialogue=true;
        BeginManualStoryDialogue(RestorationClosingLines(),()=>{narrativeClosingDialogue=false;StartNarrativeBeat(NarrativeBeat.RenewedForest);});
        DongbaLanguage.Set(DongbaLocale.Chinese,false);yield return new WaitForSecondsRealtime(2);
        check(manualStoryLines.Length==6&&!InterfaceEndingReady,"MR reflection has six manual lines before ending");
        check(Vector3.Distance(cam.transform.position,headPosition)<.001f&&Quaternion.Angle(cam.transform.rotation,headRotation)<.01f,"MR finale never pulls the tracked head to a cinematic position");
        yield return shot("00-finale-reflection-zh");
        SkipCurrentSegment();yield return null;
        check(!ManualStoryDialogueActive&&!narrativeClosingDialogue&&!NarrativeInputLocked,"MR skip leaves no reflection input lock");
        // Completion surface fixture only; recovery-to-completion is tested end to end on PC.
        journeyStage=JourneyStage.RestorationComplete;narrativeBeat=NarrativeBeat.None;endingAcknowledged=true;ResetForestSubtitles();jumpAge=attackAge=-1;
        var ui=DongbaInterface.Instance;ui.Open(DongbaInterface.Page.Ending);yield return new WaitForSecondsRealtime(.4f);
        var panel=forestCanvas.transform.Find("PICO ending manuscript/Open manuscript");
        if(panel!=null)cam.transform.LookAt(panel.TransformPoint(((RectTransform)panel).rect.center));
        yield return shot("01-ending-en");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);yield return new WaitForSecondsRealtime(.4f);yield return shot("02-ending-zh");
        bool fits=true;foreach(var t in forestCanvas.GetComponentsInChildren<UnityEngine.UI.Text>())if(t.transform.IsChildOf(forestCanvas.transform.Find("PICO ending manuscript"))){bool fit=t.preferredHeight<=t.rectTransform.rect.height+3;fits&=fit;if(!fit)Debug.LogWarning($"Ending text overflow: {t.name}, {t.preferredHeight}/{t.rectTransform.rect.height}");}
        check(fits,"MR ending Chinese text fits its actual fixed paper layout");
        ui.Close();yield return null;yield return null;
        yield return VerifyEndingInterface(check);
        // PC movement and menu cancellation are checked in the actual Windows player by CheckRestorationEnding, not by switching one flag inside a live PICO rig.
    }
    // Explicit opt-in only. Caller prepares the completed restoration forest first.
    // Run once in PC and once in the existing MR simulator; no scene/camera relocation.
    public IEnumerator VerifyEndingInterface(Action<bool,string> check){
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var ui=DongbaInterface.Instance;
        check(ui!=null,"Ending interface owner exists");if(ui==null)yield break;
        bool mr=XRTrackingControlsCamera;
        var originalFeet=Feet;var cameraPosition=cam.transform.position;var cameraRotation=cam.transform.rotation;
        var keyboard=InputSystem.AddDevice<Keyboard>("EndingInterfaceVerification");
        bool oldSimulation=xrSimulating;var oldStick=xrSimStick;bool oldA=xrSimA,oldTrigger=xrSimTrigger,oldX=xrSimX;
        ui.endingControllerSimulation=true;
        try{
            xrSimulating=mr;xrSimStick=Vector2.zero;xrSimA=xrSimTrigger=xrSimX=false;
            ui.Close(false);yield return null;yield return null;
            ui.Open(DongbaInterface.Page.Ending);
            float beforeClock=clock;float previousJump=jumpAge;float previousAttack=attackAge;
            yield return new WaitForSecondsRealtime(.5f);
            check(ui.CurrentPage==DongbaInterface.Page.Ending,"Ending remains a deliberate choice");
            check(Time.timeScale>0&&!AudioListener.pause,"Ending leaves simulation and audio running");
            check(clock>beforeClock+.2f,"Ending advances actual living forest update");
            check(Vector3.Distance(Feet,originalFeet)<.01f,"Ending does not move the player");
            if(mr){
                var surface=forestCanvas.transform.Find("PICO ending manuscript");
                check(surface!=null&&surface.gameObject.activeInHierarchy,"MR ending visible on existing side surface");
                check(forestCanvas.renderMode==UnityEngine.RenderMode.WorldSpace&&!forestCanvas.transform.IsChildOf(cam.transform),"MR ending stays world anchored");
                check(Vector3.Distance(cam.transform.position,cameraPosition)<.001f&&Quaternion.Angle(cam.transform.rotation,cameraRotation)<.01f,"MR ending does not reposition tracking camera");
                // A held at open or on reconnect must not dismiss the choice.
                ui.ProcessEndingController(true,false,false);
                ui.ProcessEndingController(true,false,true);
                check(ui.CurrentPage==DongbaInterface.Page.Ending,"Held A cannot dismiss ending on readiness");
                ui.ProcessEndingController(false,false,true);
                xrSimA=true;ui.ProcessEndingController(true,false,true);
                check(ui.CurrentPage==DongbaInterface.Page.None,"Released then pressed A continues");
                yield return null;yield return null;yield return null;
                check(jumpAge<0&&attackAge<0,"Ending confirmation does not leak jump or axe");
                xrSimA=false;yield return null;
                // Also exercise the alternate trigger action, using the same runtime handler.
                ui.Open(DongbaInterface.Page.Ending);yield return new WaitForSecondsRealtime(.4f);
                ui.ProcessEndingController(false,false,true);
                xrSimTrigger=true;ui.ProcessEndingController(false,true,true);
                yield return null;yield return null;yield return null;
                check(ui.CurrentPage==DongbaInterface.Page.None&&attackAge<0,"Right trigger continues without attack");
                xrSimTrigger=false;yield return null;
            }else{
                ui.Close();yield return null;yield return null;yield return null;
                check(ui.CurrentPage==DongbaInterface.Page.None&&!DongbaInterface.GameplayBlocked,"PC continue restores input ownership");
                ui.Open(DongbaInterface.Page.Ending);ui.Open(DongbaInterface.Page.ReturnTitle);
                check(Time.timeScale==0,"Return-to-title confirmation keeps existing pause behavior");
                ui.Back();
                check(ui.CurrentPage==DongbaInterface.Page.Ending&&Time.timeScale>0,"Cancelling return-to-title restores living ending");
                ui.Close();yield return null;yield return null;yield return null;
            }
            // Drive the normal Update path. Choose a nearby clear direction, no teleport.
            Vector2[] sticks={Vector2.right,Vector2.left,Vector2.up,Vector2.down};
            Key[] keys={Key.D,Key.A,Key.W,Key.S};int chosen=-1;
            for(int i=0;i<4;i++){
                var direction=mr?XRStickMovement(sticks[i]):new Vector3(sticks[i].x,0,sticks[i].y);
                if(Free(Feet+direction*.8f)){chosen=i;break;}
            }
            check(chosen>=0,"Ending fixture has a clear movement direction");
            if(chosen>=0){
                var start=Feet;float until=Time.unscaledTime+.15f;
                while(Time.unscaledTime<until){
                    if(mr)xrSimStick=sticks[chosen];
                    else {keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys[chosen]));}
                    yield return null;
                }
                xrSimStick=Vector2.zero;keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                check(Vector3.Distance(Feet,start)>.05f,"Continue permits real movement through normal input");
                if(Vector3.Distance(Feet,start)<=.05f)Debug.LogWarning($"Ending movement diagnostics: MR={mr}; menu={ui.CurrentPage}; gameplayBlocked={DongbaInterface.GameplayBlocked}; dialogue={ManualStoryDialogueActive}; narrative={NarrativeInputLocked}; stage={journeyStage}; ready={XRExperienceReady}; feet={Feet}; target={start}; chosen={chosen}; dt={Time.deltaTime}");
            }
        }finally{
            ui.endingControllerSimulation=false;ui.Close(false);
            xrSimulating=oldSimulation;xrSimStick=oldStick;xrSimA=oldA;xrSimTrigger=oldTrigger;xrSimX=oldX;
            if(keyboard.added)InputSystem.RemoveDevice(keyboard);
        }
    }
}}
#endif
