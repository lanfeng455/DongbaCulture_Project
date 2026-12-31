using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Ivan.Puzzle;
using Ivan.Diorama;
using Ivan.Scroll;
using Unity.Cinemachine;
namespace DongbaPrototype {
public partial class ReelPortalHost:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OpenRequestedPreview(){
        if(SceneManager.GetActiveScene().name!="Title")return;
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--puzzle-guidance-check")>=0){SceneManager.LoadScene("Beat_2_Cleansing_Impurity");return;}
        foreach(var arg in Environment.GetCommandLineArgs())if(arg.StartsWith("--")&&(arg.EndsWith("-check")||arg.EndsWith("-preview")||arg.EndsWith("-capture"))){SceneManager.LoadScene("ObliqueForest");break;}
    }
    readonly bool measureHandoff=Array.IndexOf(Environment.GetCommandLineArgs(),"--journey-reel-check")>=0;
    string handoffPhase="idle";double lastFrame;float worstFrame;
    void LateUpdate(){if(!measureHandoff)return;double now=Time.realtimeSinceStartupAsDouble;if(busy&&!InLevel&&lastFrame>0){float ms=(float)((now-lastFrame)*1000);if(ms>worstFrame){worstFrame=ms;Debug.Log("Handoff peak frame: "+ms.ToString("F1")+" ms / "+handoffPhase);}}lastFrame=now;}
    AsyncOperation preload; string preloadedScene; float walkingPhase, reelScroll;
    Coroutine prepareRoutine;bool discardingPrepared,leavingForInterface;
    public float EntryTravel {get;private set;}
    Camera preparingXREyes;string preparingEyeTag;
    void RestorePreparedEyes(){if(preparingXREyes!=null)preparingXREyes.tag=preparingEyeTag;preparingXREyes=null;}
    readonly List<GameObject> preparedRoots=new List<GameObject>();DialogueDisplay preparedDialogue;
    public void Prepare(string scene){
        if(IsBusy||!Application.CanStreamedLevelBeLoaded(scene))return;
        if(preload!=null){if(preloadedScene!=scene)StartCoroutine(DiscardPreparedScene());return;}
        preparedRoots.Clear();preparedDialogue=null;preloadedScene=scene;
        SceneManager.sceneLoaded+=ParkPreparedScene;
        preload=SceneManager.LoadSceneAsync(scene,LoadSceneMode.Additive);preload.allowSceneActivation=false;
        prepareRoutine=StartCoroutine(ActivatePreparedScene(preload,scene));
    }
    IEnumerator ActivatePreparedScene(AsyncOperation pending,string scene){
        while(pending.progress<.9f)yield return null;
        if(preload!=pending||preloadedScene!=scene||restarting||discardingPrepared)yield break;
        if(!busy&&DialogueDisplay.Instance!=null)forestDialogue=DialogueDisplay.Instance;if(forestDialogue!=null)forestDialogue.ReleaseForSceneHandoff();
        var xrForest=forest!=null?forest:FindFirstObjectByType<ObliqueForest>();
        if(xrForest!=null&&xrForest.XRTrackingControlsCamera){preparingXREyes=xrForest.ReelViewCamera;preparingEyeTag=preparingXREyes.tag;preparingXREyes.tag="Untagged";}
        pending.allowSceneActivation=true;prepareRoutine=null;
    }
    void StopPreparation(){
        RestorePreparedEyes();
        if(prepareRoutine!=null){StopCoroutine(prepareRoutine);prepareRoutine=null;}
        SceneManager.sceneLoaded-=ParkPreparedScene;
    }
    IEnumerator DiscardPreparedScene(){
        discardingPrepared=true;StopPreparation();
        var pending=preload;string scene=preloadedScene;
        if(pending!=null){pending.allowSceneActivation=true;while(!pending.isDone)yield return null;}
        var prepared=string.IsNullOrEmpty(scene)?default:SceneManager.GetSceneByName(scene);
        if(prepared.IsValid()&&prepared.isLoaded){var unload=SceneManager.UnloadSceneAsync(prepared);if(unload!=null)while(!unload.isDone)yield return null;}
        preload=null;preloadedScene=null;preparedRoots.Clear();preparedDialogue=null;
        if(forestDialogue!=null)forestDialogue.RestoreAfterSceneHandoff(false);
        discardingPrepared=false;
    }
    void ParkPreparedScene(Scene scene,LoadSceneMode mode){
        if(scene.name!=preloadedScene)return;SceneManager.sceneLoaded-=ParkPreparedScene;
        // Awake and asset activation happen before the checkpoint; Start/gameplay stays paused.
        foreach(var root in scene.GetRootGameObjects()){
            var dialogue=root.GetComponentInChildren<DialogueDisplay>(true);if(dialogue!=null)preparedDialogue=dialogue;
            var camera=root.GetComponentInChildren<Camera>();
            if(camera!=null){if(preparingXREyes!=null){camera.stereoTargetEye=StereoTargetEyeMask.None;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).allowXRRendering=false;}var target=camera.targetTexture;var warm=RenderTexture.GetTemporary(64,64,24);camera.targetTexture=warm;camera.Render();camera.targetTexture=target;RenderTexture.ReleaseTemporary(warm);}
        }
        foreach(var root in scene.GetRootGameObjects())if(root.activeSelf){preparedRoots.Add(root);root.SetActive(false);}
        RestorePreparedEyes();
        if(preparedDialogue!=null)preparedDialogue.ReleaseForSceneHandoff();
        if(forestDialogue!=null&&!busy)forestDialogue.RestoreAfterSceneHandoff(false);
    }
    static float WalkInput(){if(DongbaInterface.GameplayBlocked||DialogueAdvanceInput.GameplayInputBlocked)return 0;var k=Keyboard.current;return k==null?0:(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);}
    void WalkPaper(float dt,float weight){walkingPhase+=dt*Mathf.Abs(WalkInput())*11.2f;float angle=Mathf.Sin(walkingPhase)*1.25f*weight;fromActor.rectTransform.localRotation=Quaternion.Euler(0,0,angle);}
    Material snapshotMaterial;bool busy,completed,restorationRequested;PuzzleDirectorBase director;Puzzle1ExitJourney puzzle1Exit;NativeBeatExit nativeBeatExit;Beat4Puzzle beat4Director;ScrollCutsceneDirector cutsceneDirector;ObliqueForest forest;Action resume;
    readonly List<GameObject> hiddenRoots=new List<GameObject>();Scene level,forestScene;DialogueDisplay forestDialogue;
    RawImage destinationBackdrop,backdrop,fromActor,toActor;Canvas overlay;RenderTexture backgroundTexture,destinationBackgroundTexture,fromTexture,toTexture;
    CinemachineBrain handoffBrain;CinemachineBrain.UpdateMethods previousBrainUpdate;
    public bool InLevel {get;private set;} public bool IsBusy=>busy||restarting||discardingPrepared||leavingForInterface;
    public bool PresentationTransitionActive=>busy&&(!InLevel||completed||directContinuation);
    public float MaxReelUvError {get;private set;}
    public float LastPositionErrorPixels {get;private set;} public float LastHeightErrorPixels {get;private set;}
    void Awake(){
        DontDestroyOnLoad(gameObject);var go=new GameObject("Continuous actor handoff",typeof(RectTransform),typeof(Canvas));go.transform.SetParent(transform,false);
        overlay=go.GetComponent<Canvas>();overlay.renderMode=RenderMode.ScreenSpaceOverlay;overlay.sortingOrder=31000;
        destinationBackdrop=Image("Incoming world / camera projection");destinationBackdrop.transform.SetAsFirstSibling();
        backdrop=Image("Previous world");var rect=backdrop.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        snapshotMaterial=new Material(Resources.Load<Shader>("ReelSnapshotFade"));backdrop.material=destinationBackdrop.material=snapshotMaterial;
        fromActor=Image("Same actor / outgoing appearance");toActor=Image("Same actor / incoming appearance");HideOverlay();
    }
    RawImage Image(string name){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));go.transform.SetParent(overlay.transform,false);var image=go.GetComponent<RawImage>();image.raycastTarget=false;return image;}
    void HideOverlay(){if(snapshotMaterial!=null)snapshotMaterial.SetFloat("_PathReveal",0);destinationBackdrop.gameObject.SetActive(false);backdrop.gameObject.SetActive(false);fromActor.gameObject.SetActive(false);toActor.gameObject.SetActive(false);}
    Coroutine entryRoutine;bool restarting;
    public bool Enter(ObliqueForest source,string scene,Action onReturn){
        if(IsBusy)return false;
        if(!Application.CanStreamedLevelBeLoaded(scene)){Debug.LogError("Reel destination not included in build: "+scene);return false;}
        // Never overwrite an outstanding asynchronous load with a different destination.
        if(preload!=null&&preloadedScene!=scene){Prepare(scene);return false;}
        if(source.XRTrackingControlsCamera&&preload==null)Prepare(scene);
        forest=source;resume=onReturn;entryRoutine=StartCoroutine(source.XRTrackingControlsCamera?EnterMRRoutine(scene):EnterRoutine(scene));return true;
    }
    public IEnumerator LeaveForInterface(){
        leavingForInterface=true;
        while(discardingPrepared)yield return null;
        if(busy||InLevel||preload!=null)yield return RestartForestSession();
        leavingForInterface=false;
    }
    void UnsubscribeCompletion(){
        if(director!=null)director.PuzzleCompleted-=OnCompleted;
        if(puzzle1Exit!=null)puzzle1Exit.ExitReached-=OnCompleted;
        if(beat4Director!=null)beat4Director.JourneyCompleted-=OnCompleted;
        if(nativeBeatExit!=null)nativeBeatExit.ExitReached-=OnCompleted;
        if(cutsceneDirector!=null)cutsceneDirector.Completed-=OnCompleted;
        director=null;puzzle1Exit=null;beat4Director=null;nativeBeatExit=null;cutsceneDirector=null;
    }
    void RestoreCameraOwnership(){
        if(handoffBrain!=null)handoffBrain.UpdateMethod=previousBrainUpdate;
        handoffBrain=null;
    }
    IEnumerator RestartForestSession(){
        RescueFatherCutscene.AbortActive();
        directContinuation=false;restarting=true;if(entryRoutine!=null){StopCoroutine(entryRoutine);entryRoutine=null;}
        UnsubscribeCompletion();StopPreparation();RestoreCameraOwnership();ReleaseMRStage();
        // An asynchronous load cannot be cancelled. Finish activation before unloading;
        // never leave Unity's scene-operation queue stalled at allowSceneActivation=false.
        if(preload!=null){preload.allowSceneActivation=true;while(!preload.isDone)yield return null;}
        if(level.IsValid()&&level.isLoaded){var unload=SceneManager.UnloadSceneAsync(level);if(unload!=null)while(!unload.isDone)yield return null;}
        var destination=string.IsNullOrEmpty(preloadedScene)?default:SceneManager.GetSceneByName(preloadedScene);
        if(destination.IsValid()&&destination.isLoaded){var unload=SceneManager.UnloadSceneAsync(destination);if(unload!=null)while(!unload.isDone)yield return null;}
        SceneManager.sceneLoaded-=ParkPreparedScene;preload=null;preloadedScene=null;preparedRoots.Clear();preparedDialogue=null;level=default;
        if(forestScene.IsValid())SceneManager.SetActiveScene(forestScene);
        foreach(var root in hiddenRoots)if(root!=null)root.SetActive(true);hiddenRoots.Clear();
        if(forestDialogue!=null)forestDialogue.RestoreAfterSceneHandoff();
        HideOverlay();ReleaseTextures();InLevel=false;busy=false;completed=false;restorationRequested=false;resume=null;
        if(forest!=null){forest.RestartFromPortal();forest.RefreshLanguagePresentation();}DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,false);restarting=false;
    }
    // Project the real, transformed sprite quad, including the capture's transparent margin.
    static Rect ActorRect(Camera camera,SpriteRenderer actor){
        var bounds=actor.sprite.bounds;Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
        for(int i=0;i<4;i++){var corner=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,(i&2)==0?bounds.min.y:bounds.max.y,0);var p=camera.WorldToViewportPoint(actor.transform.TransformPoint(corner));min=Vector2.Min(min,new Vector2(p.x,p.y));max=Vector2.Max(max,new Vector2(p.x,p.y));}
        var center=(min+max)*.5f;var size=(max-min)*1.14f;return new Rect(center-size*.5f,size);
    }
    // Both portraits share a foot anchor, but keep their own aspect ratio.
    static void PlacePortrait(RawImage image,Rect view){
        float width=view.height*image.texture.width/image.texture.height*Screen.height/Screen.width;
        Place(image,new Rect(view.center.x-width*.5f,view.yMin,width,view.height));
    }
    static void Place(RawImage image,Rect view){var rect=image.rectTransform;rect.anchorMin=view.min;rect.anchorMax=view.max;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static RenderTexture Background(Camera camera,SpriteRenderer actor){
        var rt=new RenderTexture(Screen.width,Screen.height,24);rt.wrapMode=TextureWrapMode.Clamp;bool hidden=actor.forceRenderingOff;actor.forceRenderingOff=true;var previous=camera.targetTexture;camera.targetTexture=rt;camera.Render();camera.targetTexture=previous;actor.forceRenderingOff=hidden;return rt;
    }
    static RenderTexture Portrait(Camera view,SpriteRenderer actor){
        var go=new GameObject("Temporary actor capture");var copy=go.AddComponent<SpriteRenderer>();copy.sprite=actor.sprite;copy.sharedMaterial=actor.sharedMaterial;copy.color=actor.color;copy.flipX=actor.flipX;copy.flipY=actor.flipY;
        go.layer=31;go.transform.position=new Vector3(10000,10000,0);var size=actor.transform.lossyScale;go.transform.localScale=new Vector3(Mathf.Abs(size.x),Mathf.Abs(size.y),1);go.transform.rotation=Quaternion.Inverse(view.transform.rotation)*actor.transform.rotation;
        var bounds=copy.bounds;float aspect=Mathf.Max(.1f,bounds.size.x/bounds.size.y);var rt=new RenderTexture(Mathf.Clamp(Mathf.RoundToInt(512*aspect),64,1024),512,24);
        var cameraGo=new GameObject("Temporary actor-only camera");var camera=cameraGo.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=bounds.size.y*1.14f*.5f;camera.aspect=aspect;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<31;camera.nearClipPlane=.01f;camera.farClipPlane=20;camera.transform.position=bounds.center+Vector3.back*5;camera.targetTexture=rt;camera.Render();camera.targetTexture=null;
        Destroy(cameraGo);Destroy(go);return rt;
    }
    void BeginOverlay(Camera camera,SpriteRenderer actor){
        HideOverlay();ReleaseTextures();backgroundTexture=Background(camera,actor);fromTexture=Portrait(camera,actor);
        backdrop.texture=backgroundTexture;backdrop.uvRect=new Rect(0,0,1,1);backdrop.color=Color.white;fromActor.texture=fromTexture;fromActor.color=Color.white;toActor.color=Color.clear;
        Place(fromActor,ActorRect(camera,actor));Place(toActor,ActorRect(camera,actor));backdrop.gameObject.SetActive(true);fromActor.gameObject.SetActive(true);
    }
    IEnumerator MatchActor(Rect start,Camera destinationCamera,SpriteRenderer destination,bool outgoingReel,bool foxPath=false){
        // On entry the real movement/collision motor stays live; only camera ownership changes.
        var rigidbody=destination.GetComponentInParent<Rigidbody>();bool wasKinematic=rigidbody!=null&&rigidbody.isKinematic;
        var oldInterpolation=rigidbody!=null?rigidbody.interpolation:RigidbodyInterpolation.None;var oldDetection=rigidbody!=null?rigidbody.collisionDetectionMode:CollisionDetectionMode.Discrete;
        if(rigidbody!=null&&!outgoingReel){if(!wasKinematic){rigidbody.linearVelocity=Vector3.zero;rigidbody.angularVelocity=Vector3.zero;}var held=rigidbody.transform.position;rigidbody.interpolation=RigidbodyInterpolation.None;rigidbody.collisionDetectionMode=CollisionDetectionMode.Discrete;rigidbody.isKinematic=true;rigidbody.position=held;}
        var controller=destination.GetComponentInParent<DioramaPlayerController>();
        Vector3 entryFeet=controller!=null?controller.transform.position:destination.transform.position;
        if(outgoingReel&&controller!=null){controller.CameraHandoff=true;controller.enabled=true;controller.SetStageMovementLock(false);}
        var brain=destinationCamera.GetComponent<CinemachineBrain>();
        bool guided=outgoingReel&&brain!=null&&brain.isActiveAndEnabled;
        if(guided){handoffBrain=brain;previousBrainUpdate=brain.UpdateMethod;brain.UpdateMethod=CinemachineBrain.UpdateMethods.ManualUpdate;}
        Vector3 nativePosition=destinationCamera.transform.position;float nativeZoom=destinationCamera.orthographicSize;
        Rect end=ActorRect(destinationCamera,destination);
        if(!outgoingReel){destinationBackgroundTexture=Background(destinationCamera,destination);destinationBackdrop.texture=destinationBackgroundTexture;destinationBackdrop.color=Color.white;destinationBackdrop.gameObject.SetActive(true);}
        toTexture=Portrait(destinationCamera,destination);toActor.texture=toTexture;toActor.gameObject.SetActive(true);destination.forceRenderingOff=true;
        float initialZoom=nativeZoom*end.height/Mathf.Max(.01f,start.height);destinationCamera.orthographicSize=initialZoom;
        Rect initial=ActorRect(destinationCamera,destination);
        destinationCamera.transform.position+=destinationCamera.transform.right*((initial.center.x-start.center.x)*2*initialZoom*destinationCamera.aspect)+destinationCamera.transform.up*((initial.center.y-start.center.y)*2*initialZoom);
        Vector3 initialPosition=destinationCamera.transform.position;
        // A single continuous camera move changes position and lens together.
        handoffPhase="camera blend";float time=0;Rect current=start;
        while(time<1){
            float dt=DongbaInterface.Instance!=null&&DongbaInterface.Instance.ModalOpen&&DongbaInterface.Instance.CurrentPage!=DongbaInterface.Page.Loading?0:Time.captureFramerate>0?1f/Time.captureFramerate:Time.unscaledDeltaTime;
            if(foxPath)dt=Mathf.Min(dt,.05f);
            time+=dt/(foxPath?1.55f:directContinuation?1.25f:outgoingReel?2.8f:1.8f);
            Vector3 travel=outgoingReel&&controller!=null?controller.transform.position-entryFeet:Vector3.zero;
            if(outgoingReel)EntryTravel=travel.magnitude;
            // Keep the new scene's camera framing, follow damping, and bounds alive,
            // then own only its displayed projection until the handoff has finished.
            // An automatic Cinemachine LateUpdate would otherwise overwrite this blend.
            if(guided){brain.ManualUpdate();nativePosition=destinationCamera.transform.position;nativeZoom=destinationCamera.orthographicSize;end=ActorRect(destinationCamera,destination);}
            float u=Mathf.Clamp01(time);float ease=Mathf.SmoothStep(0,1,u);
            destinationCamera.transform.position=guided?Vector3.Lerp(initialPosition+travel,nativePosition,ease):Vector3.Lerp(initialPosition,nativePosition,ease)+travel;
            // Interpolate apparent height, not lens size: linear zoom produces a rapid
            // reciprocal shrink halfway through. Anchor the feet to the same smooth path.
            float height=Mathf.Lerp(start.height,end.height,ease);
            destinationCamera.orthographicSize=nativeZoom*end.height/Mathf.Max(.001f,height);
            var projected=ActorRect(destinationCamera,destination);
            Vector2 desired=new Vector2(Mathf.Lerp(start.center.x,end.center.x,ease),Mathf.Lerp(start.yMin,end.yMin,ease)+height*.5f);
            float span=2*destinationCamera.orthographicSize;
            destinationCamera.transform.position+=destinationCamera.transform.right*((projected.center.x-desired.x)*span*destinationCamera.aspect)+destinationCamera.transform.up*((projected.center.y-desired.y)*span);
            current=ActorRect(destinationCamera,destination);PlacePortrait(fromActor,current);PlacePortrait(toActor,current);
            // The reel is a fixed full-screen page: crossfade it without camera zoom.
            // Only the actor and the diorama world follow the camera projection.
            float oldScale=initialZoom/destinationCamera.orthographicSize,newScale=nativeZoom/destinationCamera.orthographicSize;
            Vector2 oldCenter=current.center+(Vector2.one*.5f-start.center)*oldScale,newCenter=current.center+(Vector2.one*.5f-end.center)*newScale;
            Place(backdrop,new Rect(0,0,1,1));backdrop.uvRect=outgoingReel?new Rect(reelScroll,0,1,1):new Rect(Vector2.one*.5f-oldCenter/oldScale,Vector2.one/oldScale);
            Place(destinationBackdrop,new Rect(0,0,1,1));destinationBackdrop.uvRect=outgoingReel?new Rect(Vector2.one*.5f-newCenter/newScale,Vector2.one/newScale):new Rect(0,0,1,1);
            Rect reelUv=outgoingReel?backdrop.uvRect:destinationBackdrop.uvRect;MaxReelUvError=Mathf.Max(MaxReelUvError,(reelUv.size-Vector2.one).magnitude);
            if(outgoingReel&&!directContinuation){reelScroll+=WalkInput()*dt*.055f;WalkPaper(dt,1-ease);}
            float t=Mathf.SmoothStep(0,1,time);float appearance=Mathf.SmoothStep(0,1,Mathf.InverseLerp(outgoingReel?.45f:.65f,1,time));fromActor.color=new Color(1,1,1,1-appearance);toActor.color=new Color(1,1,1,appearance);backdrop.color=new Color(1,1,1,1-t);
            if(foxPath){
                FoxBlend=u;
                // Carry the path left with the travelling camera. Crop the old page rather than wrapping its edge.
                float drift=.15f*ease;
                Place(backdrop,new Rect(-drift,-.5f*drift,1+drift,1+drift));
                snapshotMaterial.SetFloat("_PathReveal",Mathf.SmoothStep(0,1,u/.93f));
                backdrop.color=Color.white;
                float step=u*15f;
                float lift=Mathf.Abs(Mathf.Sin(step))*.004f*Mathf.Sin(u*Mathf.PI);
                current.y+=lift;
                PlacePortrait(fromActor,current);
                PlacePortrait(toActor,current);
                var tilt=Quaternion.Euler(0,0,Mathf.Sin(step)*2*Mathf.Sin(u*Mathf.PI));
                fromActor.rectTransform.localRotation=toActor.rectTransform.localRotation=tilt;
            }
            // Release the portrait on the same frame that the blend reaches the actor.
            // Waiting another frame holds a stale portrait while the real actor keeps walking.
            if(time>=1)break;
            yield return null;
        }
        // The guided camera already received its final ManualUpdate in the blend above.
        if(!guided){destinationCamera.transform.position=nativePosition+(outgoingReel&&controller!=null?controller.transform.position-entryFeet:Vector3.zero);destinationCamera.orthographicSize=nativeZoom;}
        Rect actual=ActorRect(destinationCamera,destination);PlacePortrait(fromActor,actual);PlacePortrait(toActor,actual);
        LastPositionErrorPixels=Vector2.Scale(current.center-actual.center,new Vector2(Screen.width,Screen.height)).magnitude;LastHeightErrorPixels=Mathf.Abs(current.height-actual.height)*Screen.height;
        if(outgoingReel&&controller!=null)controller.CameraHandoff=false;
        RestoreCameraOwnership();
        fromActor.rectTransform.localRotation=toActor.rectTransform.localRotation=Quaternion.identity;
        if(rigidbody!=null&&!outgoingReel){rigidbody.isKinematic=wasKinematic;rigidbody.collisionDetectionMode=oldDetection;rigidbody.interpolation=oldInterpolation;}
        destination.forceRenderingOff=false;HideOverlay();ReleaseTextures();
    }
    IEnumerator EnterRoutine(string scene){
        busy=true;completed=false;restorationRequested=false;MaxReelUvError=0;EntryTravel=0;reelScroll=0;
        UnsubscribeCompletion();
        DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,true);
        handoffPhase="source capture";worstFrame=0;
        yield return new WaitForEndOfFrame(); // Capture after forest UI/ink fading has settled for this frame.
        var source=forest.ReelActorRenderer;var sourceCamera=forest.ReelViewCamera;var start=ActorRect(sourceCamera,source);BeginOverlay(sourceCamera,source);source.forceRenderingOff=true;
        forestScene=forest.gameObject.scene;forestDialogue=DialogueDisplay.Instance;if(forestDialogue!=null){forestDialogue.HideDialogue();forestDialogue.ReleaseForSceneHandoff();}
        hiddenRoots.Clear();foreach(var root in forestScene.GetRootGameObjects())if(root.activeSelf){hiddenRoots.Add(root);root.SetActive(false);}
        handoffPhase="scene activation";
        var load=preload!=null&&preloadedScene==scene?preload:SceneManager.LoadSceneAsync(scene,LoadSceneMode.Additive);preload=load;preloadedScene=scene;load.allowSceneActivation=true;
        while(!load.isDone){float dt=(DongbaInterface.Instance!=null&&DongbaInterface.Instance.ModalOpen&&DongbaInterface.Instance.CurrentPage!=DongbaInterface.Page.Loading?0:Time.unscaledDeltaTime);reelScroll+=WalkInput()*dt*.055f;backdrop.uvRect=new Rect(reelScroll,0,1,1);WalkPaper(dt,1);yield return null;}preload=null;level=SceneManager.GetSceneByName(scene);SceneManager.SetActiveScene(level);
        if(forestDialogue!=null)forestDialogue.ReleaseForSceneHandoff();
        foreach(var root in preparedRoots)if(root!=null)root.SetActive(true);preparedRoots.Clear();
        if(preparedDialogue!=null)preparedDialogue.RestoreAfterSceneHandoff();
        handoffPhase="level startup";
        var controller=FindFirstObjectByType<DioramaPlayerController>();if(controller!=null)controller.SetStageMovementLock(true);
        yield return null;yield return new WaitForEndOfFrame();
        var destination=controller!=null?controller.BodyRenderer:null;var destinationCamera=Camera.main;if(controller!=null){controller.enabled=false;if(destinationCamera!=null&&destinationCamera.GetComponent<CinemachineBrain>()==null)destinationCamera.transform.position=controller.transform.position+new Vector3(0,17,-20);}
        foreach(var root in level.GetRootGameObjects()){
            if(director==null)director=root.GetComponentInChildren<PuzzleDirectorBase>(true);
            if(beat4Director==null)beat4Director=root.GetComponentInChildren<Beat4Puzzle>(true);
            if(cutsceneDirector==null)cutsceneDirector=root.GetComponentInChildren<ScrollCutsceneDirector>(true);
        }
        if(director is Puzzle1Director){
            puzzle1Exit=director.GetComponent<Puzzle1ExitJourney>();
            if(puzzle1Exit!=null){puzzle1Exit.ExitReached+=OnCompleted;completed=puzzle1Exit.HasExited;}
            else Debug.LogError("Snake puzzle has no player-driven exit; refusing an immediate return on solve.",director);
        }
        else if(cutsceneDirector!=null){cutsceneDirector.Completed+=OnCompleted;completed=cutsceneDirector.IsFinished;}
        else if((nativeBeatExit=NativeBeatExit.Attach(level))!=null){nativeBeatExit.ExitReached+=OnCompleted;completed=nativeBeatExit.HasExited;}
        else if(director!=null){director.PuzzleCompleted+=OnCompleted;completed=director.IsCompleted;}
        if(beat4Director!=null&&nativeBeatExit==null){beat4Director.JourneyCompleted+=OnCompleted;completed|=beat4Director.IsJourneyCompleted;}
        if(destination!=null&&destinationCamera!=null)yield return MatchActor(start,destinationCamera,destination,true);else {Debug.LogError("Missing destination actor/camera for reel match");HideOverlay();ReleaseTextures();}
        if(controller!=null){controller.enabled=true;controller.SetStageMovementLock(false);}InLevel=true;DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,false);
        while(!completed){yield return null;}
        if(level.name=="Beat_3 Fox 1"&&!restorationRequested){
            yield return ContinueFoxToFeeding(false);
            if(!InLevel)yield break;
            controller=FindFirstObjectByType<DioramaPlayerController>();destination=controller.BodyRenderer;destinationCamera=Camera.main;
            while(!completed)yield return null;
        }
        if(level.name=="Beat_5 Walkthrough Hills"&&!restorationRequested){
            yield return ContinueFromHills(false);
            if(!InLevel)yield break;
            controller=FindFirstObjectByType<DioramaPlayerController>();destination=controller.BodyRenderer;destinationCamera=Camera.main;
            while(!completed)yield return null;
        }
        if(level.name=="Beat_6 Bird God"&&!restorationRequested){
            yield return ContinueFromHills(false,true);
            if(!InLevel)yield break;
            controller=FindFirstObjectByType<DioramaPlayerController>();
            while(!completed)yield return null;
        }
        bool afterShu=level.name==NativeBeatExit.ShuScene;
        DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,true);
        if(puzzle1Exit==null)yield return new WaitForSeconds(1);
        if(controller!=null){controller.SetStageMovementLock(true);controller.enabled=false;}
        restorationRequested|=afterShu;
        if(restorationRequested){
            // Post-mist Rescue-Father micro-cutscene: fade to black -> three lamps light -> Gaolequ & Father appear -> reveal Homeward Scroll.
            UnsubscribeCompletion();
            var cutscene=RescueFatherCutscene.Create(forest,false,afterShu);
            yield return cutscene.FadeToBlack(1.0f);
            var unloadRescue=SceneManager.UnloadSceneAsync(level);while(!unloadRescue.isDone)yield return null;
            level=default;preloadedScene=null;preparedDialogue=null;preparedRoots.Clear();StopPreparation();
            SceneManager.SetActiveScene(forestScene);foreach(var root in hiddenRoots)if(root!=null)root.SetActive(true);hiddenRoots.Clear();if(forestDialogue!=null)forestDialogue.RestoreAfterSceneHandoff();
            forest.SetReelActorScale(1);forest.SetReelTransitionFocus(0);resume?.Invoke();
            forest.enabled=true;forest.BeginHomewardReel(false,true);
            if(afterShu)forest.ReturnAfterShu();
            yield return null;yield return new WaitForEndOfFrame();
            if(afterShu)yield return cutscene.CallSoulAndReveal(forest);
            else yield return cutscene.PlayLampsReunionAndReveal(forest);
            InLevel=false;busy=false;entryRoutine=null;resume=null;forest.RefreshLanguagePresentation();DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,false);
            yield break;
        }
        start=ActorRect(destinationCamera,destination);BeginOverlay(destinationCamera,destination);destination.forceRenderingOff=true;UnsubscribeCompletion();
        var unload=SceneManager.UnloadSceneAsync(level);while(!unload.isDone)yield return null;
        level=default;preloadedScene=null;preparedDialogue=null;preparedRoots.Clear();StopPreparation();
        SceneManager.SetActiveScene(forestScene);foreach(var root in hiddenRoots)if(root!=null)root.SetActive(true);hiddenRoots.Clear();if(forestDialogue!=null)forestDialogue.RestoreAfterSceneHandoff();
        forest.SetReelActorScale(1);forest.SetReelTransitionFocus(0);resume?.Invoke();yield return null;yield return new WaitForEndOfFrame();
        forest.enabled=false;yield return MatchActor(start,sourceCamera,source,false);forest.enabled=true;InLevel=false;busy=false;entryRoutine=null;resume=null;forest.RefreshLanguagePresentation();DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,false);
    }
    void ReleaseTextures(){destinationBackdrop.texture=backdrop.texture=fromActor.texture=toActor.texture=null;foreach(var texture in new[]{backgroundTexture,destinationBackgroundTexture,fromTexture,toTexture})if(texture!=null){texture.Release();Destroy(texture);}backgroundTexture=destinationBackgroundTexture=fromTexture=toTexture=null;}
    // Final rescue hook: return to the shared reel first, then walk home before restoration.
    public void ReturnToForestForRestoration(){if(!InLevel)return;restorationRequested=true;completed=true;}
    void OnCompleted(){completed=true;}
    void OnDestroy(){RescueFatherCutscene.AbortActive();ReleaseMRStage();DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,false);UnsubscribeCompletion();RestoreCameraOwnership();SceneManager.sceneLoaded-=ParkPreparedScene;ReleaseTextures();if(snapshotMaterial!=null)Destroy(snapshotMaterial);}
}}
