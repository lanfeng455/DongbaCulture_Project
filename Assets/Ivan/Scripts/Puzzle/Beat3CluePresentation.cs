using DongbaPrototype;
using UnityEngine;
using UnityEngine.UI;
namespace Ivan.Puzzle {
// Only a remembered clue, acquired from the fox's actual dialogue before this puzzle.
public sealed class Beat3CluePresentation:MonoBehaviour {
    Beat3Puzzle puzzle;DialogueDisplay dialogue;CanvasGroup group;Text text;
    public float HintAlpha=>group==null?0:group.alpha;
    public string Instruction=>text==null?"":text.text;
    public bool HasLearnedRule=>dialogue!=null&&dialogue.HasCompletedLibraryLine(dialogue.Library,4);
    public string VisibilityDiagnostic=>$"dialogue={dialogue!=null}, learned={HasLearnedRule}, started={puzzle!=null&&puzzle.HasStarted}, completed={puzzle!=null&&puzzle.IsCompleted}, speaking={dialogue!=null&&dialogue.IsPlaying}, blocked={DongbaInterface.GameplayBlocked}, alpha={HintAlpha:F2}";
    void Start(){
        puzzle=GetComponent<Beat3Puzzle>();
        foreach(var root in gameObject.scene.GetRootGameObjects())if(dialogue==null)dialogue=root.GetComponentInChildren<DialogueDisplay>(true);
        var go=new GameObject("Fox remembered clue",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));go.transform.SetParent(transform,false);
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=80;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        group=go.GetComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
        var card=DongbaUIStyle.Rect("Remembered rule",go.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(30,-26),new Vector2(374,96));DongbaUIStyle.Plate(card,new Color(1,1,1,.88f));
        text=DongbaUIStyle.Label("White above black below",card,"",new Vector2(20,-20),new Vector2(334,58),24);
        // Unified DongbaPuzzleObjectiveHUD owns the top-left bookmark card across all puzzle scenes.
        // Keep the legacy card invisible via CanvasGroup so HintAlpha/text layout queries remain intact.
        var cardGroup=card.gameObject.AddComponent<CanvasGroup>();cardGroup.alpha=0;cardGroup.blocksRaycasts=false;cardGroup.interactable=false;
    }
    void Update(){
        if(group==null||puzzle==null)return;
        bool learned=dialogue!=null&&dialogue.HasCompletedLibraryLine(dialogue.Library,4);
        // Acknowledged final lines linger for 2.5s in this scene; that paper fade is not a conversation lock.
        bool talking=dialogue!=null&&dialogue.IsPlaying;
        bool show=learned&&puzzle.HasStarted&&!puzzle.IsCompleted&&!talking&&!DongbaInterface.GameplayBlocked;
        group.alpha=Mathf.MoveTowards(group.alpha,show?1:0,Time.unscaledDeltaTime*7);
        text.text=DongbaInterface.Choose("White above, black below.","白归高处，黑归低处。");
    }
}}
