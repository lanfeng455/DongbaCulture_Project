using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DongbaPrototype {
// Post-mist rescue cutscene bridging Beat_6 Bird God into HomewardReel:
// 1) Scene fades to full black;
// 2) Three authentic Dongba "神灯" (Dictionary Entry 1773) glyphs gradually illuminate one by one;
// 3) Father emerges in his exact Homeward Scroll position with the identical ReelPlayerInk paper-cut border;
// 4) Shu (署) emerges beside Father with the same paper-cut border, holds, then departs into the dark;
// 5) Gaolequ emerges in his exact Homeward Scroll position beside Father;
// 6) Blackout veil and the three lamps fade away, seamlessly revealing the Homeward Scroll underneath
//    with Father and Gaolequ remaining in the exact same pixels.
public sealed class RescueFatherCutscene : MonoBehaviour {
    static RescueFatherCutscene activeInstance;
    public static bool IsPlaying => activeInstance != null;

    const int k_overlaySortingOrder = 31500;
    const int k_backdropSortingOrder = 29550; // Between journeyReelCanvas (29500) and reel actors (29598..29600)
    const int k_shuSortingOrder = 29598;

    ObliqueForest boundForest;
    bool isMR,solitary;
    public static bool SolitaryReturn=>activeInstance!=null&&activeInstance.solitary;
    Canvas canvas;
    CanvasGroup masterGroup;
    Image blackoutImage;
    readonly Image[] lampGlows = new Image[3];
    readonly Image[] lampCores = new Image[3];
    readonly Image[] lampGlyphs = new Image[3];
    readonly RectTransform[] lampRoots = new RectTransform[3];
    AudioSource sfxSource;
    GameObject shuObject;
    SpriteRenderer shuRenderer;
    Material shuMaterial;
    Material mrMaterial;
    readonly List<Texture2D> ownedTextures = new();
    readonly List<Sprite> ownedSprites = new();
    readonly List<AudioClip> ownedClips = new();

    public static Action<string> OnVerificationMilestone;

    public static void AbortActive() {
        if (activeInstance == null) return;
        var current = activeInstance;
        activeInstance = null;
        DongbaAutoPlayIndicator.SetExternalAutoPlay(current, false);
        Destroy(current.gameObject);
    }

    public static RescueFatherCutscene Create(ObliqueForest forest, bool mr, bool solitary=false) {
        AbortActive();
        var go = new GameObject("Rescue father micro-cutscene");
        DontDestroyOnLoad(go);
        var cutscene = go.AddComponent<RescueFatherCutscene>();
        activeInstance = cutscene;
        cutscene.solitary=solitary;
        cutscene.Build(forest, mr);
        DongbaAutoPlayIndicator.SetExternalAutoPlay(cutscene, true);
        return cutscene;
    }

    void OnDestroy() {
        DongbaAutoPlayIndicator.SetExternalAutoPlay(this, false);
        if (boundForest != null) boundForest.SetRescueCutsceneActorAlphas(false, 1f, 1f);
        if (activeInstance == this) activeInstance = null;
        if (shuObject != null) Destroy(shuObject);
        if (shuMaterial != null) Destroy(shuMaterial);
        if (mrMaterial != null) Destroy(mrMaterial);
        foreach (var s in ownedSprites) if (s != null) Destroy(s);
        foreach (var t in ownedTextures) if (t != null) Destroy(t);
        foreach (var c in ownedClips) if (c != null) Destroy(c);
    }

    Sprite RegisterSprite(Texture2D tex, float ppu = 100f) {
        ownedTextures.Add(tex);
        var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), ppu);
        ownedSprites.Add(s);
        return s;
    }

    Sprite CreateGlowSprite(int size) {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        float half = (size - 1) * .5f;
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - r, 2.2f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return RegisterSprite(tex, size);
    }

    AudioClip CreateLampChime(float freqHz) {
        const int sampleRate = 22050;
        const float duration = 1.4f;
        int samples = Mathf.RoundToInt(sampleRate * duration);
        var data = new float[samples];
        for (int i = 0; i < samples; i++) {
            float t = (float)i / sampleRate;
            float env = Mathf.SmoothStep(0f, 1f, t / 0.025f) * Mathf.Exp(-t * 2.8f);
            float fundamental = Mathf.Sin(2f * Mathf.PI * freqHz * t);
            float overtone = 0.28f * Mathf.Sin(2f * Mathf.PI * freqHz * 2f * t) * Mathf.Exp(-t * 2.5f);
            float shimmer = 0.10f * Mathf.Sin(2f * Mathf.PI * freqHz * 3f * t) * Mathf.Exp(-t * 4.5f);
            data[i] = (fundamental + overtone + shimmer) * env * 0.26f;
        }
        var clip = AudioClip.Create("RescueLampChime_" + Mathf.RoundToInt(freqHz), samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        ownedClips.Add(clip);
        return clip;
    }

    void Build(ObliqueForest forest, bool mr) {
        boundForest = forest;
        isMR = mr;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.volume = 0.72f;

        var root = new GameObject("Rescue father canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.sortingOrder = k_overlaySortingOrder;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = .5f;
        masterGroup = root.GetComponent<CanvasGroup>();
        masterGroup.alpha = 1f;
        masterGroup.blocksRaycasts = false;
        masterGroup.interactable = false;

        if (mr && forest != null) {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = forest.ReelViewCamera;
            scaler.enabled = false;
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(1600, 900);
            rt.localScale = Vector3.one * (forest.XRStageWidth / 1600f);
            rt.SetPositionAndRotation(forest.XRStageCentre + Vector3.back * (forest.XRWorldUnits * .02f), Quaternion.identity);
        } else {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        // Full black backdrop
        var blackGo = new GameObject("Blackout veil", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        blackGo.transform.SetParent(root.transform, false);
        var blackRect = (RectTransform)blackGo.transform;
        blackRect.anchorMin = Vector2.zero;
        blackRect.anchorMax = Vector2.one;
        blackRect.offsetMin = blackRect.offsetMax = Vector2.zero;
        blackoutImage = blackGo.GetComponent<Image>();
        blackoutImage.color = new Color(0.024f, 0.019f, 0.015f, 0f);
        blackoutImage.raycastTarget = false;

        if(!solitary){
        Sprite glowSprite = CreateGlowSprite(128);
        // Dictionary 1773, printed p. 304 (PDF p. 376), main form. The paper border is baked around the scanned ink.
        Sprite lampGlyphSprite = Resources.Load<Sprite>("ApprovedArt/sacred_lamp_1773");
        if (lampGlyphSprite == null) Debug.LogError("Missing sacred lamp sprite (dictionary 1773).");

        // Three sacred Dongba "神灯" (1773) glyphs arranged in a ceremonial arc above the lower-center figures.
        Vector2[] lampPositions = {
            new Vector2(-245f, 155f),
            new Vector2(0f, 198f),
            new Vector2(245f, 155f)
        };
        for (int i = 0; i < 3; i++) {
            var lampRoot = DongbaUIStyle.Rect("Sacred Dongba lamp " + i, root.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), lampPositions[i], new Vector2(280, 280));
            lampRoots[i] = lampRoot;

            var haloGo = DongbaUIStyle.Rect("Lamp outer glow", lampRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 14f), new Vector2(360, 360));
            lampGlows[i] = haloGo.gameObject.AddComponent<Image>();
            lampGlows[i].sprite = glowSprite;
            lampGlows[i].color = new Color(.88f, .53f, .20f, 0f);
            lampGlows[i].raycastTarget = false;

            var coreGo = DongbaUIStyle.Rect("Lamp flame core glow", lampRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 22f), new Vector2(180, 180));
            lampCores[i] = coreGo.gameObject.AddComponent<Image>();
            lampCores[i].sprite = glowSprite;
            lampCores[i].color = new Color(1f, .90f, .62f, 0f);
            lampCores[i].raycastTarget = false;

            var glyphGo = DongbaUIStyle.Rect("Dongba lamp glyph 1773", lampRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(154, 154));
            lampGlyphs[i] = glyphGo.gameObject.AddComponent<Image>();
            lampGlyphs[i].sprite = lampGlyphSprite;
            lampGlyphs[i].enabled = lampGlyphSprite != null;
            lampGlyphs[i].color = new Color(1f, 1f, 1f, 0f);
            lampGlyphs[i].preserveAspect = true;
            lampGlyphs[i].raycastTarget = false;
        }

        }
        if (mr) {
            var shader = Shader.Find("Dongba/Headset Paper UI");
            if (shader != null) {
                mrMaterial = new Material(shader);
                foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.material = mrMaterial;
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
        }
    }

    void AttachBackdropBetweenReelAndActors(ObliqueForest forest) {
        if (forest == null || canvas == null) return;
        if (isMR) {
            canvas.sortingOrder = k_backdropSortingOrder;
            var rt = (RectTransform)canvas.transform;
            rt.SetPositionAndRotation(forest.XRStageCentre + Vector3.back * (forest.XRWorldUnits * .009f), Quaternion.identity);
        } else {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = forest.ReelViewCamera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = k_backdropSortingOrder;
        }
    }

    Sprite LoadShuSprite() {
        // Load full Texture2D as FullRect with bottom-center pivot so ReelPlayerInk.shader
        // (which expects 0..1 quad UVs and bottom-center pivot) renders the entire Shu glyph cleanly.
        var tex = Resources.Load<Texture2D>("ApprovedArt/shu_glyph");
        if (tex != null) {
            var created = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
            ownedSprites.Add(created);
            return created;
        }
        return Resources.Load<Sprite>("ApprovedArt/shu_glyph");
    }

    void SpawnShuActor(ObliqueForest forest, out Vector3 restPos, out Vector3 departOffset, out Vector3 baseScale) {
        restPos = Vector3.zero;
        departOffset = Vector3.left * 2f;
        baseScale = Vector3.one;
        if (forest == null || forest.HomewardFatherRenderer == null || forest.HomewardFatherArtTransform == null) return;

        Sprite shuSprite = LoadShuSprite();
        if (shuSprite == null) return;

        var fatherArt = forest.HomewardFatherArtTransform;
        var playerRenderer = forest.ReelActorRenderer;

        // Compute exact Homeward Scroll actor height on the same camera-facing plane as Father & Gaolequ.
        float actorHeight = playerRenderer != null && playerRenderer.sprite != null
            ? playerRenderer.sprite.bounds.size.y * Mathf.Abs(playerRenderer.transform.lossyScale.y)
            : forest.HomewardFatherRenderer.sprite.bounds.size.y * Mathf.Abs(fatherArt.lossyScale.y);
        actorHeight = Mathf.Max(.2f, actorHeight);
        float shuSpriteH = Mathf.Max(.01f, shuSprite.bounds.size.y);
        float scale = actorHeight * 0.86f / shuSpriteH;

        Vector3 rightAxis = isMR || forest.ReelViewCamera == null ? Vector3.right : forest.ReelViewCamera.transform.right;
        Vector3 upAxis = isMR || forest.ReelViewCamera == null ? Vector3.up : forest.ReelViewCamera.transform.up;

        // Place Shu directly on Father's exact camera-aligned plane, standing to Father's left
        // (where Gaolequ will appear after Shu departs), with bottoms aligned cleanly.
        float pivotOffsetFromBottom = -shuSprite.bounds.min.y * scale;
        restPos = fatherArt.position - rightAxis * (actorHeight * 1.12f) + upAxis * (pivotOffsetFromBottom + actorHeight * 0.02f);
        departOffset = -rightAxis * (actorHeight * 2.15f) + upAxis * (actorHeight * 0.22f);
        // Flip X negative so Shu's serpent head faces Father on the right while its tail trails left.
        baseScale = new Vector3(-scale, scale, scale);

        shuObject = new GameObject("Rescue cutscene Shu");
        shuObject.transform.SetPositionAndRotation(restPos, fatherArt.rotation);
        shuObject.transform.localScale = baseScale;
        if (isMR) shuObject.layer = 30;

        shuRenderer = shuObject.AddComponent<SpriteRenderer>();
        shuRenderer.sprite = shuSprite;
        shuRenderer.sortingOrder = k_shuSortingOrder;
        shuRenderer.color = new Color(1f, 1f, 1f, 0f);

        var inkShader = Resources.Load<Shader>("ReelPlayerInk");
        if (inkShader != null) {
            shuMaterial = new Material(inkShader);
            if (forest.ForestPaperTexture != null) shuMaterial.SetTexture("_PaperTex", forest.ForestPaperTexture);
            shuMaterial.SetFloat("_GlyphEnvelope", 1f);
            shuMaterial.SetFloat("_Blend", 1f);
            shuMaterial.SetFloat("_PaperDecline", forest.ForestPaperDecline);
            var sz = shuSprite.bounds.size;
            shuMaterial.SetVector("_GlyphSize", new Vector4(sz.x, sz.y, 0f, 0f));
            shuRenderer.sharedMaterial = shuMaterial;
        }
    }

    static float StepDt() => DongbaInterface.GameplayBlocked ? 0f : Mathf.Min(0.05f, Time.unscaledDeltaTime);

    void PlaySfx(ObliqueForest forest, AudioClip clip, float volumeScale) {
        if (clip == null || sfxSource == null) return;
        bool soundOn = forest == null || forest.ForestSoundEnabled;
        if (!soundOn) return;
        float vol = forest != null ? Mathf.Clamp01(forest.ForestEffectsVolume * volumeScale) : Mathf.Clamp01(0.72f * volumeScale);
        sfxSource.PlayOneShot(clip, vol);
    }

    public IEnumerator FadeToBlack(float duration = 1.0f) {
        float elapsed = 0f;
        while (elapsed < duration && this != null) {
            elapsed += StepDt();
            float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(.05f, duration)));
            var c = blackoutImage.color;
            c.a = a;
            blackoutImage.color = c;
            yield return null;
        }
        if (blackoutImage != null) {
            var c = blackoutImage.color;
            c.a = 1f;
            blackoutImage.color = c;
        }
    }

    // The authored farewell has already played. Reveal only the empty path home.
    public IEnumerator RevealSolitaryReturn(ObliqueForest forest) {
        for(float t=0;t<1f;t+=StepDt()){
            masterGroup.alpha=1f-Mathf.SmoothStep(0f,1f,t);
            yield return null;
        }
        masterGroup.alpha=0;
        Destroy(gameObject);
    }

    public IEnumerator PlayLampsReunionAndReveal(ObliqueForest forest) {
        boundForest = forest;
        // Hide live Father & Gaolequ before dropping the blackout canvas behind them so there is zero flash.
        if (forest != null) forest.SetRescueCutsceneActorAlphas(true, 0f, 0f);
        AttachBackdropBetweenReelAndActors(forest);

        // Wait until end of frame so ObliqueForest.LateUpdate has applied the exact Homeward Scroll
        // transforms (body.position & storyFatherArt.position) before we place Shu on the same plane.
        yield return new WaitForEndOfFrame();
        SpawnShuActor(forest, out Vector3 shuRestPos, out Vector3 shuDepartOffset, out Vector3 shuBaseScale);

        // Phase 1: Three Dongba "神灯" (1773) glyphs illuminate one by one in the darkness.
        AudioClip[] chimes = {
            CreateLampChime(440f),
            CreateLampChime(523.25f),
            CreateLampChime(659.25f)
        };
        bool[] chimePlayed = new bool[3];
        float[] lampStarts = { 0.10f, 0.72f, 1.34f };
        const float lampLitDur = 0.80f;
        const float lampsTotal = 2.25f;

        float elapsed = 0f;
        while (elapsed < lampsTotal && this != null) {
            elapsed += StepDt();
            for (int i = 0; i < 3; i++) {
                float u = Mathf.Clamp01((elapsed - lampStarts[i]) / lampLitDur);
                if (u > 0.02f && !chimePlayed[i]) {
                    chimePlayed[i] = true;
                    PlaySfx(forest, chimes[i], 0.9f);
                }
                ApplyLampVisual(i, Mathf.SmoothStep(0f, 1f, u), elapsed);
            }
            yield return null;
        }
        for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
        yield return new WaitForEndOfFrame();
        OnVerificationMilestone?.Invoke("lamps-lit");

        // Phase 2: Father emerges at his exact Homeward Scroll position with ReelPlayerInk paper border.
        const float fatherFadeDur = 1.05f;
        float phaseAge = 0f;
        while (phaseAge < fatherFadeDur && this != null) {
            float dt = StepDt();
            phaseAge += dt;
            elapsed += dt;
            for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
            float fa = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseAge / fatherFadeDur));
            if (forest != null) forest.SetRescueCutsceneActorAlphas(true, 0f, fa);
            yield return null;
        }
        if (forest != null) forest.SetRescueCutsceneActorAlphas(true, 0f, 1f);

        // Phase 3: Shu (署) emerges beside Father, holds in solemn release.
        const float shuEnterDur = 0.80f;
        const float shuHoldDur = 0.85f;
        phaseAge = 0f;
        while (phaseAge < shuEnterDur + shuHoldDur && this != null) {
            float dt = StepDt();
            phaseAge += dt;
            elapsed += dt;
            for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
            if (shuRenderer != null) {
                float sa = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseAge / shuEnterDur));
                shuRenderer.color = new Color(1f, 1f, 1f, sa);
            }
            yield return null;
        }
        if (shuRenderer != null) shuRenderer.color = Color.white;
        yield return new WaitForEndOfFrame();
        OnVerificationMilestone?.Invoke("shu-present");

        // Phase 4: Shu departs into the darkness (leaving Father free).
        AudioClip shuDepartClip = Resources.Load<AudioClip>("Audio/ForestSfx/shu_depart");
        PlaySfx(forest, shuDepartClip, 0.85f);
        const float shuDepartDur = 1.35f;
        phaseAge = 0f;
        Vector3 departScale = new Vector3(Mathf.Abs(shuBaseScale.x), shuBaseScale.y, shuBaseScale.z);
        if (shuObject != null) shuObject.transform.localScale = departScale;
        while (phaseAge < shuDepartDur && this != null) {
            float dt = StepDt();
            phaseAge += dt;
            elapsed += dt;
            for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
            float u = Mathf.Clamp01(phaseAge / shuDepartDur);
            float moveEase = Mathf.SmoothStep(0f, 1f, u);
            float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.15f) / 0.85f));
            if (shuObject != null) shuObject.transform.position = shuRestPos + shuDepartOffset * moveEase;
            if (shuRenderer != null) shuRenderer.color = new Color(1f, 1f, 1f, fadeOut);
            yield return null;
        }
        if (shuObject != null) {
            Destroy(shuObject);
            shuObject = null;
            shuRenderer = null;
        }

        // Phase 5: Gaolequ emerges at his exact Homeward Scroll position beside Father.
        const float gaoEnterDur = 0.90f;
        const float reunionHoldDur = 0.75f;
        phaseAge = 0f;
        while (phaseAge < gaoEnterDur + reunionHoldDur && this != null) {
            float dt = StepDt();
            phaseAge += dt;
            elapsed += dt;
            for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
            float ga = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseAge / gaoEnterDur));
            if (forest != null) forest.SetRescueCutsceneActorAlphas(true, ga, 1f);
            yield return null;
        }
        if (forest != null) forest.SetRescueCutsceneActorAlphas(true, 1f, 1f);
        yield return new WaitForEndOfFrame();
        OnVerificationMilestone?.Invoke("reunion-peak");

        // Phase 6: Blackout veil & three Dongba lamps fade out, revealing the Homeward Scroll underneath
        // while live Father and Gaolequ remain untouched in the exact same pixels.
        const float revealDuration = 1.55f;
        phaseAge = 0f;
        while (phaseAge < revealDuration && this != null) {
            float dt = StepDt();
            phaseAge += dt;
            elapsed += dt;
            for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phaseAge / revealDuration));
            masterGroup.alpha = fade;
            yield return null;
        }

        if (masterGroup != null) masterGroup.alpha = 0f;
        if (forest != null) {
            forest.SetRescueCutsceneActorAlphas(false, 1f, 1f);
            forest.StartDeferredHomewardDialogue();
        }
        DongbaAutoPlayIndicator.SetExternalAutoPlay(this, false);
        if (activeInstance == this) activeInstance = null;
        Destroy(gameObject);
    }

    void ApplyLampVisual(int i, float lit, float time) {
        if (lampGlows[i] == null) return;
        float flicker = 0.94f + 0.06f * Mathf.Sin(time * (3.1f + i * 0.7f) + i * 2.1f);
        float glow = lit * flicker;
        lampGlows[i].color = new Color(.88f, .53f, .20f, .54f * glow);
        lampGlows[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(.68f, 1.04f, glow);
        lampCores[i].color = new Color(1f, .90f, .62f, .78f * glow);
        lampCores[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(.62f, 1.02f, glow);
        lampGlyphs[i].color = new Color(1f, 1f, 1f, lit);
    }
}
}
