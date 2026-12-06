using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongbaPrototype {
// Opt-in desktop review tool. It shares the real reel and handoffs, not puzzle results.
public sealed partial class JourneyLinksPreview:MonoBehaviour {
    public static bool Requested=>Array.IndexOf(Environment.GetCommandLineArgs(),"--journey-links-preview")>=0||Checking;
    static bool Checking=>Array.IndexOf(Environment.GetCommandLineArgs(),"--journey-links-check")>=0;
    ObliqueForest source;Canvas canvas;Text route,actionLabel;Button next;bool waiting,started;string warning="";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot(){
        if(!Requested||FindFirstObjectByType<JourneyLinksPreview>()!=null)return;
        var go=new GameObject("Opt-in journey links preview");DontDestroyOnLoad(go);go.AddComponent<JourneyLinksPreview>();
    }
    IEnumerator Start(){
        while(SceneManager.GetActiveScene().name!="ObliqueForest"||(source=FindFirstObjectByType<ObliqueForest>())==null)yield return null;
        yield return new WaitForSecondsRealtime(1);
        // The PC launcher is not installed as a new MR player control.
        if(source.XRTrackingControlsCamera){Destroy(gameObject);yield break;}
        source.StartJourneyLinksPreview();started=true;
        canvas=new GameObject("Journey links review strip",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();canvas.transform.SetParent(transform,false);
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=31990;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        var plate=DongbaUIStyle.Rect("Route strip",canvas.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(24,-20),new Vector2(650,112));DongbaUIStyle.Plate(plate,Color.white);
        route=DongbaUIStyle.Label("Route",plate,"",new Vector2(20,-10),new Vector2(610,32),22);
        next=DongbaUIStyle.Button(plate,"",new Vector2(0,-46),new Vector2(640,58),RequestNext);actionLabel=next.GetComponentInChildren<Text>();
        if(Checking)StartCoroutine(CheckLinks());
    }
    void Update(){
        if(!started||canvas==null)return;
        if(SceneManager.GetActiveScene().name=="Title"||source==null){Destroy(gameObject);return;}
        var host=FindFirstObjectByType<ReelPortalHost>();bool level=host!=null&&host.InLevel;
        canvas.gameObject.SetActive(!DongbaInterface.GameplayBlocked&&(host==null||!host.PresentationTransitionActive));
        route.text=DongbaInterface.Choose("LINKS PREVIEW  ·  ","串关体验  ·  ")+"Beat 2 → (3 + 4) → (5 + 6)";
        next.interactable=level&&!waiting;
        string activeScene=SceneManager.GetActiveScene().name;
        actionLabel.text=warning.Length>0?warning:waiting?DongbaInterface.Choose("Finishing the current introduction…","正在结束本段演出…"):level?(activeScene=="Beat_3 Fox 1"?DongbaInterface.Choose("Finish fox scene → feeding scene","结束狐狸段 → 分食场景"):activeScene=="Beat_5 Walkthrough Hills"?DongbaInterface.Choose("Skip hills journey → fourth hill","略过跋涉过场 → 第四座山"):DongbaInterface.Choose("Skip puzzle → continue the reel","略过解谜 → 下一段卷轴")):source.JourneyReelNextScene==null?DongbaInterface.Choose("All five links visited · Esc to leave","五段衔接已走完 · Esc 退出"):DongbaInterface.Choose("Hold D / Right to walk into the next chapter","按 D／右方向键，走入下一关");
    }
    void RequestNext(){if(waiting)return;var host=FindFirstObjectByType<ReelPortalHost>();if(host==null||!host.InLevel||host.PresentationTransitionActive||DongbaInterface.GameplayBlocked)return;StartCoroutine(ReturnToReel(host));}
    IEnumerator ReturnToReel(ReelPortalHost host){
        waiting=true;warning="";float until=Time.realtimeSinceStartup+35;int quiet=0;
        while(host!=null&&host.InLevel&&Time.realtimeSinceStartup<until){
            if(DongbaInterface.GameplayBlocked){yield return null;continue;}
            if(CurrentSceneSkip.Available&&!CurrentSceneSkip.Executing){FindFirstObjectByType<CurrentSceneSkip>()?.Skip();quiet=0;}
            if(CurrentSceneSkip.Available||CurrentSceneSkip.Executing)quiet=0;else quiet++;
            if(quiet>=6&&host.ReturnFromLinksPreview())break;
            yield return null;
        }
        if(host!=null&&host.InLevel&&!host.PresentationTransitionActive)warning=DongbaInterface.Choose("Finish this dialogue, then click again.","请先结束当前对白，再点一次。");
        waiting=false;
    }
}
public partial class ObliqueForest {
    public void StartJourneyLinksPreview(){if(!JourneyLinksPreview.Requested)return;SetStoryModeEnabled(true);RestartRun();JumpToDeveloperReel();}
}
public partial class ReelPortalHost {
    public bool ReturnFromLinksPreview(){
        if(!JourneyLinksPreview.Requested||!InLevel||PresentationTransitionActive||DongbaInterface.GameplayBlocked||CurrentSceneSkip.Available||CurrentSceneSkip.Executing)return false;
        completed=true;return true;
    }
}
}
