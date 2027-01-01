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
    int finaleVisiblePeak;float finaleTravel,finaleDialogueTravel,finaleMinimumSpacing=100;
    readonly Dictionary<Being,Vector3> finaleLastPositions=new Dictionary<Being,Vector3>();
    IEnumerator ObserveFinale(float seconds){
        float until=Time.realtimeSinceStartup+seconds;
        do {
            finaleVisiblePeak=Mathf.Max(finaleVisiblePeak,VisibleFinaleCircleCount);
            foreach(var b in circleAnimals){
                if(finaleLastPositions.TryGetValue(b,out var previous)){float distance=Vector3.Distance(previous,b.root.position);finaleTravel+=distance;if(narrativeClosingDialogue)finaleDialogueTravel+=distance;}
                finaleLastPositions[b]=b.root.position;
                foreach(var other in circleAnimals)if(other!=b)finaleMinimumSpacing=Mathf.Min(finaleMinimumSpacing,Vector3.Distance(b.root.position,other.root.position));
            }
            yield return null;
        }while(Time.realtimeSinceStartup<until);
    }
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
                if(ManualStoryDialogueActive&&journeyStage==JourneyStage.RestorationPlay&&narrativeBeat==NarrativeBeat.None){
                    EndingKeys();yield return AdvanceHomewardDialoguePC(.45f);stuck=0;
                }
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
    bool SoulInsideHome(){
        var delta=soulImage.transform.position-storyHome.position;
        float h=Vector3.Dot(delta,cam.transform.up);
        return Mathf.Abs(Vector3.Dot(delta,cam.transform.right))<.08f&&h>.63f&&h<.81f&&soulImage.bounds.min.y>0;
    }
    IEnumerator CheckSoulPassage(){
        for(int trip=0;trip<2;trip++){
            var point=HearthPosition+new Vector3(-1.92f,0,-.58f);
            yield return EndingWalk(point);
            yield return new WaitForSeconds(.42f);
            var gap=Vector3.Dot(soulImage.transform.position-Feet,cam.transform.up);
            EndingAssert($"Walk {trip} passes beside the house {Feet}, gap {gap}",endingWalkReached&&SoulInsideHome());
            DongbaLanguageCapture.Write(cam,endingCheckFolder+"/pass-"+trip+".png");
            yield return EndingWalk(ForestSpawn);
            yield return new WaitForSeconds(1.45f);
            EndingAssert($"Walk {trip} releases hearth space",endingWalkReached&&soulImage.gameObject.activeInHierarchy&&SoulInsideHome());
        }
        // Stage a crowd only in this separate visual check, never during the ending run.
        var pair=animals.Where(b=>b.root!=null&&b.health>0&&b.root.gameObject.activeInHierarchy).Take(2).ToArray();
        EndingAssert("Two animal fixtures available",pair.Length==2);
        if(pair.Length==2){
            var before=pair.Select(b=>b.root.position).ToArray();
            try{
                float elapsed=0;
                while(elapsed<.85f){
                    for(int i=0;i<2;i++)pair[i].root.position=HearthPosition+new Vector3(-1.14f-i*.98f,0,-.64f);
                    yield return new WaitForEndOfFrame();elapsed+=Time.deltaTime;
                }
                EndingAssert("Two visitors leave soul inside the house",SoulInsideHome());
                DongbaLanguageCapture.Write(cam,endingCheckFolder+"/pair.png");
            }finally{for(int i=0;i<2;i++)pair[i].root.position=before[i];}
        }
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
        var legacy=CaptureForestState();
        int originalCuts=legacy.beings.FindAll(t=>t.tree&&!t.archived&&t.life<=0&&!t.windBroken).Count;
        foreach(var t in legacy.beings)if(t.tree&&!t.archived&&t.life>0){t.life=0;t.windBroken=true;}
        RepairLegacyStorm(legacy);
        EndingAssert("Legacy wind wipe repaired without reviving axe cuts",legacy.beings.Exists(t=>t.tree&&t.life>0)&&legacy.beings.FindAll(t=>t.tree&&!t.archived&&t.life<=0).Count==originalCuts);
        int damage=damageCount;float start=Time.realtimeSinceStartup;var initialStumps=restorationStumps.ToArray();
        EndingAssert("Ordinary build has no narrative-preview flag",!NarrativePreview);
        EndingAssert("Entry preserves staged damage and original stump identities",damage>0&&initialStumps.Length>=2&&Balance<0&&IsRestorationPreviewRun);
        EndingAssert("Father absent; temporary animal aggression ends",!storyFatherRoot.gameObject.activeSelf&&animals.All(a=>!a.angry));
        StartEndingClip("01-return");yield return new WaitForSecondsRealtime(3);yield return PressStoryKey(Key.Enter);
        DongbaLanguageCapture.Write(cam,endingCheckFolder+"/soul-arrival.png");
        yield return new WaitForSecondsRealtime(2);
        EndingAssert("Ordinary build shows the silent empty home hold",restorationHomeHold&&!ManualStoryDialogueActive&&storyCurtain<.02f);
        yield return AddedWait(()=>ManualStoryDialogueActive,8);
        EndingAssert("Return survey reaches two lines",ManualStoryDialogueActive&&manualStoryLines.Length==2);
        yield return new WaitForSecondsRealtime(3);yield return PressStoryKey(Key.Enter);
        yield return new WaitForSecondsRealtime(3);yield return PressStoryKey(Key.Enter);
        yield return new WaitForSecondsRealtime(.5f);
        yield return CheckRestorationOffering(false,(ok,message)=>EndingAssert(message,ok));
        yield return new WaitForEndOfFrame();
        var glyphSpan=soulImage.transform.TransformVector(Vector3.up*soulImage.sprite.bounds.size.y);
        float projectedHeight=Mathf.Abs(Vector3.Dot(glyphSpan,cam.transform.up));
        Debug.Log($"Soul height in camera plane {projectedHeight}, world Y {soulImage.bounds.size.y}");
        EndingAssert("Soul stays inside house after axe",SoulInsideHome()&&soulPhase==SoulPhase.Resting&&soulImage.gameObject.activeInHierarchy&&projectedHeight>=1.2f&&projectedHeight<=1.32f);
        EndingAssert("Soul has independent depth and anchor",soulImage.transform.parent!=player&&soulImage.sortingOrder>playerImage.sortingOrder);
        DongbaLanguageCapture.Write(cam,endingCheckFolder+"/axe-resting.png");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--soul-crowd-check")>=0){
            yield return CheckSoulPassage();
            File.AppendAllText(endingCheckFolder+"/checks.txt",endingCheckPassed?"CROWD PASS\n":"CROWD FAIL\n");
            Application.Quit(endingCheckPassed?0:1);yield break;
        }
        EndingAssert("Bilingual goal is actionable and counts actual replants",RestorationObjective().Contains("0/2"));
        DongbaLanguage.Set(DongbaLocale.English,false);yield return null;EndingAssert("English progress uses E on PC",RestorationObjective().Contains("E  Replant"));DongbaLanguage.Set(DongbaLocale.Chinese,false);
        yield return FinishEndingClip();StartEndingClip("02-replant");
        int actions=0,replants=0;var visited=new HashSet<Being>();bool grewGradually=false;
        while(Balance<FlourishThreshold&&Time.realtimeSinceStartup-start<420){
            var candidates=plants.Where(b=>b.tree&&!b.editBusy&&(b.health<=0||!b.cultivated)&&b.home.x<RiverX(b.home.z)-2&&!visited.Contains(b)).OrderBy(b=>b.health>0).ThenBy(b=>Vector3.Distance(Feet,b.home)).ToArray();
            if(candidates.Length==0)break;var target=candidates[0];visited.Add(target);
            yield return EndingApproach(target);if(!endingWalkReached)continue;
            while(clock<target.careReady)yield return null;
            if(ManualStoryDialogueActive&&narrativeBeat==NarrativeBeat.None)yield return AdvanceHomewardDialoguePC(.45f);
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
        EndingAssert("Father waits in the house during care",soulPhase==SoulPhase.Resting&&soulImage.gameObject.activeInHierarchy&&SoulInsideHome());
        yield return EndingWalk(ForestSpawn);
        EndingAssert("Player walks back to the restored home without teleporting",Vector3.Distance(Feet,ForestSpawn)<6);
        yield return new WaitForEndOfFrame();
        EndingAssert("At home the visible objective asks to wait",narrativeBeat==NarrativeBeat.AwaitWildlife&&uiObjectivePanel.activeInHierarchy&&journeyObjective.text=="在家等候");
        DongbaLanguageCapture.Write(cam,endingCheckFolder+"/wait-home.png");
        DongbaLanguage.Set(DongbaLocale.English,false);
        EndingAssert("English wait objective",RestorationObjective().StartsWith("Wait at home"));
        DongbaLanguage.Set(DongbaLocale.Chinese,false);
        float deadline=Time.realtimeSinceStartup+45;
        while(!ManualStoryDialogueActive&&Time.realtimeSinceStartup<deadline)yield return ObserveFinale(.1f);
        EndingAssert("Visible growth finishes before ending",RestorationGrownReplants>=RestorationRequiredReplants);
        EndingAssert("Final line appears without a frozen or indefinite wait",ManualStoryDialogueActive&&journeyStage==JourneyStage.RestorationComplete);
        EndingAssert("Final greeting matches an animal actually in view",manualStoryLines!=null&&manualStoryLines[0]==RestorationClosingLine());
        File.AppendAllText(endingCheckFolder+"/checks.txt",$"INFO Wildlife: guided={restorationSeeded}; seen={RestorationWildlifeResponseCount}; {restorationReturnCheck}\n");
        int closingBalance=Balance,closingDamage=damageCount;
        EndingAssert("Six-line reflection precedes completion",manualStoryLines!=null&&manualStoryLines.Length==6&&!endingAcknowledged);
        foreach(var line in RestorationReflections){
            string raw=line.Substring(line.IndexOf(": ")+2);
            DongbaLanguage.Set(DongbaLocale.Chinese,false);bool translated=DongbaLanguage.Text(raw)!=raw;
            DongbaLanguage.Set(DongbaLocale.English,false);EndingAssert("Bilingual reflection: "+raw,translated&&DongbaLanguage.Text(raw)==raw);
        }
        DongbaLanguage.Set(DongbaLocale.Chinese,false);
        for(int line=0;line<6;line++){
            yield return ObserveFinale(line==0?5:4);
            if(line==5){
                yield return new WaitForEndOfFrame();
                var view=cam.WorldToViewportPoint(soulImage.transform.position);
                Debug.Log($"Soul viewport {view}, renderer {soulImage.isVisible}, ready {RestorationReadyToClose}, balance {Balance}, grown {RestorationGrownReplants}, ecology {ecologyVisual}");
                EndingAssert("Father answers only after full restoration",RestorationReadyToClose);
                EndingAssert("Father answers with soul portrait",forestSubtitles.PaperSpeakerGlyph==SoulGlyph);
                // Verify the rendered pixels, even when the player window is hidden.
                DongbaLanguageCapture.Write(cam,endingCheckFolder+"/soul-peace.png");
                var control=endingCheckFolder+"/hearth-control.png";
                bool wasOff=soulImage.forceRenderingOff;
                try { soulImage.forceRenderingOff=true; DongbaLanguageCapture.Write(cam,control); }
                finally { soulImage.forceRenderingOff=wasOff; }
                var shown=new Texture2D(2,2);var hidden=new Texture2D(2,2);
                shown.LoadImage(File.ReadAllBytes(endingCheckFolder+"/soul-peace.png"));
                hidden.LoadImage(File.ReadAllBytes(control));
                int changed=0,below=0,above=0;
                int cx=Mathf.RoundToInt(view.x*shown.width),cy=Mathf.RoundToInt(view.y*shown.height);
                for(int x=Mathf.Max(0,cx-80);x<Mathf.Min(cx+80,shown.width);x++)
                    for(int y=Mathf.Max(0,cy-60);y<Mathf.Min(cy+60,shown.height);y++)
                        if(Mathf.Abs(shown.GetPixel(x,y).grayscale-hidden.GetPixel(x,y).grayscale)>.16f){changed++;if(y<cy-4)below++;if(y>cy+4)above++;}
                Destroy(shown);Destroy(hidden);
                Debug.Log($"Soul pixels visible at hearth: {changed}, above {above}, below {below}");
                EndingAssert("Both halves of soul visible above paper",above>45&&below>45&&soulImage.bounds.min.y>0);
                EndingAssert("Soul in view for final reply",changed>400&&soulImage.color.a>.9f&&view.z>0&&view.x>.04f&&view.x<.96f&&view.y>.2f&&view.y<.96f);
            }
            EndingAssert("Reflection waits for input, line "+(line+1),ManualStoryDialogueActive&&!endingAcknowledged);
            yield return PressStoryKey(Key.Enter);
        }
        EndingAssert("Final reflection leads to silent living hold",narrativeBeat==NarrativeBeat.RenewedForest&&!endingAcknowledged);
        yield return ObserveFinale(2.4f);
        EndingAssert("Soul rises and fades after reply",soulImage.color.a>0&&soulImage.color.a<.9f);
        DongbaLanguageCapture.Write(cam,endingCheckFolder+"/soul-release.png");
        yield return ObserveFinale(2.8f);
        EndingAssert("Father departs before completion",soulPhase==SoulPhase.Departed&&!soulImage.gameObject.activeSelf);
        EndingAssert("Six visible animals circle in finale",finaleVisiblePeak==6&&circleAnimals.Count<=6);
        EndingAssert("Finale animals actually walk while reflecting",finaleTravel>10&&finaleDialogueTravel>10);
        EndingAssert("Circle animals preserve ground separation",finaleMinimumSpacing>=.88f);
        EndingAssert("Celebration never awards ecology or damage",Balance==closingBalance&&damageCount==closingDamage);
        File.AppendAllText(endingCheckFolder+"/checks.txt",$"INFO Finale: visiblePeak={finaleVisiblePeak}; travel={finaleTravel:F2}; dialogueTravel={finaleDialogueTravel:F2}; minSpacing={finaleMinimumSpacing:F3}\n");
        EndingAssert("Ending reaches a completion choice",endingAcknowledged);
        EndingAssert("Completion preserves living simulation",Time.timeScale>.99f);
        if(endingCapture==null)DongbaLanguageCapture.Write(cam,endingCheckFolder+"/completion.png");
        yield return new WaitForSecondsRealtime(3);
        DongbaInterface.Instance.Open(DongbaInterface.Page.ReturnTitle);EndingAssert("Return-to-title confirmation still pauses safely",Time.timeScale==0);DongbaInterface.Instance.Back();EndingAssert("Cancelling title return restores the living completion choice",DongbaInterface.EndingModalOpen&&Time.timeScale>.99f);
        yield return PressStoryKey(Key.Escape);yield return new WaitForSecondsRealtime(.3f);
        var was=Feet;EndingKeys(Key.D);yield return new WaitForSecondsRealtime(.45f);EndingKeys();yield return null;
        EndingAssert("Continue exploring releases movement without resetting nature",Vector3.Distance(was,Feet)>.2f&&IsRestorationEnding&&Balance>=FlourishThreshold);
        yield return new WaitForSecondsRealtime(2);yield return FinishEndingClip();
        // Off-camera regression of the reflection itself, not a second simulated ending.
        narrativeClosingDialogue=true;BeginManualStoryDialogue(RestorationClosingLines(),()=>narrativeClosingDialogue=false);
        yield return new WaitForSecondsRealtime(1);yield return PressStoryKey(Key.Escape);yield return null;
        float pausedClock=clock;int pausedLine=manualStoryIndex;
        yield return new WaitForSecondsRealtime(.6f);
        EndingAssert("Pause during reflection freezes world and preserves line",DongbaInterface.GameplayBlocked&&Time.timeScale==0&&Mathf.Abs(clock-pausedClock)<.001f&&manualStoryIndex==pausedLine);
        yield return PressStoryKey(Key.Escape);yield return new WaitForSecondsRealtime(.6f);
        EndingAssert("Resume keeps the same reflection and living world",!DongbaInterface.GameplayBlocked&&ManualStoryDialogueActive&&manualStoryIndex==pausedLine&&clock>pausedClock+.2f);
        DongbaLanguage.Set(DongbaLocale.English,false);AdvanceManualStoryDialogue();AdvanceManualStoryDialogue();yield return new WaitForSecondsRealtime(3);
        DongbaLanguageCapture.Write(cam,endingCheckFolder+"/reflection-english.png");
        SkipCurrentSegment();yield return null;DongbaLanguage.Set(DongbaLocale.Chinese,false);
        // Independent edge fixtures below are not included in the demonstration.
        RestartRun();fatherIntroActive=false;ResetForestSubtitles();storyOpeningState=StoryOpeningState.Off;
        openingAxeTaken=true;var animal=animals[0];
        for(int hits=animal.health;hits>0;hits--)ApplyEcologyHit(animal);
        EndingAssert("Animal fixture applies actual damage",animal.health==0&&damageCount>0);animals[1].angry=true;int treeCount=plants.Count;
        BeginRestorationEnding();int kept=damageCount;EndingAssert("Animal-only damage does not fabricate stumps",RestorationRequiredReplants==0&&plants.Count==treeCount&&!animals[1].angry);
        SkipCurrentSegment();yield return null;yield return null;
        EndingAssert("Skip only ends arrival and waits for soul burial; no score awarded",RestorationOfferingActive&&!ForestCareAvailable&&damageCount==kept&&careCount==0&&!ManualStoryDialogueActive);
        EndingAssert("No-stump goal points at caring for life, not absent stumps",!RestorationObjective().Contains("树桩")&&!RestorationObjective().Contains("stump"));
        yield return PressStoryKey(Key.R);yield return new WaitForSecondsRealtime(.2f);EndingAssert("Restart requires confirmation",IsRestorationEnding&&DongbaInterface.GameplayBlocked);DongbaInterface.Instance.Close();RestartFromInterface();yield return null;
        EndingAssert("Confirmed restart clears all ending state",!IsRestorationEnding&&restorationStumps.Count==0&&!RestorationWildlifeInFlight&&Balance==0&&!endingAcknowledged);
        EndingAssert("Restart restores ordinary three-animal circle",CircleCapacity==3&&circleAnimals.Count==0&&finaleCircleBlend==0);
        // Explicit skip must end the current reflection, without replaying recovery or scoring it.
        fatherIntroActive=false;ResetForestSubtitles();storyOpeningState=StoryOpeningState.Off;journeyStage=JourneyStage.RestorationComplete;
        narrativeClosingDialogue=true;BeginManualStoryDialogue(RestorationClosingLines(),()=>{narrativeClosingDialogue=false;StartNarrativeBeat(NarrativeBeat.RenewedForest);});
        soulPhase=SoulPhase.Resting;burialAge=1.55f;EnsureStoryHome();UpdateSoulPose();
        int scoreBeforeSkip=Balance;SkipCurrentSegment();yield return null;
        EndingAssert("Skipping the last farewell releases the soul from the house",soulPhase==SoulPhase.Departed&&!soulImage.gameObject.activeSelf);
        EndingAssert("Skip completes reflection cleanly without ecology changes",!ManualStoryDialogueActive&&!narrativeClosingDialogue&&!NarrativeInputLocked&&Balance==scoreBeforeSkip);
        SetStoryModeEnabled(false);RestartRun();yield return null;
        EndingAssert("Sandbox retains its original three orbiters",!IsRestorationEnding&&CircleCapacity==3);
        EndingKeys();File.AppendAllText(endingCheckFolder+"/checks.txt","RESULT "+(endingCheckPassed?"PASS":"FAIL")+"\n");Application.Quit(endingCheckPassed?0:1);
    }
}}
