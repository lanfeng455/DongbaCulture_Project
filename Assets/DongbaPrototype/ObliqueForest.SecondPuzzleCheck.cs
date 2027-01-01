using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Ivan.Puzzle;
using Ivan.Diorama;
using Ivan.Scroll;

namespace DongbaPrototype { public partial class ObliqueForest {
    static bool ClickMemoryArea(string name){
        var target=GameObject.Find("Memory manuscript/Journey/"+name);
        var system=UnityEngine.EventSystems.EventSystem.current;
        if(target==null||system==null)return false;
        var box=(RectTransform)target.transform;
        var data=new UnityEngine.EventSystems.PointerEventData(system){
            position=RectTransformUtility.WorldToScreenPoint(null,box.TransformPoint(box.rect.center))
        };
        var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        system.RaycastAll(data,hits);
        return hits.Count>0 && hits[0].gameObject==target &&
            UnityEngine.EventSystems.ExecuteEvents.Execute(target,data,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
    }
    static bool SecondResetCheck=>Array.IndexOf(Environment.GetCommandLineArgs(),"--second-puzzle-reset-check")>=0;
    static string SecondCheckFolder=>"Verification/second-puzzle-20261123/"+(SecondResetCheck?"reset-runtime":"runtime");
    bool secondChecksPassed=true;
    [Serializable] sealed class MemoryFixture { public int mask; }
    static bool MemoryRouteCheck=>Array.IndexOf(Environment.GetCommandLineArgs(),"--memory-route-check")>=0;
    static object SecondField(object target,string name)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)?.GetValue(target);
    void SecondAssert(bool ok,string message){secondChecksPassed&=ok;File.AppendAllText(SecondCheckFolder+"/checks.txt",(ok?"PASS ":"FAIL ")+message+"\n");Debug.Log((ok?"PASS ":"FAIL ")+message);}
    IEnumerator SecondShot(string name){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(SecondCheckFolder+"/"+name+".png",image.EncodeToPNG());Destroy(image);}
    IEnumerator SecondWait(Func<bool> ready,float timeout){float until=Time.realtimeSinceStartup+timeout;while(!ready()&&Time.realtimeSinceStartup<until)yield return null;}
    IEnumerator SecondAdvance(Keyboard keyboard,float seconds){
        float end=Time.realtimeSinceStartup+seconds;
        while(Time.realtimeSinceStartup<end){
            DialogueDisplay.Instance?.CompleteCurrentLine();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return new WaitForSeconds(.18f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));yield return new WaitForSeconds(.08f);
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
    }
    // Set up the end of the puzzle, not its result: the actual controller must still
    // walk through the opened stones and invoke the scene's player-driven exit.
    void PreparePuzzleExitForVerification(PuzzleDirectorBase puzzle){
        foreach(var sequence in FindObjectsByType<StorySequencePlayer>(FindObjectsSortMode.None))if(sequence.gameObject.scene==puzzle.gameObject.scene)sequence.enabled=false;
        foreach(var tripwire in FindObjectsByType<StoryTripwire>(FindObjectsSortMode.None))if(tripwire.gameObject.scene==puzzle.gameObject.scene)tripwire.enabled=false;
        DialogueDisplay.Instance?.HideDialogue();
        var actor=FindFirstObjectByType<DioramaPlayerController>();
        if(actor!=null){actor.ClearAutoMoveInput();actor.SetStageMovementLock(false);var p=new Vector3(88,0,0);var body=actor.GetComponent<Rigidbody>();if(body!=null){body.linearVelocity=Vector3.zero;body.position=p;}actor.transform.position=p;Physics.SyncTransforms();}
        FindFirstObjectByType<ScrollPlayDirector>()?.SetMode(ScrollPlayDirector.PlayMode.Manual);
    }
    IEnumerator WalkSolvedPuzzleExitForVerification(PuzzleDirectorBase puzzle,Keyboard keyboard){
        var exit=puzzle.GetComponent<Puzzle1ExitJourney>();if(exit==null)yield break;
        yield return SecondWait(()=>exit.ExitReady,12);
        yield return SecondAdvance(keyboard,.8f);
        yield return SecondWait(()=>exit.AwaitingPickup||exit.WhiteStoneReceived,15);
        if(exit.AwaitingPickup){
            var actor=FindFirstObjectByType<DioramaPlayerController>().GetComponent<Rigidbody>();
            var from=actor.position;
            PutBody(actor,exit.Gift.position);yield return new WaitForFixedUpdate();yield return null;
            yield return SecondAdvance(keyboard,1.8f);
            PutBody(actor,from);
        }
        float deadline=Time.time+9;
        while(exit!=null&&!exit.HasExited&&Time.time<deadline){keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return null;}
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
    }
    int capturedJournalEntries;
    IEnumerator CaptureJournalEntries(){
        capturedJournalEntries=0;
        MemoryScroll book=null;
        int stage=0;
        for(int id=0;id<5;){
            yield return null;
            if(!book || book.gameObject.scene!=SceneManager.GetActiveScene()){
                book=FindFirstObjectByType<MemoryScroll>();
                if(!book)continue;
            }
            if((int)SecondField(book,"pendingSign")!=id)continue;
            float elapsed=(float)SecondField(book,"age");
            var ink=(CanvasGroup)SecondField(book,"traceFade");
            var wash=(UnityEngine.UI.Image)SecondField(book,"wash");
            float pause=.45f;
            if(id==1 && stage==0 && elapsed>=.24f){
                SecondAssert(ink.alpha<.02f,"Quiet beat before fox ink");
                stage++;
                yield return SecondShot("fox-quiet");
                continue;
            }
            if(id==1 && stage==1 && elapsed>=.68f){
                SecondAssert(ink.alpha>.05f && ink.alpha<.95f,"Fox ink develops gradually");
                stage++;
                yield return SecondShot("fox-rising");
                continue;
            }
            if(elapsed<pause+.58f)continue;
            SecondAssert(ink.alpha>.98f && wash && wash.enabled && !wash.raycastTarget &&
                wash.color.a>.89f && wash.color.a<.94f,"Full ink against softened scene "+(MemoryScroll.Sign)id);
            var trace=(RectTransform)SecondField(book,"trace");
            var center=RectTransformUtility.WorldToScreenPoint(null,trace.position);
            var task=wash.transform.parent.Find("Current objective").GetComponent<CanvasGroup>();
            SecondAssert(Vector2.Distance(center,new Vector2(Screen.width*.5f,Screen.height*.5f))<2 &&
                Mathf.Abs(trace.localScale.x-1.6f)<.01f && (!task.gameObject.activeSelf || task.alpha<.01f),
                "Centered full-size sign with quiet objective "+(MemoryScroll.Sign)id);
            SecondAssert(trace.gameObject.activeInHierarchy && book.Mask==96+(1<<id)-1,
                "Visible before journal entry "+(MemoryScroll.Sign)id);
            if(id==(int)MemoryScroll.Sign.Pick){
                var pan=FindFirstObjectByType<Beat6CameraTransition>();
                SecondAssert(MemoryScroll.SquirrelPause!=null && pan!=null && !(bool)SecondField(pan,"birdTransitionPlayed") && !CurrentSceneSkip.Executing,"Pick visible at squirrel before the bird camera starts");
            }
            SecondAssert(DongbaStoryBgm.Ensure(this).Hearing(id),"Chapter music "+id);
            yield return SecondShot("journal-"+(MemoryScroll.Sign)id);
            if(id==1){
                while(book && (int)SecondField(book,"pendingSign")==id && (float)SecondField(book,"age")<1.94f)yield return null;
                SecondAssert(book && wash && wash.color.a<.32f && ink.alpha>0 && trace.localScale.x<1f,"Fox scene returns during flight");
                yield return SecondShot("fox-return");
            }
            capturedJournalEntries=++id;
        }
    }
    IEnumerator CaptureSoulShot(string tag){
        yield return new WaitForEndOfFrame();
        SecondAssert(playerImage.enabled&&playerImage.isVisible&&!playerImage.forceRenderingOff&&playerImage.sortingOrder==k_reelActorSortingOrder&&playerImage.color.a>.95f,"Gaolequ drawn in front of backdrop at "+tag);
        DongbaLanguageCapture.Write(cam,SecondCheckFolder+"/"+tag+".png");
    }
    IEnumerator CheckSecondPuzzle(){
        Application.runInBackground=true;
        Directory.CreateDirectory(SecondCheckFolder);File.WriteAllText(SecondCheckFolder+"/checks.txt","");
        Application.logMessageReceived+=(message,stack,type)=>{if(type==LogType.Exception||type==LogType.Error)SecondAssert(false,"Runtime error: "+message);};
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        yield return new WaitForSeconds(1);Screen.SetResolution(1598,898,false);yield return new WaitForSeconds(.2f);Screen.SetResolution(1600,900,false);
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--shu-route-check")>=0){
            DongbaLanguage.Set(DongbaLocale.Chinese,false);
            using var scope=DongbaLocalSave.BeginVerificationScope(Path.GetFullPath(Path.Combine(SecondCheckFolder,"saves-"+Guid.NewGuid().ToString("N"))));
            var variant=Array.Find(Environment.GetCommandLineArgs(),arg=>arg.StartsWith("--exchange-mask="));
            if(variant!=null && int.TryParse(variant.Substring("--exchange-mask=".Length),out int sample)){
                SecondAssert(DongbaLocalSave.Save("memories",new MemoryFixture{mask=sample}),"Isolated chapter sample "+sample);
                yield return ResumeStoryChapter(6);
                SecondAssert(SceneManager.GetActiveScene().name==NativeBeatExit.ShuScene,"Direct fifth hill entry");
                if(secondChecksPassed)yield return VerifyShu(SecondAssert,SecondShot);
                InputSystem.RemoveDevice(keyboard);
                Application.Quit(secondChecksPassed?0:1);
                yield break;
            }
            if(MemoryRouteCheck){
                SecondAssert(DongbaInterface.OutputLevel(false,false,.42f,false)==0,"Unfocused player silences output");
                SecondAssert(DongbaInterface.OutputLevel(true,false,.42f,false)==.42f,"Focus restores chosen level");
                SecondAssert(DongbaInterface.OutputLevel(true,true,.42f,false)==0,"Focus respects mute");
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--silent-check")>=0)
                    SecondAssert(AudioListener.volume==0,"Silent test starts with zero listener volume");
                SetStoryModeEnabled(true);RestartRun();SkipOpeningForVerification();fatherNextSwing=9999;
                yield return new WaitForSeconds(.35f);
                var witnesses=new[]{"两条蛇","白狐","黑熊","松鼠","神鸟"};
                for(int i=0;i<witnesses.Length;i++){
                    string reply=MemoryScroll.Reply(1<<i,true);
                    SecondAssert(reply.Contains(witnesses[i]) && !reply.Contains("记得。记得。") &&
                        !string.IsNullOrWhiteSpace(MemoryScroll.Reply(1<<i,false)),"Single witness "+witnesses[i]);
                }
                for(int mask=0;mask<128;mask++){
                    int a=MemoryScroll.Group(mask,0),b=MemoryScroll.Group(mask,1);
                    if((a&b)!=0 || (a|b)!=(mask&31) || (a==0 && b!=0))SecondAssert(false,"Bad grouping "+mask);
                }
                var accusation=new ForestDialogueGraph.Node{id="shu_accusation",speaker="Shu",zh="original"};
                foreach(int deeds in new[]{0,32,64,96}){
                    var question=HuntAccusation(accusation,deeds);
                    SecondAssert(deeds==0?question==accusation:question!=accusation && !string.IsNullOrEmpty(question.en) && !string.IsNullOrEmpty(question.zh),"Capture variant "+deeds+": "+question.zh);
                    SecondAssert((MemoryScroll.Group(deeds|31,0)|MemoryScroll.Group(deeds|31,1))==31,"Only journey signs in groups "+deeds);
                }
                var tree=plants.Find(a=>a.tree&&a.health>0);
                var prey=animals.Find(a=>a.health>0);
                var fatherPrey=animals.Find(a=>a!=prey && a.health>0);
                fatherPrey.health=1;
                for(int n=0;n<2;n++)ApplyFatherLightHit(fatherPrey);
                SecondAssert(fatherPrey.health==0 && openingDeeds==0 && openingScroll!=null && openingScroll.Mask==0,"Father's hunt adds supplies only");
                tree.health=2;prey.health=1;
                ApplyEcologyHit(tree,true);
                SecondAssert(openingScroll!=null && openingScroll.Mask==0,"First blow leaves the scroll blank");
                ApplyEcologyHit(tree,true);
                yield return new WaitForSeconds(.8f);
                yield return SecondShot("memory-fell");
                SecondAssert(openingScroll!=null && openingScroll.Mask==32,"Felled tree writes one sign");
                ApplyEcologyHit(prey,true);
                yield return new WaitForSeconds(.5f);
                yield return SecondShot("memory-hunt");
                var flight=(RectTransform)SecondField(openingScroll,"trace");
                SecondAssert(flight.gameObject.activeInHierarchy && Array.TrueForAll(flight.GetComponentsInChildren<UnityEngine.UI.Graphic>(true),g=>g is UnityEngine.UI.RawImage) && flight.childCount==2,"Only ink is drawn during collection");
                float distance=Vector2.Distance(flight.anchoredPosition,new Vector2(29.5f,-25.5f));
                yield return new WaitForSeconds(.55f);
                yield return SecondShot("memory-flight");
                SecondAssert(Vector2.Distance(flight.anchoredPosition,new Vector2(29.5f,-25.5f))<distance,"Ink moves toward scroll");
                yield return new WaitForSeconds(.48f);
                SecondAssert(!flight.gameObject.activeSelf,"Ink clears after reaching scroll");
                yield return PressStoryKey(Key.G);
                yield return new WaitForSecondsRealtime(.35f);
                yield return SecondShot("memory-open");
                SecondAssert(Time.timeScale==0 && DongbaInterface.GameplayBlocked,"Reading pauses the world");
                yield return PressStoryKey(Key.LeftArrow);
                yield return new WaitForSecondsRealtime(.32f);
                yield return SecondShot("memory-previous");
                DongbaLanguage.Set(DongbaLocale.English,false);
                yield return new WaitForSecondsRealtime(.35f);
                yield return SecondShot("memory-english");
                DongbaLanguage.Set(DongbaLocale.Chinese,false);
                SecondAssert(openingScroll!=null && openingScroll.IsOpen,"G opens the scroll once");
                yield return PressStoryKey(Key.G);
                yield return new WaitForSecondsRealtime(.3f);
                SecondAssert(openingScroll!=null && !openingScroll.IsOpen && Time.timeScale>0,"G closes and resumes");
                yield return PressStoryKey(Key.G);
                yield return PressStoryKey(Key.Escape);
                yield return new WaitForSecondsRealtime(.15f);
                SecondAssert(!openingScroll.IsOpen && Time.timeScale>0 && !DongbaInterface.GameplayBlocked,"Escape returns to gameplay");
                yield return PressStoryKey(Key.G);
                yield return new WaitForSecondsRealtime(.3f);
                SecondAssert(!ClickMemoryArea("Read 0") && ClickMemoryArea("Read 5"),"Only recorded entries can be clicked");
                yield return new WaitForSecondsRealtime(.3f);
                yield return SecondShot("memory-opening-only");
                SecondAssert(!DongbaStoryBgm.Ensure(this).Previewing && ClickMemoryArea("Listen"),"Click to hear felling, no automatic preview");
                yield return new WaitForSecondsRealtime(.4f);
                SecondAssert(DongbaStoryBgm.Ensure(this).Hearing(5),"Felling page music");
                SecondAssert(ClickMemoryArea("Close"),"Pointer returns from manuscript");
                if(openingScroll.IsOpen)yield return PressStoryKey(Key.G);
                yield return new WaitForSecondsRealtime(.25f);
                SecondAssert(!openingScroll.IsOpen && Time.timeScale>0,"Pointer exit restores time");
                SecondAssert(openingDeeds==96,"Current hunt remembers both actions");
                var saved=DongbaLocalSave.Load<MemoryFixture>("memories");
                SecondAssert(saved!=null && saved.mask==96,"Opening pair persisted");
                SecondAssert(DongbaLocalSave.Save("memories",new MemoryFixture{mask=99}),"Four-entry journal fixture");
                openingScroll.ResetOpening();
                yield return PressStoryKey(Key.G);
                yield return new WaitForSecondsRealtime(.5f);
                SecondAssert((int)SecondField(openingScroll,"selected")==1 && !ClickMemoryArea("Read 2") &&
                    !ClickMemoryArea("Read 3") && !ClickMemoryArea("Read 4"),"Fox page excludes future chapters");
                SecondAssert(!DongbaStoryBgm.Ensure(this).Previewing && ClickMemoryArea("Listen"),"Click fox music");
                yield return new WaitForSecondsRealtime(.4f);
                yield return SecondShot("journal-fox");
                SecondAssert(DongbaStoryBgm.Ensure(this).PlayingCue(MusicScene.Page)&&DongbaStoryBgm.Ensure(this).Hearing(1),"Page plays fox music");
                yield return PressStoryKey(Key.RightArrow);
                SecondAssert((int)SecondField(openingScroll,"selected")==5,"Next wraps to first recorded page");
                yield return PressStoryKey(Key.Escape);
                yield return new WaitForSecondsRealtime(.25f);
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--journal-reader-check")>=0){
                    SecondAssert(DongbaLocalSave.Save("memories",new MemoryFixture{mask=127}),"All seven page fixture");
                    openingScroll.ResetOpening();
                    var music=DongbaStoryBgm.Ensure(this);
                    SecondAssert(!Resources.Load<AudioClip>("Audio/StoryBgm/shu_vocal"),"No vocal asset in the player");
                    yield return new WaitForSecondsRealtime(1);
                    yield return PressStoryKey(Key.G);
                    yield return new WaitForSecondsRealtime(.4f);
                    var beforePage=music.CurrentCue;
                    SecondAssert(beforePage!=MusicScene.Echo && music.PlayingCue(beforePage) && !music.Previewing,"Journal keeps scene music until click");
                    var source=(AudioSource)SecondField(music,"front");
                    float head=source.time;
                    for(int id=0;id<7;id++){
                        SecondAssert(ClickMemoryArea("Read "+id),"Turn to "+id);
                        yield return new WaitForSecondsRealtime(.36f);
                        SecondAssert(!music.Previewing && ClickMemoryArea("Listen"),"No autoplay, play "+id);
                        yield return new WaitForSecondsRealtime(.8f);
                        SecondAssert(music.Previewing && music.Hearing(id),"Heard "+id);
                        var preview=(AudioSource)SecondField(music,"preview");
                        float start=preview.time;
                        yield return new WaitForSecondsRealtime(.38f);
                        SecondAssert(preview.time>start && preview.volume>0 && !source.isPlaying,"Preview advances while world paused "+id);
                        if(id==2){
                            DongbaLanguage.Set(DongbaLocale.English,false);
                            yield return new WaitForSecondsRealtime(.35f);
                            yield return SecondShot("listen-en");
                            DongbaLanguage.Set(DongbaLocale.Chinese,false);
                            yield return null;
                            SecondAssert(ClickMemoryArea("Listen"),"Stop manually");
                            yield return new WaitForSecondsRealtime(.4f);
                            SecondAssert(!music.Previewing && source.isPlaying,"Music restored on stop");
                        }
                    }
                    yield return PressStoryKey(Key.Escape);
                    yield return new WaitForSecondsRealtime(.45f);
                    SecondAssert(!music.Previewing && music.PlayingCue(beforePage) && source.time>head && source.time<head+9,"Close restores instrumental playhead");
                    InputSystem.RemoveDevice(keyboard);Application.Quit(secondChecksPassed?0:1);yield break;
                }
                bool missingPick=Array.IndexOf(Environment.GetCommandLineArgs(),"--missing-pick-check")>=0;
                int fixtureMask=missingPick ? 127 & ~(1<<(int)MemoryScroll.Sign.Pick) : 127;
                SecondAssert(DongbaLocalSave.Save("memories",new MemoryFixture{mask=fixtureMask}),
                    missingPick?"Legacy journal missing only Pick":"Add five journey signs in isolated storage");
                openingScroll.ResetOpening();
                yield return new WaitForSecondsRealtime(.25f);
                yield return PressStoryKey(Key.G);
                yield return new WaitForSecondsRealtime(.3f);
                SecondAssert(ClickMemoryArea("Read 0"),"Read the collected snake memory");
                yield return new WaitForSecondsRealtime(.4f);
                yield return SecondShot("memory-snakes");
                SecondAssert(ClickMemoryArea("Listen"),"Play snake music");
                yield return new WaitForSecondsRealtime(.4f);
                SecondAssert(DongbaStoryBgm.Ensure(this).Hearing(0),"Snake page music");
                DongbaLanguage.Set(DongbaLocale.English,false);
                yield return new WaitForSecondsRealtime(.4f);
                yield return SecondShot("memory-snakes-en");
                DongbaLanguage.Set(DongbaLocale.Chinese,false);
                if(openingScroll.IsOpen)yield return PressStoryKey(Key.Escape);
                yield return new WaitForSecondsRealtime(.25f);
            }
            Debug.Log("Checking bird chapter jump");
            yield return ResumeStoryChapter(5);
            SecondAssert(string.IsNullOrEmpty(StoryLoadError),"Chapter load: "+StoryLoadError);
            if(secondChecksPassed){
                RescueFatherCutscene.OnVerificationMilestone=tag=>{
                    if(tag.StartsWith("soul-"))StartCoroutine(CaptureSoulShot(tag));
                };
                yield return VerifyAddedBeat(true,false,keyboard,SecondAssert,SecondShot);
                RescueFatherCutscene.OnVerificationMilestone=null;
            }
            SecondAssert(HomewardReelActive&&homewardLossSpoken&&!storyFatherRoot.gameObject.activeSelf&&soulPhase==SoulPhase.Carried&&soulImage!=null&&ManualStoryDialogueActive,"Soul speaks beside Gaolequ without a second reunion");
            yield return new WaitForSeconds(.5f);
            yield return CaptureSoulShot("shu-home");
            var handOffset=soulImage.transform.position-body.position;
            float span=playerImage.sprite.bounds.size.y*Mathf.Abs(body.localScale.y);
            SecondAssert(Mathf.Abs(Vector3.Dot(handOffset,cam.transform.up)/span-.44f)<.05f&&Mathf.Abs(Vector3.Dot(handOffset,cam.transform.right)/span+.585f)<.06f,"Soul beside outstretched hand on return scroll");
            SecondAssert(manualStoryLines.Length==5&&forestSubtitles.PaperSpeakerGlyph!=SoulGlyph,"Son calls first");
            yield return PressStoryKey(Key.Enter);
            yield return new WaitForSeconds(.4f);
            SecondAssert(manualStoryIndex==1&&forestSubtitles.PaperSpeakerGlyph==SoulGlyph,"Father answers with the soul glyph");
            yield return CaptureSoulShot("soul-answer");
            SkipCurrentSegment();
            yield return null;
            SecondAssert(!ManualStoryDialogueActive&&soulPhase==SoulPhase.Carried&&!HomewardInputLocked,"Skip releases travel without losing soul");
            float westUntil=Time.realtimeSinceStartup+42;
            while(HomewardReelActive&&!HomewardForestWalk&&Time.realtimeSinceStartup<westUntil){EndingKeys(Key.A);yield return null;}
            EndingKeys();yield return null;
            SecondAssert(HomewardForestWalk&&soulImage!=null&&soulImage.isVisible&&!storyFatherRoot.gameObject.activeSelf,"Soul crosses into forest with Gaolequ "+Feet);
            DongbaLanguageCapture.Write(cam,SecondCheckFolder+"/soul-walk.png");
            if(HomewardForestWalk){
                var returnSky=pollutionSky;
                SecondAssert(returnSky && returnSky.isActiveAndEnabled && returnSky.color.a>.1f && Mathf.Approximately(returnSky.color.a,PollutionSkyPeak) && !IsRestorationEnding && pollutionPhantoms.Count==0,"Forest already dark before the hearth, no early restoration");
                yield return SecondShot("return-dark");
                var standingBefore=plants.FindAll(t=>t.tree&&t.health>0);
                yield return WalkHomeFromExitForCheck(false,SecondAssert);
                int fallen=standingBefore.FindAll(t=>t.health<=0).Count;
                SecondAssert(fallen==homewardBreaks&&fallen>0&&fallen<=2,"Trail wind breaks "+fallen+" of "+standingBefore.Count+" trees");
                SecondAssert(IsRestorationEnding,"Reached hearth on foot "+Feet);
                SecondAssert(returnSky && pollutionSky==returnSky && pollutionSky.color.a>.1f,"Same sky remains at hearth");
                if(IsRestorationEnding){
                    yield return AddedWait(()=>ManualStoryDialogueActive,8);
                    yield return AdvanceHomewardDialoguePC(.5f);
                    yield return new WaitForSecondsRealtime(.35f);
                    yield return CheckRestorationOffering(false,SecondAssert);
                    SecondAssert(standingBefore.FindAll(t=>t.health<=0).Count==fallen,"No trees lost during hearth ritual");
                    var hearthScore=DongbaStoryBgm.Ensure(this);
                    var ecologyCue=ForestMusic();
                    SecondAssert(hearthScore.CurrentCue==MusicScene.Loss,"Hearth cue holds until forest settles: "+hearthScore.CurrentCue);
                    // The ecology conductor requires 1.4 s of stable mood after setting down the axe.
                    yield return AddedWait(()=>hearthScore.PlayingCue(ecologyCue),3);
                    SecondAssert(hearthScore.PlayingCue(ecologyCue) && ecologyCue==ForestMusic(),"Live forest score after offering: "+hearthScore.CurrentCue+" expected "+ecologyCue);
                    if(MemoryRouteCheck){
                        yield return new WaitForSecondsRealtime(1.1f);
                        yield return SecondShot("memory-home");
                        bool forestOnly=pollutionPhantoms.Count>0;
                        foreach(var phantom in pollutionPhantoms)
                            forestOnly&=phantom.image && (phantom.image.sprite==pollutionCutSpriteCache ||
                                phantom.image.sprite==pollutionHuntSpriteCache || phantom.image.sprite==pollutionSowSpriteCache);
                        SecondAssert(ShownToShu==31 && forestOnly,"Only forest glyphs visible, five deliveries still recorded");
                        DongbaStorySave.Invalidate();
                        SecondAssert(DongbaStorySave.Read()?.Find(DongbaStorySave.RestorationNode)?.shownToShu==31,"Automatic home checkpoint records all five signs");
                        ShownToShu=0;
                        yield return ResumeStoryChapter(DongbaStorySave.RestorationNode);
                        yield return new WaitForSecondsRealtime(.6f);
                        SecondAssert(DongbaStoryBgm.Ensure(this).CurrentCue==ForestMusic(),"Scene score after home reload");
                        SecondAssert(ShownToShu==31 && string.IsNullOrEmpty(StoryLoadError),"Resume restores the five signs from disk");
                    }
                }
            }
            InputSystem.RemoveDevice(keyboard);Application.Quit(secondChecksPassed?0:1);yield break;
        }
        // Exercise the real scroll store across scene unloads, never the player's folder.
        using var journeyScope=DongbaLocalSave.BeginVerificationScope(Path.GetFullPath(Path.Combine(SecondCheckFolder,"journey-"+Guid.NewGuid().ToString("N"))));
        yield return VerifyOpeningResources();
        SecondAssert(DongbaLocalSave.Load<MemoryFixture>("memories")?.mask==96,"Opening signs saved by two finishing hits");
        VerifyForestSegmentSkip(SecondAssert);
        DongbaLanguage.Set(DongbaLocale.Chinese,false);SetStoryModeEnabled(true);RestartRun();
        yield return null;yield return null;
        SecondAssert(storySkipButton!=null&&storySkipButton.gameObject.activeSelf,"Story skip button is visible in PC story mode");
        yield return SecondShot("skip-button");
        storySkipButton.onClick.Invoke();
        SecondAssert(journeyStage==JourneyStage.Hunting,"First skip click only asks for confirmation");
        storySkipButton.onClick.Invoke();yield return null;yield return null;
        SecondAssert(journeyStage==JourneyStage.Hunting&&!ManualStoryDialogueActive&&!fatherIntroActive&&Feet.x<0,"PC skip ends opening locally and leaves hunting playable");
        SecondAssert(!storySkipButton.gameObject.activeSelf,"Normal play hides the entire skip hit area and label");yield return SecondShot("skip-hidden-normal-play");
        JumpToDeveloperReel();yield return null;yield return null;
        SecondAssert(GameObject.Find("Stationary paper ground").GetComponent<Renderer>().forceRenderingOff&&!playerImage.forceRenderingOff,"PC reel hides the forest and keeps the actor visible");
        yield return SecondShot("skip-reel");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return SecondWait(()=>reelPortalHost.InLevel,45);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        SecondAssert(reelPortalHost.InLevel&&SceneManager.GetActiveScene().name=="Beat_2_Cleansing_Impurity","First three pages still enter the two-snakes level");
        if(!reelPortalHost.InLevel){Application.Quit(1);yield break;}
        yield return SecondWait(()=>CurrentSceneSkip.Available,6);
        SecondAssert(CurrentSceneSkip.Available,"Native introductory scene exposes current-segment skip");
        FindFirstObjectByType<CurrentSceneSkip>().Skip();
        yield return SecondWait(()=>!CurrentSceneSkip.Executing,15);
        var intro=FindFirstObjectByType<ScrollPlayDirector>();var introActor=FindFirstObjectByType<DioramaPlayerController>();
        SecondAssert(!CurrentSceneSkip.Executing&&Mathf.Abs(Time.timeScale-1)<.01f&&intro.HasFinished&&!introActor.CinematicActive,"Native skip completes authored introduction and restores normal control/time");
        SecondAssert(!FindFirstObjectByType<PuzzleDirectorBase>().IsCompleted&&introActor.transform.position.x<80&&reelPortalHost.InLevel,"Native skip leaves the snakes puzzle unsolved and does not enter future scenes");
        yield return VerifyFirstHillCruise();
        float firstProgress=JourneyReelProgress;
        var firstDirector=FindFirstObjectByType<PuzzleDirectorBase>();
        PreparePuzzleExitForVerification(firstDirector);yield return new WaitForSeconds(.35f);
        var curtain=FindFirstObjectByType<InkRevealCurtain>();
        SecondAssert(curtain!=null&&curtain.IsCovering&&Puzzle1Presentation.Blocks(firstDirector.gameObject.scene,new Vector3(96,0,0),.24f),"Unsolved exit remains locked without a visible paper curtain");
        SecondAssert(GameObject.Find("InkCurtainFront")==null&&GameObject.Find("InkCurtainBody")==null,"Puzzle floor has no generated dark ink seam or duplicate paper rectangle");
        yield return SecondShot("unsolved-exit-continuous-paper");
        yield return VerifySnakeGaze();
        SecondAssert(DongbaLocalSave.Load<MemoryFixture>("memories")?.mask==96,"Splitting alone does not record the snakes");
        // Integration fixture emits solving; exit itself is still driven by actual keyboard walking.
        typeof(PuzzleDirectorBase).GetMethod("CompletePuzzle",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(firstDirector,null);
        var firstExit=firstDirector.GetComponent<Puzzle1ExitJourney>();
        FindFirstObjectByType<SecondPuzzleCheckRunner>().StartCoroutine(CaptureJournalEntries());
        yield return new WaitForSeconds(.4f);
        SecondAssert(reelPortalHost.InLevel&&firstExit!=null&&!firstExit.HasExited&&!firstExit.ExitReady,"Solving snakes keeps player in level and starts exit reveal");
        yield return SecondWait(()=>firstExit!=null&&firstExit.ExitReady,12);
        SecondAssert(firstExit!=null&&firstExit.ExitReady&&firstExit.UpperStoneTravel>4&&firstExit.LowerStoneTravel>4,"Camera shows both gate stones moving aside before control returns");
        yield return SecondShot("00-opened-stones-player-control");
        var firstPlayer=FindFirstObjectByType<DioramaPlayerController>();float stillX=firstPlayer.transform.position.x;
        yield return new WaitForSeconds(1);
        SecondAssert(reelPortalHost.InLevel&&!firstExit.HasExited&&Mathf.Abs(firstPlayer.transform.position.x-stillX)<.1f,"Standing after solve does not trigger auto-walk or return");
        yield return SecondAdvance(keyboard,.65f);
        yield return WalkSolvedPuzzleExitForVerification(firstDirector,keyboard);
        SecondAssert(DongbaLocalSave.Load<MemoryFixture>("memories")?.mask==97,"Snake farewell records one sign");
        yield return SecondWait(()=>!reelPortalHost.IsBusy,25);
        SecondAssert(!reelPortalHost.InLevel&&JourneyReelNextDestinationIndex==1&&Mathf.Abs(JourneyReelProgress-firstProgress)<1,"Return preserves original reel position and advances route once");
        SecondAssert(journeyReelIndices[0]>=3,"Return shows continued original page, not page one");
        SecondAssert(Mathf.Abs(JourneyReelNextCheckpoint-JourneyReelReturnProgress-1810)<.1f,"Interlude is one page / 1810 pixels");
        yield return SecondShot("01-same-reel-return");yield return new WaitForSeconds(1);
        SecondAssert(!reelPortalHost.InLevel&&!reelPortalHost.IsBusy,"Standing still on reel does not auto-enter second level");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A));yield return new WaitForSeconds(.35f);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        SecondAssert(JourneyReelNextDestinationIndex==1&&!reelPortalHost.IsBusy,"Walking back cannot replay completed first checkpoint");
        float began=Time.realtimeSinceStartup;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
        yield return SecondWait(()=>reelPortalHost.IsBusy,12);float walkingSeconds=Time.realtimeSinceStartup-began;
        SecondAssert(walkingSeconds>1&&walkingSeconds<6,"Short player-controlled interlude: "+walkingSeconds.ToString("F2")+" seconds");
        yield return SecondWait(()=>reelPortalHost.InLevel,35);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        yield return VerifyAddedBeat(false,false,keyboard,SecondAssert,SecondShot);
        SecondAssert(DongbaLocalSave.Load<MemoryFixture>("memories")?.mask==99,"Fox recollection survived the chapter transition");
        SecondAssert(JourneyReelNextDestinationIndex==2&&reelPortalHost.InLevel,"Fox and feeding share one chapter without reel return");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return SecondWait(()=>reelPortalHost.InLevel,40);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        var puzzle=FindFirstObjectByType<Beat4Puzzle>();var controller=FindFirstObjectByType<DioramaPlayerController>();
        SecondAssert(reelPortalHost.InLevel&&SceneManager.GetActiveScene().name=="Beat_4 Bear and Pig"&&puzzle!=null,"Third checkpoint enters real bear / pig level");
        if(puzzle==null||controller==null){Application.Quit(1);yield break;}
        SecondAssert(puzzle.gameObject.scene==controller.gameObject.scene,"Puzzle and player belong to destination, not parked forest");
        SecondAssert(controller.BodyRenderer!=null&&!controller.BodyRenderer.forceRenderingOff&&controller.BodyRenderer.color.a>.95f,"New level actor is visible after camera handoff");
        SecondAssert(reelPortalHost.MaxReelUvError<.0001f,"Reel fades without being scaled");
        SecondAssert(reelPortalHost.LastPositionErrorPixels<3&&reelPortalHost.LastHeightErrorPixels<3,"New level actor position/size handoff is continuous");
        yield return SecondShot("02-new-level-entry");
        var display=DialogueDisplay.Instance;
        SecondAssert(display!=null&&display.Library.Count==29,"New scene owns the 29-line bilingual subtitle library");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return SecondWait(()=>display.IsPlaying,5);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        SecondAssert(display.IsPlaying,"Approaching animals triggers the real early encounter");
        display.CompleteCurrentLine();yield return new WaitForSeconds(.5f);string paused=display.SubtitleText.text;yield return new WaitForSeconds(1);
        SecondAssert(display.IsPlaying&&display.SubtitleText.text==paused,"New dialogue waits for Enter rather than skipping on timer");
        yield return SecondAdvance(keyboard,.28f);yield return SecondShot("03-new-dialogue-zh");
        DongbaLanguage.Set(DongbaLocale.English,false);display.CompleteCurrentLine();yield return new WaitForSeconds(.3f);
        SecondAssert(!string.IsNullOrWhiteSpace(display.SubtitleText.text)&&display.PaperSpeakerGlyph!=null,"English dialogue retains readable text and animal portrait");yield return SecondShot("04-new-dialogue-en");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);yield return SecondWait(()=>CurrentSceneSkip.Available,3);FindFirstObjectByType<CurrentSceneSkip>().Skip();yield return SecondWait(()=>!CurrentSceneSkip.Executing,15);SecondAssert(!display.IsPlaying&&!puzzle.IsSolved&&Time.timeScale==1,"Bear/pig conversation skip preserves unsolved puzzle and releases dialogue");
        if(SecondResetCheck){
            // Use the actual menu confirmation, with an independent runner surviving host disposal.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return null;yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());DongbaInterface.Instance.Confirm();
            yield return SecondWait(()=>reelPortalHost==null&&gameObject.activeInHierarchy&&!DongbaInterface.GameplayBlocked,20);
            SecondAssert(reelPortalHost==null&&!SceneManager.GetSceneByName("Beat_4 Bear and Pig").isLoaded&&!SceneManager.GetSceneByName("Beat_2_Cleansing_Impurity").isLoaded,"Restart menu unloads second puzzle and all parked levels");
            SecondAssert(gameObject.activeInHierarchy&&JourneyReelNextDestinationIndex==0&&JourneyReelNextScene=="Beat_2_Cleansing_Impurity"&&Time.timeScale==1,"Restart returns to first chapter and clears route state");
            yield return SecondShot("reset-to-opening");InputSystem.RemoveDevice(keyboard);Application.Quit(secondChecksPassed?0:1);yield break;
        }
        var rb=controller.GetComponent<Rigidbody>();rb.position=new Vector3(68,0,-7);Physics.SyncTransforms();yield return new WaitForFixedUpdate();
        // Fixture places actual physics bodies into authored trigger volumes; no solved flags are changed.
        var axeTransform=(Transform)SecondField(puzzle,"m_axe");var zone=(Beat4TriggerZone)SecondField(puzzle,"m_nutZone");
        var axeBody=axeTransform.GetComponent<Rigidbody>();var nutSphere=zone.GetComponent<SphereCollider>();
        axeBody.position=zone.transform.TransformPoint(nutSphere.center);axeBody.linearVelocity=Vector3.zero;Physics.SyncTransforms();
        yield return SecondAdvance(keyboard,3);
        var halves=(IList)SecondField(puzzle,"m_halves");
        SecondAssert(DongbaLocalSave.Load<MemoryFixture>("memories")?.mask==99,"Splitting fruit does not record a solved hill");
        SecondAssert(halves.Count==2,"Real axe/nut trigger splits fruit into two pushable halves");
        SecondAssert(puzzle.NutSplitFeedbackCount==1&&puzzle.NutSplitSoundReady,"Actual SplitNut plays one preloaded shell contact, after the halves appear");
        if(halves.Count!=2){yield return SecondShot("failed-fruit-split");Application.Quit(1);yield break;}
        var pushedHalf=(Transform)SecondField(halves[0],"Root");
        var pushedBody=pushedHalf.GetComponent<Rigidbody>();PutBody(pushedBody,new Vector3(58,pushedBody.position.y,-5));
        var pushedCollider=pushedHalf.GetComponent<DioramaObstacle>().Collider;
        var pushedGlyph=pushedHalf.GetComponentInChildren<SpriteRenderer>();var idleColour=pushedGlyph.color;
        PutBody(rb,new Vector3(pushedCollider.bounds.min.x-.4f,0,pushedCollider.bounds.center.z));
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return new WaitForSeconds(.7f);
        SecondAssert(pushedBody.position.x>58.05f&&Vector4.Distance(pushedGlyph.color,idleColour)>.15f,"Actual keyboard push moves chestnut and changes its ink colour");
        yield return SecondShot("chestnut-pushing");InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        PutBody(rb,new Vector3(55,0,-8));yield return new WaitForSeconds(.7f);
        SecondAssert(Vector4.Distance(pushedGlyph.color,idleColour)<.08f,"Chestnut restores its own ink after pushing stops");
        var beasts=(IList)SecondField(puzzle,"m_beasts");
        foreach(var animal in beasts){
            var adult=(Transform)SecondField(animal,"Root");
            float side=adult.name.Contains("野猪")?1:-1;
            var home=(Vector3)SecondField(animal,"Home");
            SecondAssert(home.z*side>0 && ((Vector3)SecondField(animal,"Anchor")).z*side>0 &&
                (((Vector3)SecondField(animal,"SideSpot")).z-home.z)*side>0,"Home, bump and retreat match white high / black low "+adult.name);
            int cubs=0;
            foreach(Transform sibling in adult.parent){
                if(!sibling.name.StartsWith(adult.name+"小弟"))continue;
                if(sibling.position.z*side>0)cubs++;
            }
            SecondAssert(cubs==(side>0?6:4),"Whole family on correct side "+adult.name);
        }
        for(int i=0;i<halves.Count;i++){
            var half=halves[i];
            var target=beasts[1-i];var targetZone=(Beat4TriggerZone)SecondField(target,"Zone");var sphere=targetZone.GetComponent<SphereCollider>();
            var root=(Transform)SecondField(half,"Root");var foodBody=root.GetComponent<Rigidbody>();
            foodBody.position=targetZone.transform.TransformPoint(sphere.center);foodBody.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return new WaitForFixedUpdate();yield return new WaitForSeconds(.25f);
            SecondAssert((bool)SecondField(target,"HasFood"),"Either chestnut half feeds the opposite beast");
            SecondAssert(!root.GetComponent<PushableRock>().IsPushHighlighted,"Delivered food stops being highlighted as a pushable object");
            SecondAssert(puzzle.FedBeastCount==i+1 && foodBody.isKinematic && (Transform)SecondField(target,"CarriedRoot")==root,"One serving per family, food follows its recipient");
            SecondAssert(display.IsPlaying,"Feeding starts the authored acknowledgement dialogue");
            display.CompleteCurrentLine();yield return SecondAdvance(keyboard,.2f);display.CompleteCurrentLine();yield return null;
            SecondAssert(display.SubtitleText.text.Contains(i==0?"够撑一阵子了。算我欠你个人情。":"够了。你小子，心肠不坏。"),"Correct beast responds to receiving chestnut");
            yield return SecondShot("fed-beast-"+i);yield return SecondAdvance(keyboard,1.8f);
        }
        yield return SecondWait(()=>puzzle.IsSolved,12);
        SecondAssert(puzzle.IsSolved&&!puzzle.IsJourneyCompleted&&reelPortalHost.InLevel,"Feeding both beasts opens path but does not prematurely leave before grain");
        yield return SecondShot("05-beasts-fed");
        var grainTripwire=(StorySequencePlayer)SecondField(puzzle,"m_grainSequence");
        rb.position=new Vector3(grainTripwire.transform.position.x+.35f,0,0);Physics.SyncTransforms();yield return new WaitForFixedUpdate();
        yield return SecondAdvance(keyboard,6);
        var grain=(GameObject)SecondField(puzzle,"m_grainObject");
        SecondAssert((bool)SecondField(puzzle,"m_grainDelivered")&&grain.activeSelf,"Authored giveaway graph delivers leaf");
        yield return new WaitForSeconds(2);
        SecondAssert(puzzle.GoldenGrainRenderer.sprite.name=="ChestnutLeaf" && grain.GetComponent<Collider>().enabled && !puzzle.HasGrain,"Dictionary leaf lands before pickup");
        yield return SecondShot("06-chestnut-leaf");
        rb.position=grain.transform.position;Physics.SyncTransforms();yield return new WaitForFixedUpdate();yield return new WaitForSeconds(.4f);
        SecondAssert((bool)SecondField(puzzle,"m_hasGrain")&&!puzzle.IsJourneyCompleted,"Pickup waits for closing dialogue before completing journey");
        float secondProgress=JourneyReelProgress;yield return SecondAdvance(keyboard,3);
        var feedingExit=controller.GetComponent<NativeBeatExit>();yield return SecondWait(()=>feedingExit.Ready,10);
        yield return new WaitForSeconds(.8f);
        SecondAssert(DongbaLocalSave.Load<MemoryFixture>("memories")?.mask==103,"Grain farewell records the chestnut");
        SecondAssert(puzzle.IsJourneyCompleted&&feedingExit.Ready&&reelPortalHost.InLevel&&!feedingExit.HasExited,"Collected grain and farewell open the path but never auto-return");
        yield return SecondShot("feeding-exit-ready");
        // Follow the open side of the central rock, using normal keyboard movement throughout.
        // A held D-only input deliberately runs into the stone at x=94; this is not an input lock.
        float exitDeadline=Time.realtimeSinceStartup+30;
        int walkLeg=0;
        while(reelPortalHost.InLevel&&!feedingExit.HasExited&&Time.realtimeSinceStartup<exitDeadline){
            keyboard.MakeCurrent();
            if(walkLeg==0&&rb.position.x>=90)walkLeg=1;
            if(walkLeg==1&&rb.position.z>=1.5f)walkLeg=2;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(walkLeg==1?Key.W:Key.D));yield return null;
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        if(!feedingExit.HasExited){
            Debug.Log("FEEDING EXIT BLOCKED position="+rb.position+" exit="+feedingExit.ExitX+" manual="+controller.IsWalkingEastManually+" cinematic="+controller.CinematicActive+" move="+SecondField(controller,"m_moveInput")+" stageLock="+SecondField(controller,"m_stageMovementLocked")+" auto="+SecondField(controller,"m_useAutoMoveInput")+" dialogue="+DialogueAdvanceInput.GameplayInputBlocked);
            yield return SecondShot("feeding-exit-blocked");SecondAssert(false,"Player must be able to walk to feeding exit");Application.Quit(1);yield break;
        }
        yield return SecondWait(()=>!reelPortalHost.IsBusy,25);
        Debug.Log("FEEDING RETURN bookmark="+JourneyReelReturnProgress+" current="+JourneyReelProgress+" before="+secondProgress+" index="+JourneyReelNextDestinationIndex);
        SecondAssert(!reelPortalHost.InLevel&&JourneyReelNextDestinationIndex==3&&Mathf.Abs(JourneyReelProgress-secondProgress)<1,"Second completion returns to the next continuous reel position");
        SecondAssert(!SceneManager.GetSceneByName("Beat_4 Bear and Pig").isLoaded,"Completed second level unloads cleanly");
        yield return SecondShot("07-continued-reel-after-grain");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return new WaitForSeconds(1);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        SecondAssert(!reelPortalHost.IsBusy&&JourneyReelProgress>secondProgress+200,"Player continues reel without repeating second level");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return SecondWait(()=>reelPortalHost.InLevel,40);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        SecondAssert(reelPortalHost.InLevel&&SceneManager.GetActiveScene().name=="Beat_5 Walkthrough Hills","Fourth checkpoint enters Beat 5 Walkthrough Hills cutscene");
        var beat5Director=FindFirstObjectByType<ScrollCutsceneDirector>();
        SecondAssert(beat5Director!=null&&beat5Director.IsRunning,"Beat 5 ScrollCutsceneDirector starts walking automatically");
        bool beat5Bilingual=DialogueDisplay.Instance!=null&&DialogueDisplay.Instance.Library!=null&&DialogueDisplay.Instance.Library.Count>=6;
        if(beat5Bilingual)foreach(var row in DialogueDisplay.Instance.Library.Entries)if(!string.IsNullOrWhiteSpace(row.chineseContent)&&string.IsNullOrWhiteSpace(row.content))beat5Bilingual=false;
        SecondAssert(beat5Bilingual,"Beat 5 Level 5 dialogue library has full bilingual EN/ZH lines");
        yield return new WaitForSeconds(2.8f);
        SecondAssert(DongbaAutoPlayIndicator.Visible,"Beat 5 displays bottom-right auto-play three-triangle indicator");
        yield return SecondShot("beat5-walk-start");
        // Advance to vignette trigger (x=74.8) to visually verify both halves of the hills reconciliation overlay.
        var beat5Actor=FindFirstObjectByType<DioramaPlayerController>();
        if(beat5Actor!=null)beat5Actor.TeleportToX(75.5f);
        yield return new WaitForSeconds(2.5f);
        yield return SecondShot("beat5-overlay-vignette");
        yield return new WaitForSeconds(7.5f);
        yield return SecondShot("beat5-overlay-boars");
        // Advance to Cue 2 (x=106.7) to verify HillsBlackfade.anim plays cleanly and hides the top-left HUD during blackout.
        if(beat5Actor!=null)beat5Actor.TeleportToX(107.2f);
        yield return SecondWait(()=>beat5Director!=null&&beat5Director.AnyBlackoutActive,4f);
        SecondAssert(beat5Director!=null&&beat5Director.AnyBlackoutActive,"Beat 5 Cue 2 plays HillsBlackfade blackout cleanly");
        yield return SecondShot("beat5-blackfade");
        // Test unified CurrentSceneSkip cleanly skips Beat 5 directly into Beat 6 Bird God without leaving overlays stuck.
        SecondAssert(CurrentSceneSkip.Available,"Beat 5 exposes unified CurrentSceneSkip");
        FindFirstObjectByType<CurrentSceneSkip>()?.Skip();
        yield return SecondWait(()=>reelPortalHost.InLevel&&!reelPortalHost.DirectContinuationActive&&SceneManager.GetActiveScene().name=="Beat_6 Bird God",30);
        SecondAssert(reelPortalHost.InLevel&&SceneManager.GetActiveScene().name=="Beat_6 Bird God"&&!SceneManager.GetSceneByName("Beat_5 Walkthrough Hills").isLoaded,"Beat 5 smoothly continues directly into Beat 6 Bird God and unloads Beat 5");
        yield return VerifyAddedBeat(true,false,keyboard,SecondAssert,SecondShot);
        SecondAssert(capturedJournalEntries==5,"Captured all five chapter entries");
        var entries=DongbaStorySave.Read();
        foreach(var n in new[]{1,2,3,4,5,6}){
            int expected=new[]{0,96,97,99,103,103,127}[n];
            SecondAssert(entries?.Find(n)?.journalMask==expected,"Natural checkpoint journal "+n+" expected "+expected);
        }
        SecondAssert(DongbaLocalSave.Load<MemoryFixture>("memories")?.mask==127 && ShownToShu==31,"Seven signs collected without preloading, five handed to Shu");
        SecondAssert(JourneyReelNextDestinationIndex==6&&JourneyReelNextScene==null,"All six beats complete in order and enter homeward restoration");
        RestartRun();yield return null;
        SecondAssert(JourneyReelNextDestinationIndex==0&&JourneyReelNextScene=="Beat_2_Cleansing_Impurity","Restart clears both checkpoint completions");
        File.AppendAllText(SecondCheckFolder+"/checks.txt","First puzzle completion simulated. Second puzzle tested with physics-body placement fixtures plus actual triggers, dialogue and return; not a full manual solve.\n");
        InputSystem.RemoveDevice(keyboard);Application.Quit(secondChecksPassed?0:1);
    }
}}
namespace DongbaPrototype { public sealed class SecondPuzzleCheckRunner:MonoBehaviour {} }
