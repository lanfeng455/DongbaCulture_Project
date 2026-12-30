using System.Collections.Generic;
using Ivan.Diorama;
using Ivan.Puzzle;
using Ivan.Scroll;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongbaPrototype {
// Unified top-left bookmark-paper objective card (matching ObliqueForest) plus
// contextual riverbank jump prompt across all four puzzle chapters.
public sealed class DongbaPuzzleObjectiveHUD : MonoBehaviour {
    Canvas canvas;
    MemoryScroll memories;
    bool heardFox, sawRoad;
    DongbaObjectiveCard card;
    GameObject riverHintPanel;
    Text riverHintText;

    DioramaPlayerController player;
    ReelPortalHost portal;
    Puzzle1Presentation beat2;
    Beat3Puzzle beat3;
    Beat3CluePresentation beat3Clue;
    Beat4Puzzle beat4;
    ScrollCutsceneDirector beat5Cutscene;
    NativeBeatExit nativeExit;

    // Beat 6 live state references
    PushCollector beat6NutCollector;
    GameObject beat6Squirrel;
    GameObject beat6Bird;
    StorySequencePlayer beat6FogApproach;
    FadeOutGroup beat6Fog;
    bool beat6Scanned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        TryInstall(SceneManager.GetActiveScene());
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => TryInstall(scene);

    static bool IsPuzzleScene(string sceneName) =>
        sceneName == "Beat_2_Cleansing_Impurity" ||
        sceneName == "Beat_3 Fox 1" ||
        sceneName == "Beat_4 Bear and Pig" ||
        sceneName == "Beat_5 Walkthrough Hills" ||
        sceneName == "Beat_6 Bird God" || sceneName == NativeBeatExit.ShuScene;

    static void TryInstall(Scene scene) {
        if (!scene.IsValid() || !scene.isLoaded || !IsPuzzleScene(scene.name)) return;
        foreach (var root in scene.GetRootGameObjects()) {
            if (root.GetComponentInChildren<DongbaPuzzleObjectiveHUD>(true) != null) return;
        }
        var go = new GameObject("Dongba Unified Puzzle HUD");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<DongbaPuzzleObjectiveHUD>();
    }

    void Start() {
        BuildUI();
        BindSceneReferences();
    }

    void BuildUI() {
        var root = new GameObject("Unified puzzle objective canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = gameObject.scene.name==NativeBeatExit.ShuScene ? 30005 : 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = .5f;

        memories = gameObject.AddComponent<MemoryScroll>();
        var scrollTab = memories.Build(root.transform);
        card = DongbaObjectiveCard.Create(root.transform, scrollTab, keepExpanded: true);

        // Contextual riverbank jump prompt matching ObliqueForest's bottom-center paper bar.
        var bar = DongbaUIStyle.Rect("Riverbank jump hint", root.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 76), new Vector2(520, 52));
        riverHintPanel = bar.gameObject;
        var paper = DongbaUIStyle.Plate(bar, new Color(1, 1, 1, .98f));
        DongbaUIStyle.EdgeShadow(paper, .10f);
        DongbaUIStyle.Stroke(bar, new Vector2(17, -10), new Vector2(3, 32), DongbaUIStyle.Accent);
        riverHintText = DongbaUIStyle.Label("River jump label", bar, "", new Vector2(28, -9), new Vector2(476, 34), 20);
        riverHintText.alignment = TextAnchor.MiddleCenter;
        riverHintText.verticalOverflow = VerticalWrapMode.Truncate;
        riverHintPanel.SetActive(false);
    }

    void BindSceneReferences() {
        var scene = gameObject.scene;
        if (!scene.IsValid() || !scene.isLoaded) return;
        foreach (var root in scene.GetRootGameObjects()) {
            if (player == null) player = root.GetComponentInChildren<DioramaPlayerController>(true);
            if (beat2 == null) beat2 = root.GetComponentInChildren<Puzzle1Presentation>(true);
            if (beat3 == null) beat3 = root.GetComponentInChildren<Beat3Puzzle>(true);
            if (beat3Clue == null) beat3Clue = root.GetComponentInChildren<Beat3CluePresentation>(true);
            if (beat4 == null) beat4 = root.GetComponentInChildren<Beat4Puzzle>(true);
            if (beat5Cutscene == null) beat5Cutscene = root.GetComponentInChildren<ScrollCutsceneDirector>(true);
            if (nativeExit == null) nativeExit = root.GetComponentInChildren<NativeBeatExit>(true);
        }
        if (scene.name == "Beat_6 Bird God" && !beat6Scanned) {
            beat6Scanned = true;
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                    if (t.name == "Dictionary 松鼠") beat6Squirrel = t.gameObject;
                    else if (t.name == "Dictionary 神鸟") beat6Bird = t.gameObject;
                    else if (t.name == "Beat 6 Fog Approach") beat6FogApproach = t.GetComponent<StorySequencePlayer>();
                }
                if (beat6Fog == null) beat6Fog = root.GetComponentInChildren<FadeOutGroup>(true);
                foreach (var c in root.GetComponentsInChildren<PushCollector>(true)) {
                    if (beat6NutCollector == null && c.RequiredCount >= 3) beat6NutCollector = c;
                }
            }
        }
    }

    void LateUpdate() {
        if (card == null) return;
        if (portal == null) portal = FindFirstObjectByType<ReelPortalHost>();
        if (player == null || (gameObject.scene.name != "Beat_2_Cleansing_Impurity" && gameObject.scene.name != "Beat_5 Walkthrough Hills" && nativeExit == null)) {
            BindSceneReferences();
        }
        if (beat3 != null && beat3Clue == null) beat3Clue = beat3.GetComponent<Beat3CluePresentation>();

        bool activeScene = SceneManager.GetActiveScene() == gameObject.scene;
        bool blocked = DongbaInterface.GameplayBlocked ||
                       MRPuzzleInput.MenuOpen ||
                       CurrentSceneSkip.Executing ||
                       (portal != null && portal.PresentationTransitionActive) ||
                       (beat5Cutscene != null && beat5Cutscene.AnyBlackoutActive) ||
                       RescueFatherCutscene.IsPlaying;
        bool visible = activeScene && !blocked && !memories.Presenting;
        if (!heardFox && beat3Clue != null && beat3Clue.HasLearnedRule) {
            heardFox = true;
            MemoryScroll.Mark(this, MemoryScroll.Sign.Hear);
        }
        if (!sawRoad && beat6Fog != null && beat6Fog.HasFinished) {
            sawRoad = true;
            MemoryScroll.Mark(this, MemoryScroll.Sign.See);
        }
        bool dialoguePaper=DialogueDisplay.Instance!=null && DialogueDisplay.Instance.PaperOnScreen;
        memories.Tick(visible && !dialoguePaper && !MRPuzzleInput.Active);

        ResolveObjective(out string numeral, out string chapterTag, out string title, out string detail);
        card.UpdateContent(visible && (!dialoguePaper || gameObject.scene.name!=NativeBeatExit.ShuScene) && !string.IsNullOrEmpty(title), numeral, chapterTag, title, detail, allowTabKey: !MRPuzzleInput.Active);

        bool showRiverHint = visible && player != null && player.isActiveAndEnabled &&
                             !player.CinematicActive && !player.IsJumping && player.NearBlockingRiver &&
                             (DialogueDisplay.Instance == null || !DialogueDisplay.Instance.IsPlaying);
        if (riverHintPanel != null) {
            riverHintPanel.SetActive(showRiverHint);
            if (showRiverHint) {
                riverHintText.text = MRPuzzleInput.Active
                    ? DongbaInterface.Choose("A   Jump across the river", "A   跳过河流")
                    : DongbaInterface.Choose("SPACE   Jump across the river", "空格   跳过河流");
            }
        }
    }

    void ResolveObjective(out string numeral, out string tag, out string title, out string detail) {
        bool zh = DongbaLanguage.Chinese;
        numeral = "II";
        string sceneName = gameObject.scene.name;

        if (sceneName == "Beat_2_Cleansing_Impurity") {
            tag = zh ? "第一山 · 双蛇" : "HILL I · TWO SNAKES";
            if (beat2 != null && beat2.IsCompleted) {
                if (beat2.AwaitingPickup) {
                    title = zh ? "双蛇赠礼" : "A gift from the snakes";
                    detail = zh ? "走近白石，收下信物。" : "Walk up to the white stone to collect it.";
                    if (!MRPuzzleInput.Active && memories.HasSigns)
                        detail = zh ? "收下白石，记住你是怎么遇见它们的。" : "Take the stone. Remember how you met the snakes.";
                } else if (beat2.ExitReady) {
                    title = zh ? "前路已开" : "The path is open";
                    detail = zh ? "走到道路尽头，继续向东。" : "Follow the open path east.";
                } else {
                    title = zh ? "双蛇归洞" : "Home at last";
                    detail = zh ? "双蛇已各归其位。" : "Both snakes have returned to their places.";
                }
                return;
            }
            if (beat2 != null && beat2.OneHome) {
                title = zh ? "双蛇归洞 (1/2)" : "Snakes home (1/2)";
                detail = beat2.RemainingHint(zh);
                return;
            }
            if (beat2 != null && beat2.GazeBroken) {
                title = zh ? "目光已断" : "The gaze is broken";
                detail = beat2.HasHeightClue ? (zh ? "白归高处，黑归低处。" : "White above, black below.")
                    : (zh ? "两条蛇都能移动了。" : "Both snakes can move now.");
                return;
            }
            var clues = new List<string>(3);
            if (beat2 != null && beat2.HasHeightClue)
                clues.Add(zh ? "白归高处，黑归低处。" : "White above, black below.");
            if (beat2 != null && beat2.HasGazeClue)
                clues.Add(zh ? "两蛇相望。红石能隔开它们的目光吗？" : "Can a red stone break their gaze?");
            if (clues.Count > 0) {
                title = zh ? "记下的话" : "Remembered words";
                if (beat2 != null && beat2.HasSplit && !beat2.HasGazeClue)
                    clues.Add(zh ? "去东边的路尽头看看。" : "Look at the eastern end of the path.");
                detail = string.Join("\n", clues);
            } else if (beat2 != null && beat2.HasSplit) {
                title = zh ? "前方的路" : "The way ahead";
                detail = zh ? "走到道路尽头，探查四周。" : "Walk to the end of the path and look around.";
            } else {
                title = zh ? "探明前路" : "Explore the mountain path";
                detail = zh ? "沿山道向东前行，留意路上的动静。" : "Follow the path east and watch ahead.";
            }
            return;
        }

        if (sceneName == "Beat_3 Fox 1") {
            tag = zh ? "第二山 · 白狐" : "HILL II · THE FOX";
            if (beat3 != null && beat3.IsCompleted) {
                title = zh ? "前方的路" : "The way ahead";
                detail = zh ? "循着白狐的指引继续前行。" : "Continue onward along the fox's trail.";
            } else if (beat3Clue != null && beat3Clue.HasLearnedRule) {
                title = zh ? "记下的话" : "Remembered words";
                detail = zh ? "白归高处，黑归低处。" : "White above, black below.";
            } else {
                title = zh ? "林间寻路" : "Seek the way forward";
                detail = zh ? "沿林间小路向东走，留意白狐的踪迹。" : "Follow the forest path east. Watch for the fox.";
            }
            return;
        }

        if (sceneName == "Beat_4 Bear and Pig") {
            tag = zh ? "第三山 · 熊与猪" : "HILL III · BEAR & PIG";
            if (nativeExit != null && nativeExit.Ready) {
                title = zh ? "前方的路" : "The way ahead";
                detail = zh ? "继续向东，走到道路尽头。" : "Follow the path east to its end.";
            } else if (beat4 != null && beat4.IsSolved) {
                title = zh ? "巨兽让路" : "The path clears";
                detail = beat4.HasGrain
                    ? (zh ? "带着金粮继续向东前行。" : "Carry the golden grain east.")
                    : (zh ? "向前走去，收下它们的谢礼。" : "Step forward and accept their gratitude.");
            } else if (beat4 != null && beat4.IsSplit) {
                int fed = beat4.FedBeastCount;
                title = zh ? $"平分山果 ({fed}/2)" : $"Share the harvest ({fed}/2)";
                if (fed == 1)
                    detail = beat4.BoarFed ? (zh ? "老熊还在等它的那一半。" : "The bear is waiting for its half.")
                        : (zh ? "野猪还在等它的那一半。" : "The boar is waiting for its half.");
                else detail = zh ? "山果分成了两半，正好一人一半。" : "Two halves, one for each.";
            } else {
                title = zh ? "山道遇阻" : "A dispute on the path";
                detail = zh ? "向东查看熊与野猪，设法平息争执。" : "Head east and find a way to settle the dispute.";
            }
            return;
        }

        if (sceneName == "Beat_5 Walkthrough Hills") {
            tag = zh ? "旅途 · 群山" : "THE JOURNEY · HILLS";
            title = zh ? "跋涉前行" : "Across the mountains";
            detail = zh ? "翻越崇山峻岭，奔赴第四座山头。" : "Press on through wind and snow toward the fourth hill.";
            return;
        }

        if (sceneName == NativeBeatExit.ShuScene) {
            // Keep the journey chapter numeral used throughout the hills.
            tag=zh?"第五山 · 署":"HILL V · SHU";
            title=detail="";
            if(nativeExit==null||nativeExit.Offerings==null||nativeExit.Farewell||
                (player!=null&&player.CinematicActive)||(DialogueDisplay.Instance!=null&&DialogueDisplay.Instance.IsPlaying))return;
            var gifts=nativeExit.Offerings;
            if(!gifts.gameObject.activeInHierarchy&&!gifts.IsCompleted){
                title=zh?"循光寻父":"Find Father";
                detail=zh?"向右走，靠近火塘。":"Walk right toward the hearth.";
            }else if(!gifts.IsCompleted){
                title=(zh?"献上信物":"Offer the gifts")+"  "+gifts.Count+"/2";
                detail=zh?"将白石和金粮推到署的身边。":"Push the white stone and golden grain to Shu.";
                if(memories.Exchanging){
                    title=(zh?"向署展示记忆":"Show Shu your memories")+"  "+gifts.Count+"/"+gifts.RequiredCount;
                    detail=zh?"站在字的右侧，向左推。一次交给署一个字。":"Stand to the right and push one sign at a time left toward Shu.";
                }
            }else if(nativeExit.Reunion!=null&&!nativeExit.Reunion.HasFired){
                title=zh?"迎接父亲":"Go to Father";
                detail=zh?"向右走到父亲身边。":"Walk right to meet Father.";
            }else{
                title=zh?"踏上归途":"Head home";
                detail=zh?"带父亲向左走，沿原路返回。":"Walk left with Father.";
            }
            return;
        }
        if (sceneName == "Beat_6 Bird God") {
            tag = zh ? "第四山 · 神鸟" : "HILL IV · SACRED BIRD";
            if (nativeExit != null && nativeExit.Ready || (beat6Fog != null && beat6Fog.HasFinished)) {
                title = zh ? "踏向第五山" : "Toward the fifth hill";
                detail = zh ? "穿过散去的迷雾，继续向东救出父亲。" : "Walk east through the cleared mist to save Father.";
            } else if (beat6Bird != null && beat6Bird.activeInHierarchy) {
                title = zh ? "拜见神鸟" : "Meet the sacred bird";
                detail = zh ? "向东走近神鸟，借来明目穿过浓雾。" : "Approach the sacred bird to pierce the mist.";
            } else if (beat6Squirrel != null && beat6Squirrel.activeInHierarchy && beat6NutCollector != null && !beat6NutCollector.IsCompleted) {
                int count = beat6NutCollector.Count;
                int req = Mathf.Max(1, beat6NutCollector.RequiredCount);
                title = zh ? $"寻找松子 ({count}/{req})" : $"Gather pine nuts ({count}/{req})";
                detail = zh ? "松鼠在等松子。草丛里还有吗？" : "The squirrel needs pine nuts. Check the grass.";
            } else if (beat6NutCollector != null && beat6NutCollector.IsCompleted) {
                int req = Mathf.Max(1, beat6NutCollector.RequiredCount);
                title = zh ? $"松子已齐 ({req}/{req})" : $"Pine nuts delivered ({req}/{req})";
                detail = zh ? "松鼠正要引来神鸟，听听它怎么说。" : "Listen as the squirrel calls the sacred bird.";
            } else if (beat6FogApproach != null && beat6FogApproach.HasFired) {
                title = zh ? "寻声而去" : "Follow the rustling";
                detail = zh ? "回身查看林间草丛里的动静。" : "Head back toward the grass to find the sound.";
            } else {
                title = zh ? "穿越浓雾" : "Beyond the thick mist";
                detail = zh ? "沿山道向东探查前方的浓雾。" : "Follow the mountain path east to inspect the mist.";
            }
            return;
        }

        tag = zh ? "寻父" : "THE JOURNEY";
        title = "";
        detail = "";
    }
}
}
