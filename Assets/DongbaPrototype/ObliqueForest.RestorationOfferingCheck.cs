using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
namespace DongbaPrototype { public partial class ObliqueForest {
    IEnumerator CheckRestorationOffering(bool mr,Action<bool,string> check){
        check(RestorationOfferingActive&&!ForestCareAvailable&&!ForestDamageAvailable,"Arrival ends with peaceful restoration still locked");
        int damage=damageCount,care=careCount;var position=Feet;
        SkipCurrentSegment();SkipCurrentSegment();yield return null;
        check(RestorationOfferingActive&&!restorationAxePlaced&&restorationRestingAxe==null&&!ForestCareAvailable&&Feet==position,"Skipping speech cannot place the axe or unlock repair");
        float deadline=Time.realtimeSinceStartup+10;
        while(!NearRestorationHearth&&Time.realtimeSinceStartup<deadline){
            var delta=ForestSpawn-Feet;
#if UNITY_EDITOR
            if(mr){xrSimStick=new Vector2(delta.x,delta.z).normalized;yield return null;continue;}
#endif
            var keys=new System.Collections.Generic.List<Key>();if(delta.x<-.1f)keys.Add(Key.A);else if(delta.x>.1f)keys.Add(Key.D);if(delta.z<-.1f)keys.Add(Key.S);else if(delta.z>.1f)keys.Add(Key.W);
            EndingKeys(keys.ToArray());yield return null;
        }
#if UNITY_EDITOR
        if(mr){xrSimStick=Vector2.zero;xrSimX=false;}else
#endif
        EndingKeys();
        yield return null;yield return null;
        check(NearRestorationHearth,"Player can approach the actual hearth on normal ground");
        check(NeedsSoulBurial&&soulImage!=null&&soulImage.enabled,"Soul reaches the hearth before any axe prompt");
        if(!mr){
            yield return mr && Application.isBatchMode ? null : new WaitForEndOfFrame();
            check(cardTransition&&cardTransition.alpha>.99f&&hudPrompt.color.a>.8f&&promptPanel.GetComponent<UnityEngine.UI.Image>().color.a>.8f,"Hearth card ink visible "+soulPhase);
            check(uiObjectivePanel.activeInHierarchy&&journeyObjective.text.StartsWith("E  "),"Hearth objective includes available key "+soulPhase);
            check(promptPanel.activeInHierarchy&&hudPrompt.text.Contains("E ")&&interactionGlyph.sprite==SoulGlyph&&hudPrompt.isActiveAndEnabled,"Visible soul interaction card at hearth");
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--shu-route-check")>=0)yield return SecondShot("hearth-soul-prompt");
        }
#if UNITY_EDITOR
        if(mr){xrSimX=true;yield return null;yield return null;xrSimX=false;}else
#endif
        {yield return PressForestPermissionKey(Key.E);}
        check(soulPhase==SoulPhase.Settling&&!restorationAxePlacing&&!ForestCareAvailable,"First interaction begins burial only");
        TryPlaceRestorationAxe();
        float elapsed=0,minBottom=float.PositiveInfinity;
        bool captured=false;
        while(elapsed<1.72f){
            yield return mr && Application.isBatchMode ? null : new WaitForEndOfFrame();
            elapsed+=Time.deltaTime;
            minBottom=Mathf.Min(minBottom,soulImage.bounds.min.y);
            if(!captured&&elapsed>.77f&&!mr&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--restoration-check")>=0){
                captured=true;
                DongbaLanguageCapture.Write(cam,"Verification/restoration-ending/soul-settling.png");
            }
        }
        check(minBottom>0,"Soul clears ground throughout settling: "+minBottom);
        check(soulPhase==SoulPhase.Farewell&&ManualStoryDialogueActive&&manualStoryLines.Length==2&&manualStoryLines[0].StartsWith("Father:"),"Father speaks after burial");
        if(!mr&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--restoration-check")>=0){
            DongbaLanguageCapture.Write(cam,"Verification/restoration-ending/father-at-hearth.png");
        }
        TryPlaceRestorationAxe();
        check(!restorationAxePlaced&&!restorationAxePlacing&&!ForestCareAvailable,"Repeated input cannot bypass Father's words");
        SkipCurrentSegment();
        bool overlap=false,earlyAction=false;
        int fadeFrames=0;
        deadline=Time.realtimeSinceStartup+3;
        do{
            yield return mr && Application.isBatchMode ? null : new WaitForEndOfFrame();
            if(!HearthSubtitleVisible)break;
            overlap|=promptPanel.activeInHierarchy;
            TryPlaceRestorationAxe();
            earlyAction|=restorationAxePlacing;
            if(fadeFrames++==0&&!mr&&Array.IndexOf(Environment.GetCommandLineArgs(),"--shu-route-check")>=0){
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(SecondCheckFolder+"/hearth-fading.png",frame.EncodeToPNG());
                Destroy(frame);
            }
        }while(Time.realtimeSinceStartup<deadline);
        check(!overlap&&!earlyAction&&!HearthSubtitleVisible,"No axe card or placement during subtitle fade, frames: "+fadeFrames);
        yield return null;yield return null;
        check(soulPhase==SoulPhase.Resting&&!ManualStoryDialogueActive&&!restorationAxePlaced&&!ForestCareAvailable,"Dialogue skip leaves a second decision");
        if(!mr){
            yield return mr && Application.isBatchMode ? null : new WaitForEndOfFrame();
            check(cardTransition&&cardTransition.alpha>.99f&&hudPrompt.color.a>.8f&&promptPanel.GetComponent<UnityEngine.UI.Image>().color.a>.8f,"Hearth card ink visible "+soulPhase);
            check(uiObjectivePanel.activeInHierarchy&&journeyObjective.text.StartsWith("E  "),"Hearth objective includes available key "+soulPhase);
            check(promptPanel.activeInHierarchy&&hudPrompt.text.Contains("E ")&&interactionGlyph.sprite==Get("axe_glyph")&&hudPrompt.isActiveAndEnabled,"Visible axe interaction card at hearth");
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--shu-route-check")>=0)yield return SecondShot("hearth-axe-prompt");
        }

#if UNITY_EDITOR
        if(mr){xrSimX=true;yield return null;yield return null;xrSimX=false;}else
#endif
        {yield return PressForestPermissionKey(Key.E);}
        check(restorationAxePlacing&&!ForestCareAvailable,"E / right trigger begins the visible hand-to-hearth action, not instant care");
        yield return new WaitForSeconds(.85f);
        check(restorationAxePlaced&&restorationRestingAxe!=null&&restorationRestingAxe.gameObject.activeInHierarchy&&Vector3.Distance(restorationRestingAxe.position,HearthPosition)<1.2f,"The axe remains visibly laid beside the original hearth");
        check(journeyStage==JourneyStage.RestorationPlay&&ForestCareAvailable&&!ForestDamageAvailable,"Only the completed personal offering unlocks peaceful restoration");
        check(damageCount==damage&&careCount==care,"Laying down the axe awards no ecology and resets no earlier damage");
        var prop=restorationRestingAxe;TryPlaceRestorationAxe();
        check(restorationRestingAxe==prop&&!restorationAxePlacing,"The offering cannot duplicate its resting prop");
    }
}}
