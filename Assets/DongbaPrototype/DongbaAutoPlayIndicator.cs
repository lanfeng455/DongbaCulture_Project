using System.Collections.Generic;
using Ivan.Diorama;
using Ivan.Scroll;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongbaPrototype {
// Bottom-right three-triangle auto-play indicator shown whenever story playback
// or a cutscene advances automatically without awaiting manual player input.
[DefaultExecutionOrder(200)]
public sealed class DongbaAutoPlayIndicator : MonoBehaviour {
    static DongbaAutoPlayIndicator instance;
    static readonly HashSet<object> externalOwners = new();
    static bool hiddenForCapture;

    Canvas canvas;
    CanvasScaler canvasScaler;
    CanvasGroup group;
    RectTransform pill;
    Image[] triangles = new Image[3];
    Text label;
    Sprite triangleSprite;
    Material headsetMaterial;
    bool attachedToMR;
    float alpha;
    int lastLanguageRevision = -1;
    // Cached scene references to avoid per-frame hierarchy scans and preserve MR pose across blackout handoffs.
    Scene cachedScene;
    DioramaPlayerController cachedActor;
    StorySequencePlayer[] cachedSequences;
    ScrollCutsceneDirector cachedCutscene;
    ObliqueForest cachedForest;
    bool hadXRForest;
    Camera cachedXRCamera;
    Vector3 cachedXRStageCentre;
    float cachedXRStageWidth = 1.6f;

    public static bool Visible => instance != null && instance.alpha > .05f;
    public static void SetExternalAutoPlay(object owner, bool active) {
        if (owner == null) return;
        if (active) externalOwners.Add(owner);
        else externalOwners.Remove(owner);
    }
    public static void SetCaptureHidden(bool hidden) {
        hiddenForCapture = hidden;
        if (instance != null && instance.canvas != null && hidden) instance.canvas.enabled = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() {
        instance = null;
        externalOwners.Clear();
        hiddenForCapture = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if (instance != null) return;
        var go = new GameObject("Dongba auto-play indicator");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DongbaAutoPlayIndicator>();
    }

    void Awake() {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    void OnDestroy() {
        if (instance == this) instance = null;
        if (triangleSprite != null) { Destroy(triangleSprite.texture); Destroy(triangleSprite); }
        if (headsetMaterial != null) Destroy(headsetMaterial);
    }

    static Sprite CreateTriangleSprite() {
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "Auto-play ink triangle / UI";
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        // Clean right-pointing play triangle with soft anti-aliased ink edges.
        Vector2 a = new Vector2(5f, 4f);
        Vector2 b = new Vector2(27f, 16f);
        Vector2 c = new Vector2(5f, 28f);
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                Vector2 p = new Vector2(x + .5f, y + .5f);
                float d = Mathf.Max(Mathf.Max(SignedEdge(p, a, b), SignedEdge(p, b, c)), SignedEdge(p, c, a));
                float aEdge = 1f - Mathf.SmoothStep(-0.85f, 0.85f, d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, aEdge);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
    }

    static float SignedEdge(Vector2 p, Vector2 v1, Vector2 v2) {
        // Outward normal for CCW triangle (a->b->c where a=(5,4), b=(27,16), c=(5,28)):
        // edge e = v2 - v1, outward normal = (e.y, -e.x) / |e|
        Vector2 e = v2 - v1;
        float len = Mathf.Max(.0001f, e.magnitude);
        return ((p.x - v1.x) * e.y - (p.y - v1.y) * e.x) / len;
    }

    void EnsureUI() {
        if (canvas != null) return;
        triangleSprite = CreateTriangleSprite();
        var root = new GameObject("Auto-play indicator canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32100;
        var scaler = root.GetComponent<CanvasScaler>();
        canvasScaler = scaler;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = .5f;
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        // Compact Dongba paper pill tucked cleanly in the bottom-right corner
        // (to the right of the 74%-wide DialogueDisplay strip on 1600x900).
        pill = DongbaUIStyle.Rect("Auto-play pill", root.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 30), new Vector2(148, 42));
        var paper = DongbaUIStyle.Plate(pill, new Color(1f, 1f, 1f, .94f));
        DongbaUIStyle.EdgeShadow(paper, .14f);
        DongbaUIStyle.Stroke(pill, new Vector2(10, -9), new Vector2(2.5f, 24), DongbaUIStyle.Accent);

        for (int i = 0; i < 3; i++) {
            var triRect = DongbaUIStyle.Rect("Auto triangle " + i, pill, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(28 + i * 16, 0), new Vector2(13, 15));
            var img = triRect.gameObject.AddComponent<Image>();
            img.sprite = triangleSprite;
            img.color = DongbaUIStyle.Accent;
            img.raycastTarget = false;
            triangles[i] = img;
        }

        label = DongbaUIStyle.Label("Auto label", pill, "", new Vector2(78, -8), new Vector2(60, 26), 17);
        label.alignment = TextAnchor.MiddleCenter;
        label.color = DongbaUIStyle.Ink;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        DongbaUIStyle.Serif(label);
    }

    void RefreshSceneCache() {
        var active = SceneManager.GetActiveScene();
        if (cachedScene == active && cachedSequences != null) return;
        cachedScene = active;
        cachedActor = FindFirstObjectByType<DioramaPlayerController>();
        cachedSequences = FindObjectsByType<StorySequencePlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        cachedCutscene = FindFirstObjectByType<ScrollCutsceneDirector>(FindObjectsInactive.Include);
    }

    bool EvaluateAutoPlaying(out MRPuzzleStage mrStage, out ObliqueForest forest) {
        mrStage = null;
        forest = null;
        if (hiddenForCapture) return false;
        if (SceneManager.GetActiveScene().name == "Title") return false;
        if (DongbaInterface.GameplayBlocked || CurrentSceneSkip.Executing) return false;

        RefreshSceneCache();
        mrStage = FindFirstObjectByType<MRPuzzleStage>();
        if (cachedForest == null) cachedForest = FindFirstObjectByType<ObliqueForest>(FindObjectsInactive.Include);
        forest = cachedForest;
        if (forest != null && forest.XRTrackingControlsCamera) {
            hadXRForest = true;
            if (forest.ReelViewCamera != null) cachedXRCamera = forest.ReelViewCamera;
            cachedXRStageCentre = forest.XRStageCentre;
            if (forest.XRStageWidth > 0.01f) cachedXRStageWidth = forest.XRStageWidth;
        }

        // Never show while waiting for a manual continue key.
        var dialogue = DialogueDisplay.Instance;
        if (dialogue != null && dialogue.AcceptsManualAdvance) return false;

        // 1. Explicit auto-playing cutscenes (Rescue-Father cutscene, Beat 6 camera pan, etc.)
        if (externalOwners.Count > 0) return true;

        // 2. DialogueDisplay playing an auto-advancing line or @stage command
        if (dialogue != null && dialogue.isActiveAndEnabled && dialogue.IsPlaying && !dialogue.AcceptsManualAdvance)
            return true;

        // 3. Forest auto-playing story sequences
        if (forest != null && forest.isActiveAndEnabled && forest.IsStoryAutoPlaying)
            return true;

        // 4. Native puzzle scenes running ScrollCutsceneDirector / StorySequencePlayer / DialogueGraph / cinematic camera
        if (cachedCutscene == null) cachedCutscene = FindFirstObjectByType<ScrollCutsceneDirector>(FindObjectsInactive.Include);
        if (cachedCutscene != null && cachedCutscene.isActiveAndEnabled && cachedCutscene.IsRunning) return true;
        if (cachedActor == null) cachedActor = FindFirstObjectByType<DioramaPlayerController>();
        var actor = cachedActor;
        if (actor != null && actor.isActiveAndEnabled) {
            if (DialogueGraphPlayer.Running > 0) return true;
            if (actor.CinematicActive) return true;
            if (cachedSequences != null) {
                for (int i = 0; i < cachedSequences.Length; i++) {
                    var seq = cachedSequences[i];
                    if (seq != null && seq.SequenceRunning) return true;
                }
            }
        }
        return false;
    }

    void LateUpdate() {
        EnsureUI();
        bool active = EvaluateAutoPlaying(out var mrStage, out var forest);
        float target = active ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime * (active ? 6f : 8f));
        bool show = !hiddenForCapture && alpha > .005f;
        canvas.enabled = show;
        if (!show) return;

        // Adapt canvas mode cleanly for PICO MR vs Desktop PC.
        var root = (RectTransform)canvas.transform;
        bool mrPuzzle = mrStage != null && mrStage.Surface != null;
        bool mrForest = !mrPuzzle && ((forest != null && forest.XRTrackingControlsCamera && (forest.XRExperienceReady || RescueFatherCutscene.IsPlaying)) || (hadXRForest && RescueFatherCutscene.IsPlaying));
        if (mrPuzzle) {
            canvas.renderMode = RenderMode.WorldSpace;
            if (canvasScaler != null) canvasScaler.enabled = false;
            canvas.worldCamera = mrStage.Surface.worldCamera;
            root.sizeDelta = new Vector2(1600, 900);
            root.SetPositionAndRotation(mrStage.Surface.transform.position, mrStage.Surface.transform.rotation);
            root.localScale = mrStage.Surface.transform.lossyScale;
            ApplyMRLayer(true);
            pill.anchoredPosition = new Vector2(-24, 96); // clear MR B Controls bookmark at bottom-right
        } else if (mrForest) {
            canvas.renderMode = RenderMode.WorldSpace;
            if (canvasScaler != null) canvasScaler.enabled = false;
            Camera xrCam = (forest != null && forest.ReelViewCamera != null) ? forest.ReelViewCamera : cachedXRCamera;
            Vector3 stageCentre = forest != null ? forest.XRStageCentre : cachedXRStageCentre;
            float stageWidth = (forest != null && forest.XRStageWidth > 0.01f) ? forest.XRStageWidth : cachedXRStageWidth;
            canvas.worldCamera = xrCam;
            root.sizeDelta = new Vector2(1600, 900);
            root.SetPositionAndRotation(stageCentre, Quaternion.identity);
            root.localScale = Vector3.one * (stageWidth / 1600f);
            ApplyMRLayer(true);
            // Sit cleanly above PICO Skip story ("Hold B to skip") at bottom-right.
            pill.anchoredPosition = new Vector2(-24, 96);
        } else {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (canvasScaler != null) canvasScaler.enabled = true;
            root.localScale = Vector3.one;
            ApplyMRLayer(false);
            pill.anchoredPosition = new Vector2(-24, 30);
        }

        group.alpha = alpha;

        if (lastLanguageRevision != DongbaLanguage.Revision) {
            lastLanguageRevision = DongbaLanguage.Revision;
            label.text = DongbaLanguage.Chinese ? "自动" : "AUTO";
        }

        // Sequential three-triangle pulse wave (left -> middle -> right) with crisp contrast.
        float t = Time.unscaledTime * 2.3f;
        var idleTint = new Color(.44f, .25f, .16f, 1f);
        for (int i = 0; i < 3; i++) {
            float phase = Mathf.Repeat(t - i * .24f, 1.05f);
            float pulse = phase < .72f ? Mathf.Sin(phase / .72f * Mathf.PI) : 0f;
            float triAlpha = Mathf.Lerp(.48f, 1f, pulse);
            float triScale = Mathf.Lerp(.92f, 1.12f, pulse);
            var col = Color.Lerp(idleTint, DongbaUIStyle.Accent, pulse);
            col.a = triAlpha;
            triangles[i].color = col;
            triangles[i].rectTransform.localScale = Vector3.one * triScale;
        }
    }

    void ApplyMRLayer(bool mr) {
        if (attachedToMR == mr) return;
        attachedToMR = mr;
        int layer = mr ? 30 : 0;
        foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        if (mr && headsetMaterial == null) {
            var shader = Shader.Find("Dongba/Headset Paper UI");
            if (shader != null) headsetMaterial = new Material(shader);
        }
        foreach (var g in canvas.GetComponentsInChildren<Graphic>(true)) {
            g.material = mr ? headsetMaterial : null;
        }
    }
}
}
