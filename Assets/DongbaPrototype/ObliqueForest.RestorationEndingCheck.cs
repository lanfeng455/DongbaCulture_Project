using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace DongbaPrototype {public partial class ObliqueForest {
    // Opt-in acceptance run. Only the initial damaged-return fixture is staged.
    // All recovery below uses keyboard movement, collision and the ordinary E action.
    // No careReady, growth, careCount or closing animal positions are rewritten.
    bool endingCheckPassed,endingWalkReached;string endingCheckFolder;
    ChapterVideoCapture endingCapture;
    void EndingAssert(string name,bool ok){endingCheckPassed&=ok;File.AppendAllText(endingCheckFolder+"/checks.txt",(ok?"PASS ":"FAIL ")+name+"\n");Debug.Log("[EndingCheck] "+name+"="+ok);}
    void EndingKeys(params Key[] keys){var keyboard=Keyboard.current??InputSystem.AddDevice<Keyboard>();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
    void StartEndingClip(string name){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--record-ending")<0)return;endingCapture=new GameObject("Ending real-time capture").AddComponent<ChapterVideoCapture>();endingCapture.Begin(endingCheckFolder+"/"+name);}
    IEnumerator FinishEndingClip(){if(endingCapture==null)yield break;yield return endingCapture.Finish();EndingAssert("Real-time capture has frames: "+endingCapture.OutputFolder,endingCapture.SuccessfulFrames>100&&!endingCapture.HasCaptureErrors);Destroy(endingCapture.gameObject);endingCapture=null;}
    IEnumerator EndingWalk(Vector3 destination){
        endingWalkReached=false;var probe=animals.FirstOrDefault(b=>b.root!=null&&b.renderer!=null);
        if(probe==null)yield break;
        var original=probe.root.position;var route=probe.route;int index=probe.routeIndex;var goal=probe.navGoal;float blocked=probe.blockedTime;
        var points=new List<Vector3>();probe.route=new List<Vector3>();
        try{probe.root.position=Feet;if(NatureRoute(probe,destination))points.AddRange(probe.route);}
        finally{probe.root.position=original;probe.route=route;probe.routeIndex=index;probe.navGoal=goal;probe.blockedTime=blocked;}
        if(points.Count==0){EndingKeys();yield break;}
        float until=Time.realtimeSinceStartup+35;float stuck=0;Vector3 previous=Feet;
        foreach(var point in points){
            while(Vector3.Distance(Feet,point)>.24f&&Time.realtimeSinceStartup<until){
                if(ManualStoryDialogueActive||NarrativeInputLocked){EndingKeys();yield break;}
                var delta=point-Feet;var keys=new List<Key>(2);
                if(Mathf.Abs(delta.x)>.13f)keys.Add(delta.x>0?Key.D:Key.A);
                if(Mathf.Abs(delta.z)>.13f)keys.Add(delta.z>0?Key.W:Key.S);
                EndingKeys(keys.ToArray());yield return null;
                stuck=Vector3.Distance(previous,Feet)<.001f?stuck+Time.unscaledDeltaTime:0;previous=Feet;
                if(stuck>1.5f){EndingKeys();yield break;}
            }
            if(Time.realtimeSinceStartup>=until){EndingKeys();yield break;}
        }
        EndingKeys();yield return null;yield return null;endingWalkReached=Vector3.Distance(Feet,destination)<.5f;
    }
    IEnumerator EndingApproach(Being target){
        endingWalkReached=false;
        for(int i=0;i<12;i++){
            var delta=Feet-target.home;float start=Mathf.Atan2(delta.z,delta.x);float a=start+i*2.39996f;
            var goal=target.home+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.8f+(i%3)*.25f);
            if(!Free(goal))continue;
            yield return EndingWalk(goal);
            if(endingWalkReached&&NearestForestInteraction()==target)yield break;
        }
        endingWalkReached=false;
    }
    IEnumerator CheckRestorationEnding(){
        endingCheckFolder="Verification/restoration-ending";Directory.CreateDirectory(endingCheckFolder);File.WriteAllText(endingCheckFolder+"/checks.txt","");endingCheckPassed=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        yield return new WaitForSecondsRealtime(1);DongbaLanguage.Set(DongbaLocale.Chinese,false);PrepareRestorationPreview();
        int damage=damageCount;float start=Time.realtimeSinceStartup;var initialStumps=restorationStumps.ToArray();
        EndingAssert("Ordinary build has no narrative-preview flag",!NarrativePreview);
        EndingAssert("Entry preserves staged damage and original stump identities",damage>0&&initialStumps.Length>=2&&Balance<0&&IsRestorationPreviewRun);
        EndingAssert("Father absent; temporary animal aggression ends",!storyFatherRoot.gameObject.activeSelf&&animals.All(a=>!a.angry));
        StartEndingClip("01-return");yield return new WaitForSecondsRealtime(3);yield return PressStoryKey(Key.Enter);
        yield return new WaitForSecondsRealtime(2);
        EndingAssert("Ordinary build shows the silent empty home hold",restorationHomeHold&&!ManualStoryDialogueActive&&storyCurtain<.02f);
        yield return new WaitForSecondsRealtime(2.6f);
        EndingAssert("Return survey reaches two lines",ManualStoryDialogueActive&&manualStoryLines.Length==2);
        yield return new WaitForSecondsRealtime(3);yield return PressStoryKey(Key.Enter);
        yield return new WaitForSecondsRealtime(3);yield return PressStoryKey(Key.Enter);
        yield return new WaitForSecondsRealtime(.5f);
        EndingAssert("Dialogue releases actual restoration play",journeyStage==JourneyStage.RestorationPlay&&!ManualStoryDialogueActive&&ForestCareAvailable&&!ForestDamageAvailable);
        EndingAssert("Bilingual goal is actionable and counts actual replants",RestorationObjective().Contains("0/2"));
        DongbaLanguage.Set(DongbaLocale.English,false);yield return null;EndingAssert("English progress uses E on PC",RestorationObjective().Contains("E  Replant"));DongbaLanguage.Set(DongbaLocale.Chinese,false);
        yield return FinishEndingClip();StartEndingClip("02-replant");
        int actions=0,replants=0;var visited=new HashSet<Being>();bool grewGradually=false;
        while(Balance<FlourishThreshold&&Time.realtimeSinceStartup-start<420){
            var candidates=plants.Where(b=>b.tree&&!b.editBusy&&(b.health<=0||!b.cultivated)&&b.home.x<RiverX(b.home.z)-2&&!visited.Contains(b)).OrderBy(b=>Vector3.Distance(Feet,b.home)).ToArray();
            if(candidates.Length==0)break;var target=candidates[0];visited.Add(target);
            yield return EndingApproach(target);if(!endingWalkReached)continue;
            while(clock<target.careReady)yield return null;
            bool dead=target.health<=0;int before=careCount;yield return PressStoryKey(Key.E);yield return new WaitForSecondsRealtime(.35f);
            if(careCount==before+1){actions++;if(dead){replants++;grewGradually|=target.health>0&&target.art.localScale.y<target.initialScale.y*.65f;visited.Remove(target);}}
            File.AppendAllText(endingCheckFolder+"/actions.txt",$"E at {Feet}: tree={target.glyphKey}; replanted={dead&&target.health>0}; careDelta={careCount-before}; balance={Balance}\n");
            if(endingCapture!=null&&endingCapture.ElapsedSeconds>38)yield return FinishEndingClip();
            // Extract visual frames from the real-time video after recording; no PNG stalls here.
        }
        yield return FinishEndingClip();
        EndingAssert("Keyboard approach and E restore original trees",replants>=2&&initialStumps.Count(t=>t.health>0)>=2);
        EndingAssert("Replants visibly start small and grow over real frames",grewGradually);
        EndingAssert("Ordinary care reaches flourishing without editing score/cooldowns",Balance>=FlourishThreshold&&damageCount==damage&&actions>=FlourishThreshold+damage);
        if(Balance<FlourishThreshold){EndingKeys();Application.Quit(1);yield break;}
        StartEndingClip("03-life-returns");
        yield return EndingWalk(ForestSpawn);
        EndingAssert("Player walks back to the restored home without teleporting",Vector3.Distance(Feet,ForestSpawn)<6);
        float deadline=Time.realtimeSinceStartup+45;
        while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline)yield return null;
        EndingAssert("Visible growth finishes before ending",RestorationGrownReplants>=RestorationRequiredReplants);
        EndingAssert("Final line appears without a frozen or indefinite wait",ManualStoryDialogueActive&&journeyStage==JourneyStage.RestorationComplete);
        EndingAssert("Final greeting matches an animal actually in view",manualStoryLines!=null&&manualStoryLines[0]==RestorationClosingLine());
        File.AppendAllText(endingCheckFolder+"/checks.txt",$"INFO Wildlife: guided={restorationSeeded}; seen={RestorationWildlifeResponseCount}; {restorationReturnCheck}\n");
        yield return new WaitForSecondsRealtime(3);yield return PressStoryKey(Key.Enter);
        yield return new WaitForSecondsRealtime(6.5f);
        EndingAssert("Ending reaches a completion choice",endingAcknowledged);
        EndingAssert("Completion preserves living simulation",Time.timeScale>.99f);
        if(endingCapture==null)DongbaLanguageCapture.Write(cam,endingCheckFolder+"/completion.png");
        yield return new WaitForSecondsRealtime(3);
        DongbaInterface.Instance.Open(DongbaInterface.Page.ReturnTitle);EndingAssert("Return-to-title confirmation still pauses safely",Time.timeScale==0);DongbaInterface.Instance.Back();EndingAssert("Cancelling title return restores the living completion choice",DongbaInterface.EndingModalOpen&&Time.timeScale>.99f);
        yield return PressStoryKey(Key.Escape);yield return new WaitForSecondsRealtime(.3f);
        var was=Feet;EndingKeys(Key.D);yield return new WaitForSecondsRealtime(.45f);EndingKeys();yield return null;
        EndingAssert("Continue exploring releases movement without resetting nature",Vector3.Distance(was,Feet)>.2f&&IsRestorationEnding&&Balance>=FlourishThreshold);
        yield return new WaitForSecondsRealtime(2);yield return FinishEndingClip();
        // Independent edge fixtures below are not included in the demonstration.
        RestartRun();fatherIntroActive=false;ResetForestSubtitles();storyOpeningState=StoryOpeningState.Off;
        var animal=animals[0];while(animal.health>0)ApplyEcologyHit(animal);animals[1].angry=true;int treeCount=plants.Count;
        BeginRestorationEnding();int kept=damageCount;EndingAssert("Animal-only damage does not fabricate stumps",RestorationRequiredReplants==0&&plants.Count==treeCount&&!animals[1].angry);
        SkipCurrentSegment();yield return null;yield return null;
        EndingAssert("Skip only ends arrival; no score awarded",journeyStage==JourneyStage.RestorationPlay&&damageCount==kept&&careCount==0&&!ManualStoryDialogueActive);
        EndingAssert("No-stump goal points at caring for life, not absent stumps",!RestorationObjective().Contains("树桩")&&!RestorationObjective().Contains("stump"));
        yield return PressStoryKey(Key.R);yield return new WaitForSecondsRealtime(.2f);EndingAssert("Restart requires confirmation",IsRestorationEnding&&DongbaInterface.GameplayBlocked);DongbaInterface.Instance.Close();RestartFromInterface();yield return null;
        EndingAssert("Confirmed restart clears all ending state",!IsRestorationEnding&&restorationStumps.Count==0&&!RestorationWildlifeInFlight&&Balance==0&&!endingAcknowledged);
        EndingKeys();File.AppendAllText(endingCheckFolder+"/checks.txt","RESULT "+(endingCheckPassed?"PASS":"FAIL")+"\n");Application.Quit(endingCheckPassed?0:1);
    }
}}
