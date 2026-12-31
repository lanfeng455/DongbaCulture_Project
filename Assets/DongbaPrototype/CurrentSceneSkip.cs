using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using Ivan.Diorama;
using Ivan.Scroll;
namespace DongbaPrototype {
// Current native cutscene only: no future trigger enumeration, teleport, puzzle solve or debug skip.
public sealed class CurrentSceneSkip:MonoBehaviour {
    public static bool Executing {get;private set;}
    public static bool Available {get;private set;}
    Canvas canvas;Button button;Text label;Image veil;DongbaSceneSkipButton buttonStyle;float hold,confirmUntil,started,savedScale;int quietFrames;bool released=true;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(FindFirstObjectByType<CurrentSceneSkip>()!=null)return;var go=new GameObject("Current cutscene skip");DontDestroyOnLoad(go);go.AddComponent<CurrentSceneSkip>();}
    bool Busy(){
        // The dialogue is over. Restore normal time for the journal before revealing the bird.
        if(MemoryScroll.SquirrelPause!=null)return false;
        var actor=FindFirstObjectByType<DioramaPlayerController>();if(actor==null)return false;
        var cutscene=FindFirstObjectByType<ScrollCutsceneDirector>();if(cutscene!=null&&cutscene.IsRunning)return true;
        if(DialogueGraphPlayer.Running>0||actor.CinematicActive||DialogueDisplay.Instance!=null&&DialogueDisplay.Instance.IsPlaying)return true;
        foreach(var sequence in FindObjectsByType<StorySequencePlayer>(FindObjectsSortMode.None))if(sequence.SequenceRunning)return true;
        return false;
    }
    public void Skip(){
        if(!Available||Executing)return;
        var cutscene=FindFirstObjectByType<ScrollCutsceneDirector>();
        if(cutscene!=null&&cutscene.IsRunning){
            MRPuzzleInput.MenuOpen=false;
            hold=confirmUntil=0;
            cutscene.SkipToEnd();
            return;
        }
        savedScale=Time.timeScale;started=Time.realtimeSinceStartup;Executing=true;quietFrames=0;MRPuzzleInput.MenuOpen=false;Time.timeScale=16;
    }
    void Stop(){if(Executing)Time.timeScale=savedScale;Executing=false;hold=confirmUntil=0;}
    void OnDisable(){Stop();Available=false;}
    void LateUpdate(){
        var stage=FindFirstObjectByType<MRPuzzleStage>();bool mr=stage!=null;
        var portal=FindFirstObjectByType<ReelPortalHost>();
        bool ready=!DongbaInterface.GameplayBlocked&&(portal==null||!portal.PresentationTransitionActive)&&(!mr||stage.Ready&&(stage.Source==null||stage.Source.XRExperienceReady));
        if(!ready){hold=0;released=false;} Available=ready&&Busy();
        if(Executing){quietFrames=Available?0:quietFrames+1;if(!ready||quietFrames>=3||Time.realtimeSinceStartup-started>12)Stop();}
        if(canvas==null){
            canvas=new GameObject("Current scene skip UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();canvas.transform.SetParent(transform,false);canvas.sortingOrder=32000;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);
            var cover=DongbaUIStyle.Rect("Skipping cover",canvas.transform,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);cover.anchorMax=Vector2.one;veil=cover.gameObject.AddComponent<Image>();veil.color=new Color(.92f,.88f,.78f,1);
            // LocationLabelHUD owns the outer right-hand 216px (1080p reference).
            // Reserve that lane without growing the existing 360x64 hit rectangle.
            var rect=DongbaUIStyle.Rect("Skip current scene",canvas.transform,new Vector2(1,1),new Vector2(1,1),new Vector2(-230,-28),new Vector2(360,64));button=rect.gameObject.AddComponent<Button>();
            label=DongbaUIStyle.Label("Skip",rect,"",new Vector2(10,-8),new Vector2(340,48),24);buttonStyle=DongbaSceneSkipButton.Attach(button,label);
            button.onClick.AddListener(()=>{if(Time.unscaledTime<confirmUntil)Skip();else confirmUntil=Time.unscaledTime+4;});
        }
        canvas.gameObject.SetActive(Available||Executing);if(!canvas.gameObject.activeSelf){hold=0;return;}
        var root=(RectTransform)canvas.transform;
        if(mr){canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=stage.Surface.worldCamera;root.sizeDelta=new Vector2(1600,900);root.SetPositionAndRotation(stage.Surface.transform.position,stage.Surface.transform.rotation);root.localScale=stage.Surface.transform.lossyScale;
            var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);bool held=right.isValid&&right.TryGetFeatureValue(CommonUsages.secondaryButton,out bool b)&&b;
#if UNITY_EDITOR
            if(MRPuzzleInput.Simulate)held=MRPuzzleInput.TestB;
#endif
            if(!held){released=true;hold=0;}else if(released){hold+=Time.unscaledDeltaTime;if(hold>=1.3f){released=false;Skip();}}
        }else {canvas.renderMode=RenderMode.ScreenSpaceOverlay;root.localScale=Vector3.one;}
        veil.gameObject.SetActive(Executing);button.interactable=!Executing;
        label.text=DongbaLanguage.Chinese?(Executing?"正在跳过…":mr?"长按 B 跳过":Time.unscaledTime<confirmUntil?"再次点击确认":"跳过剧情"):(Executing?"Skipping…":mr?"Hold B to skip":Time.unscaledTime<confirmUntil?"Click again to confirm":"Skip scene");
        buttonStyle.SetPresentation(!mr&&Time.unscaledTime<confirmUntil,mr,hold/1.3f);
    }
}}
