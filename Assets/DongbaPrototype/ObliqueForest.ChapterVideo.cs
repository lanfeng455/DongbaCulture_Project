using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Ivan.Diorama;
using Ivan.Puzzle;
using Ivan.Scroll;
namespace DongbaPrototype {
// Opt-in footage preparation. Normal gameplay never creates this runner or capture objects.
public sealed class ChapterVideoPreviewRunner:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--chapter-video-preview")<0||FindFirstObjectByType<ChapterVideoPreviewRunner>()!=null)return;
        var g=new GameObject("Chapter change video preview");DontDestroyOnLoad(g);g.AddComponent<ChapterVideoPreviewRunner>();
    }
    IEnumerator Start(){
        ObliqueForest forest=null;
        while(SceneManager.GetActiveScene().name!="ObliqueForest"||(forest=FindFirstObjectByType<ObliqueForest>())==null)yield return null;
        yield return new WaitForSeconds(1);
        yield return forest.RecordChapterChanges();
    }
}
public partial class ObliqueForest {
    static bool SnakesOnly=>Array.IndexOf(Environment.GetCommandLineArgs(),"--chapter-video-snakes-only")>=0;
    static string ChapterVideoFolder=>SnakesOnly?"Verification/chapter-videos-20261201/snakes-retake":"Verification/chapter-videos-20261201";
    ChapterVideoCapture chapterCapture;Keyboard videoKeys;
    void VideoKeys(params Key[] keys){videoKeys.MakeCurrent();InputSystem.QueueStateEvent(videoKeys,new KeyboardState(keys));}
    IEnumerator VideoPress(){VideoKeys(Key.Enter);yield return new WaitForSeconds(.10f);VideoKeys();yield return new WaitForSeconds(.12f);}
    void VideoMark(string text){Debug.Log("CHAPTER VIDEO "+text);File.AppendAllText(ChapterVideoFolder+"/run.txt",text+"\n");}
    void VideoBegin(string name){VideoMark("BEGIN "+name);chapterCapture=new GameObject("Real chapter footage").AddComponent<ChapterVideoCapture>();chapterCapture.Begin(ChapterVideoFolder+"/"+name);}
    IEnumerator VideoEnd(){VideoKeys();yield return new WaitForSeconds(.6f);yield return chapterCapture.Finish();Destroy(chapterCapture.gameObject);chapterCapture=null;VideoMark("END");}
    bool VideoDialogueRunning(){
        if(DialogueDisplay.Instance!=null&&DialogueDisplay.Instance.IsPlaying)return true;
        if(DialogueGraphPlayer.Running>0||CurrentSceneSkip.Executing)return true;
        foreach(var seq in FindObjectsByType<StorySequencePlayer>(FindObjectsSortMode.None))if(seq.SequenceRunning)return true;
        return false;
    }
    IEnumerator VideoReadDialogue(float max=80){
        float until=Time.realtimeSinceStartup+max,quiet=0,readyAt=0;int lastFrame=-1;
        while(Time.realtimeSinceStartup<until){
            var d=DialogueDisplay.Instance;
            if(!VideoDialogueRunning()){quiet+=Time.unscaledDeltaTime;if(quiet>.5f)break;}else quiet=0;
            if(d!=null&&d.IsPlaying&&d.AcceptsManualAdvance&&!d.IsTyping){
                int shown=(int)SecondField(d,"m_lineShownFrame");
                if(shown!=lastFrame){lastFrame=shown;readyAt=Time.realtimeSinceStartup+Mathf.Clamp(d.SubtitleText.text.Length*.045f+1.4f,2.1f,4.2f);}
                if(Time.realtimeSinceStartup>=readyAt){yield return VideoPress();readyAt=Time.realtimeSinceStartup+3;}
            }
            yield return null;
        }
        VideoKeys();
        if(VideoDialogueRunning())throw new Exception("Readable dialogue timed out");
    }
    IEnumerator VideoUntilPhrase(string phrase){
        float until=Time.realtimeSinceStartup+35;
        while(Time.realtimeSinceStartup<until){
            var d=DialogueDisplay.Instance;
            if(d!=null&&d.IsPlaying){d.CompleteCurrentLine();yield return new WaitForSeconds(.12f);if(d.SubtitleText.text.Contains(phrase)){VideoKeys();yield break;}if(d.AcceptsManualAdvance)yield return VideoPress();}
            yield return null;
        }
        throw new Exception("Missing preview phrase: "+phrase);
    }
    IEnumerator VideoWalkTo(Vector3 point,float tolerance=.22f,float timeout=18,bool stopForDialogue=false){
        var a=FindFirstObjectByType<DioramaPlayerController>();var b=a.GetComponent<Rigidbody>();float until=Time.realtimeSinceStartup+timeout;
        while(Time.realtimeSinceStartup<until){
            if(stopForDialogue&&VideoDialogueRunning()){VideoKeys();yield break;}
            var delta=point-b.position;
            if(Mathf.Abs(delta.x)<=tolerance&&Mathf.Abs(delta.z)<=tolerance){VideoKeys();yield break;}
            var keys=new System.Collections.Generic.List<Key>();
            if(Mathf.Abs(delta.x)>tolerance)keys.Add(delta.x>0?Key.D:Key.A);
            if(Mathf.Abs(delta.z)>tolerance)keys.Add(delta.z>0?Key.W:Key.S);
            VideoKeys(keys.ToArray());yield return null;
        }
        VideoKeys();throw new Exception("Video walk blocked at "+b.position+" target "+point);
    }
    IEnumerator VideoEnterNext(){
        float until=Time.realtimeSinceStartup+45;
        while((reelPortalHost==null||!reelPortalHost.InLevel)&&Time.realtimeSinceStartup<until){VideoKeys(Key.D);yield return null;}
        VideoKeys();yield return null;
        if(reelPortalHost==null||!reelPortalHost.InLevel)throw new Exception("Failed to enter next chapter");
    }
    IEnumerator VideoLeave(NativeBeatExit gate){
        float until=Time.realtimeSinceStartup+22;
        while(!gate.HasExited&&Time.realtimeSinceStartup<until){VideoKeys(Key.D);yield return null;}
        VideoKeys();if(!gate.HasExited)throw new Exception("Native walking exit not reached");
        yield return SecondWait(()=>!reelPortalHost.IsBusy,20);yield return new WaitForSeconds(1);
    }
    internal IEnumerator RecordChapterChanges(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--skip-button-preview")>=0){yield return RecordSkipButtonPreview();yield break;}
        Directory.CreateDirectory(ChapterVideoFolder);File.WriteAllText(ChapterVideoFolder+"/run.txt","Game logic 40846f5. Checkpoint preparation occurs outside recordings. Real-time frames and listener mix.\n");
        Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Exception){File.AppendAllText(ChapterVideoFolder+"/run.txt","ERROR "+m+"\n"+s);Application.Quit(1);}};
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        videoKeys=InputSystem.AddDevice<Keyboard>();videoKeys.MakeCurrent();
        Screen.SetResolution(1278,718,false);yield return new WaitForSeconds(.3f);Screen.SetResolution(1280,720,false);yield return new WaitForSeconds(.5f);
        DongbaLanguage.Set(DongbaLocale.Chinese,false);SetStoryModeEnabled(true);RestartRun();yield return null;JumpToDeveloperReel();
        yield return VideoEnterNext();yield return SecondWait(()=>CurrentSceneSkip.Available,8);FindFirstObjectByType<CurrentSceneSkip>()?.Skip();yield return SecondWait(()=>!CurrentSceneSkip.Executing,20);
        var actor=FindFirstObjectByType<DioramaPlayerController>();var rb=actor.GetComponent<Rigidbody>();
        var first=FindFirstObjectByType<Puzzle1Director>();var pair=FindFirstObjectByType<EntangledSnakePair>();
        foreach(var seq in FindObjectsByType<StorySequencePlayer>(FindObjectsSortMode.None))if(seq.gameObject.scene==first.gameObject.scene)seq.enabled=false;
        foreach(var wire in FindObjectsByType<StoryTripwire>(FindObjectsSortMode.None))if(wire.gameObject.scene==first.gameObject.scene)wire.enabled=false;
        FindFirstObjectByType<ScrollPlayDirector>()?.SetMode(ScrollPlayDirector.PlayMode.Manual);actor.ClearAutoMoveInput();actor.SetStageMovementLock(false);DialogueDisplay.Instance.HideDialogue();
        var snakeView=pair.transform.position+Vector3.left*2.5f;snakeView.y=0;PutBody(rb,snakeView);yield return new WaitForSeconds(1.2f);
        VideoBegin("01a-snakes-guidance");yield return new WaitForSeconds(1);pair.Split();yield return new WaitForSeconds(4.8f);yield return VideoEnd();
        if(SnakesOnly){VideoMark("COMPLETE");InputSystem.RemoveDevice(videoKeys);Application.Quit(0);yield break;}
        // Prepare the solved checkpoint off-camera; then record its real opening and player exit.
        PreparePuzzleExitForVerification(first);yield return new WaitForSeconds(1.2f);
        VideoBegin("01b-snakes-walk-out");typeof(PuzzleDirectorBase).GetMethod("CompletePuzzle",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(first,null);
        yield return SecondWait(()=>DialogueDisplay.Instance.IsPlaying,12);yield return VideoReadDialogue();var firstExit=first.GetComponent<Puzzle1ExitJourney>();yield return SecondWait(()=>firstExit.ExitReady,12);yield return new WaitForSeconds(1);
        yield return WalkSolvedPuzzleExitForVerification(first,videoKeys);yield return SecondWait(()=>!reelPortalHost.IsBusy,20);yield return new WaitForSeconds(1);yield return VideoEnd();
        yield return VideoEnterNext();
        var fox=FindFirstObjectByType<Beat3Puzzle>();actor=FindFirstObjectByType<DioramaPlayerController>();rb=actor.GetComponent<Rigidbody>();
        PutBody(rb,new Vector3(-104,0,0));yield return new WaitForSeconds(.3f);yield return FinishAuthoredDialogue();
        if(!fox.HasStarted){PutBody(rb,new Vector3(-92.5f,0,0));yield return new WaitForSeconds(.3f);yield return FinishAuthoredDialogue();}
        var white=(Transform)SecondField(fox,"m_whiteBody");var black=(Transform)SecondField(fox,"m_blackBody");
        var ws=(Beat4TriggerZone)SecondField(fox,"m_whiteSlot");var bs=(Beat4TriggerZone)SecondField(fox,"m_blackSlot");
        PutBody(white.GetComponent<Rigidbody>(),ws.transform.position);PutBody(black.GetComponent<Rigidbody>(),bs.transform.position);yield return new WaitForFixedUpdate();yield return new WaitForEndOfFrame();
        VideoBegin("02-fox-direct-feeding");yield return VideoReadDialogue();
        yield return SecondWait(()=>reelPortalHost.InLevel&&!reelPortalHost.DirectContinuationActive&&SceneManager.GetActiveScene().name=="Beat_4 Bear and Pig",30);yield return new WaitForSeconds(1.5f);yield return VideoEnd();
        var puzzle=FindFirstObjectByType<Beat4Puzzle>();actor=FindFirstObjectByType<DioramaPlayerController>();rb=actor.GetComponent<Rigidbody>();
        VideoKeys(Key.D);yield return SecondWait(()=>DialogueDisplay.Instance.IsPlaying,6);VideoKeys();yield return VideoUntilPhrase("西南方");
        VideoBegin("03-southwest-clue");yield return new WaitForSeconds(4);yield return VideoPress();yield return VideoReadDialogue();yield return new WaitForSeconds(1);yield return VideoEnd();
        PutBody(rb,new Vector3(68,0,-7));var axeT=(Transform)SecondField(puzzle,"m_axe");var nz=(Beat4TriggerZone)SecondField(puzzle,"m_nutZone");
        PutBody(axeT.GetComponent<Rigidbody>(),nz.transform.TransformPoint(nz.GetComponent<SphereCollider>().center));yield return new WaitForSeconds(3);yield return FinishAuthoredDialogue();
        var halves=(IList)SecondField(puzzle,"m_halves");if(halves.Count!=2)throw new Exception("Nut did not split");
        var half=(Transform)SecondField(halves[0],"Root");PutBody(half.GetComponent<Rigidbody>(),new Vector3(58,half.position.y,-5));var hc=half.GetComponent<DioramaObstacle>().Collider;
        PutBody(rb,new Vector3(hc.bounds.min.x-.4f,0,hc.bounds.center.z));yield return new WaitForSeconds(1.2f);
        VideoBegin("04-chestnut-push-feedback");yield return new WaitForSeconds(1);VideoKeys(Key.D);yield return new WaitForSeconds(1.5f);VideoKeys(Key.A);yield return new WaitForSeconds(.55f);VideoKeys();yield return new WaitForSeconds(2);yield return VideoEnd();
        // Feeding both beasts is checkpoint preparation, not shown as player movement.
        PutBody(rb,new Vector3(68,0,-7));var beasts=(IList)SecondField(puzzle,"m_beasts");
        for(int i=0;i<2;i++){var z=(Beat4TriggerZone)SecondField(beasts[1-i],"Zone");PutBody(((Transform)SecondField(halves[i],"Root")).GetComponent<Rigidbody>(),z.transform.TransformPoint(z.GetComponent<SphereCollider>().center));yield return new WaitForSeconds(.3f);yield return FinishAuthoredDialogue();}
        yield return SecondWait(()=>puzzle.IsSolved,12);var grainSequence=(StorySequencePlayer)SecondField(puzzle,"m_grainSequence");
        PutBody(rb,new Vector3(grainSequence.transform.position.x-1f,0,0));yield return new WaitForSeconds(1.2f);
        VideoBegin("05-golden-grain-and-exit");VideoKeys(Key.D);yield return SecondWait(()=>DialogueDisplay.Instance.IsPlaying,5);VideoKeys();yield return VideoReadDialogue();
        var grain=(GameObject)SecondField(puzzle,"m_grainObject");yield return SecondWait(()=>grain.activeSelf&&(bool)SecondField(puzzle,"m_grainDelivered"),5);yield return new WaitForSeconds(.3f);
        float grainStill=0,grainDeadline=Time.realtimeSinceStartup+8;var lastGrainPosition=grain.transform.position;
        while(grainStill<.25f&&Time.realtimeSinceStartup<grainDeadline){yield return null;var nowGrainPosition=grain.transform.position;grainStill=(nowGrainPosition-lastGrainPosition).sqrMagnitude<.000001f?grainStill+Time.unscaledDeltaTime:0;lastGrainPosition=nowGrainPosition;}
        if(grainStill<.25f)throw new Exception("Grain delivery did not settle");
        var goal=grain.transform.position;goal.y=0;yield return VideoWalkTo(goal,.35f,6,true);yield return VideoReadDialogue();
        var gate=actor.GetComponent<NativeBeatExit>();yield return SecondWait(()=>gate.Ready,10);yield return new WaitForSeconds(1.4f);
        yield return VideoWalkTo(new Vector3(90,0,rb.position.z));yield return VideoWalkTo(new Vector3(90,0,1.5f));yield return VideoLeave(gate);yield return VideoEnd();
        VideoBegin("06-fourth-hill-arrival");yield return VideoEnterNext();yield return VideoReadDialogue();yield return new WaitForSeconds(1.4f);yield return VideoEnd();
        actor=FindFirstObjectByType<DioramaPlayerController>();rb=actor.GetComponent<Rigidbody>();
        Action<bool,string> ensure=(ok,message)=>{if(!ok)throw new Exception(message);};
        yield return EnterAddedSequence("Beat 6 Fog Approach",ensure);yield return EnterAddedSequence("Beat 6 Squirrel Meeting",ensure);
        PushCollector collector=null;foreach(var c in FindObjectsByType<PushCollector>(FindObjectsSortMode.None))if(c.RequiredCount==3)collector=c;
        PutBody(rb,new Vector3(60,0,-5));foreach(var nut in FindObjectsByType<PushCollectible>(FindObjectsSortMode.None))if(nut.Kind=="Nut"){PutBody(nut.GetComponentInParent<Rigidbody>()??nut.GetComponentInChildren<Rigidbody>(),collector.GetComponent<Collider>().bounds.center);yield return new WaitForSeconds(.3f);}
        yield return FinishAuthoredDialogue();yield return EnterAddedSequence("Beat 6 Bird Meeting",ensure);
        var approach=AddedSequence("Beat 6 Bird Approach");var ac=approach.GetComponent<Collider>();var ap=ac!=null?ac.bounds.center:approach.transform.position;ap.y=0;
        PutBody(rb,ap+Vector3.left*2);yield return new WaitForSeconds(1.2f);
        VideoBegin("07-bird-walk-out");yield return VideoWalkTo(ap,.3f,4,true);yield return VideoReadDialogue();
        var clear=AddedSequence("Beat 6 Fog Cleared");var cc=clear.GetComponent<Collider>();var cp=cc!=null?cc.bounds.center:clear.transform.position;cp.y=0;
        yield return VideoWalkTo(cp,.3f,12,true);yield return VideoReadDialogue();gate=actor.GetComponent<NativeBeatExit>();yield return SecondWait(()=>gate.Ready,15);yield return new WaitForSeconds(1.3f);
        yield return VideoLeave(gate);yield return VideoEnd();
        VideoMark("COMPLETE");InputSystem.RemoveDevice(videoKeys);Application.Quit(0);
    }
}
}
