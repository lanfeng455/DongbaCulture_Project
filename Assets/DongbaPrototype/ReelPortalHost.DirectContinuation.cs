using System.Collections;
using Ivan.Diorama;
using Ivan.Puzzle;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace DongbaPrototype { public partial class ReelPortalHost {
    bool directContinuation;
    public bool DirectContinuationActive=>directContinuation;
    IEnumerator ContinueFoxToFeeding(bool mr){
        directContinuation=true;InLevel=false;reelScroll=0;
        DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,true);
        var oldActor=FindFirstObjectByType<DioramaPlayerController>();oldActor.SetStageMovementLock(true);
        Rect start=default;
        if(mr){
            mrStage.Ready=false;
            for(float t=0;t<.5f;t+=Time.unscaledDeltaTime){mrStage.SetAlpha(1-Mathf.SmoothStep(0,1,t/.5f));yield return null;}
            ReleaseMRStage();
        }else{
            yield return new WaitForEndOfFrame();start=ActorRect(Camera.main,oldActor.BodyRenderer);BeginOverlay(Camera.main,oldActor.BodyRenderer);
        }
        if(DialogueDisplay.Instance!=null)DialogueDisplay.Instance.ReleaseForSceneHandoff();
        UnsubscribeCompletion();StopPreparation();
        var unload=SceneManager.UnloadSceneAsync(level);while(!unload.isDone)yield return null;level=default;
        preparedRoots.Clear();preparedDialogue=null;preloadedScene="Beat_4 Bear and Pig";
        if(mr){preparingXREyes=forest.ReelViewCamera;preparingEyeTag=preparingXREyes.tag;preparingXREyes.tag="Untagged";}
        SceneManager.sceneLoaded+=ParkPreparedScene;
        preload=SceneManager.LoadSceneAsync(preloadedScene,LoadSceneMode.Additive);while(!preload.isDone)yield return null;preload=null;
        level=SceneManager.GetSceneByName(preloadedScene);SceneManager.SetActiveScene(level);
        Camera native=null;DioramaPlayerController actor=null;
        foreach(var root in level.GetRootGameObjects()){
            if(native==null)native=root.GetComponentInChildren<Camera>(true);
            if(actor==null)actor=root.GetComponentInChildren<DioramaPlayerController>(true);
            if(beat4Director==null)beat4Director=root.GetComponentInChildren<Beat4Puzzle>(true);
        }
        if(native==null||actor==null||beat4Director==null){Debug.LogError("Fox continuation missing Beat4 dependencies");directContinuation=false;yield return RestartForestSession();yield break;}
        if(mr){
            forest.SetXRPuzzleActive(true);
            mrStage=new GameObject("MR fixed puzzle stage").AddComponent<MRPuzzleStage>();SceneManager.MoveGameObjectToScene(mrStage.gameObject,gameObject.scene);
            mrStage.Source=forest;mrStage.Initialize(level,native,forest.ReelViewCamera,forest.XRStageCentre,forest.XRStageWidth,forest.XRWorldUnits);
        }
        foreach(var root in preparedRoots)if(root!=null)root.SetActive(true);preparedRoots.Clear();
        if(preparedDialogue!=null)preparedDialogue.RestoreAfterSceneHandoff();
        actor.SetStageMovementLock(true);yield return null;if(mr)yield return null;else yield return new WaitForEndOfFrame();
        completed=false;nativeBeatExit=NativeBeatExit.Attach(level);nativeBeatExit.ExitReached+=OnCompleted;
        forest.AdvanceFoxToFeedingPart();
        if(mr){
            for(float t=0;t<.8f;t+=Time.unscaledDeltaTime){mrStage.SetAlpha(Mathf.SmoothStep(0,1,t/.8f));yield return null;}
            mrStage.SetAlpha(1);mrStage.Ready=true;
        }else yield return MatchActor(start,native,actor.BodyRenderer,true);
        actor.enabled=true;actor.SetStageMovementLock(false);directContinuation=false;InLevel=true;
        DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,false);
        Debug.Log("[Journey] Fox introduction continues directly into feeding; no reel or forest reactivation");
    }
}}
