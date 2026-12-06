using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DongbaPrototype {
// Short post-mist rescue cutscene bridging Beat_6 Bird God into HomewardReel:
// 1) Scene fades to full black;
// 2) Three warm Dongba lamps gradually illuminate one by one;
// 3) Gaolequ and Father emerge together beneath the lantern light;
// 4) Darkness and the three lamps fade away to reveal the Homeward Journey Scroll.
public sealed class RescueFatherCutscene : MonoBehaviour {
    static RescueFatherCutscene activeInstance;
    public static bool IsPlaying => activeInstance != null;

    Canvas canvas;
    CanvasGroup masterGroup;
    Image blackoutImage;
    readonly Image[] lampGlows = new Image[3];
    readonly Image[] lampCores = new Image[3];
    readonly Image[] lampBodies = new Image[3];
    readonly RectTransform[] lampRoots = new RectTransform[3];
    CanvasGroup reunionGroup;
    RectTransform gaoRect, fatherRect;
    Image gaoAura, fatherAura, gaoGlyph, fatherGlyph;
    AudioSource chimeSource;
    readonly List<Texture2D> ownedTextures = new();
    readonly List<Sprite> ownedSprites = new();
    readonly List<AudioClip> ownedClips = new();
    Material mrMaterial;

    public static void AbortActive() {
        if (activeInstance == null) return;
        var current = activeInstance;
        activeInstance = null;
        DongbaAutoPlayIndicator.SetExternalAutoPlay(current, false);
        Destroy(current.gameObject);
    }

    public static RescueFatherCutscene Create(ObliqueForest forest, bool mr) {
        AbortActive();
        var go = new GameObject("Rescue father micro-cutscene");
        DontDestroyOnLoad(go);
        var cutscene = go.AddComponent<RescueFatherCutscene>();
        activeInstance = cutscene;
        cutscene.Build(forest, mr);
        DongbaAutoPlayIndicator.SetExternalAutoPlay(cutscene, true);
        return cutscene;
    }

    void OnDestroy() {
        DongbaAutoPlayIndicator.SetExternalAutoPlay(this, false);
        if (activeInstance == this) activeInstance = null;
        foreach (var s in ownedSprites) if (s != null) Destroy(s);
        foreach (var t in ownedTextures) if (t != null) Destroy(t);
        foreach (var c in ownedClips) if (c != null) Destroy(c);
        if (mrMaterial != null) Destroy(mrMaterial);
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
                float a = Mathf.Pow(1f - r, 2.15f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return RegisterSprite(tex, size);
    }

    Sprite CreateLanternBodySprite(int size) {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++) {
            float v = (y + .5f) / size; // 0 bottom, 1 top
            for (int x = 0; x < size; x++) {
                float u = (x + .5f) / size * 2f - 1f; // -1..1
                Color col = Color.clear;

                // Delicate hanging cord at top
                if (v > .74f && Mathf.Abs(u) < .032f) {
                    col = new Color(.55f, .40f, .24f, .88f);
                }
                // Warm arched lantern cap and bottom wooden base
                else if (v >= .67f && v <= .75f && Mathf.Abs(u) < .30f) {
                    col = new Color(.30f, .20f, .12f, .95f);
                } else if (v >= .16f && v <= .22f && Mathf.Abs(u) < .24f) {
                    col = new Color(.30f, .20f, .12f, .95f);
                }
                // Paper lantern vessel (warm luminous oval with soft rim)
                else if (v > .21f && v < .68f) {
                    float ny = (v - .445f) / .235f; // -1..1
                    float halfW = .34f * Mathf.Sqrt(Mathf.Max(0f, 1f - ny * ny * .52f));
                    float dist = Mathf.Abs(u);
                    if (dist < halfW) {
                        float edge = Mathf.SmoothStep(0f, 1f, (halfW - dist) / .055f);
                        float core = Mathf.Clamp01(1f - Mathf.Sqrt((u / Mathf.Max(.05f, halfW)) * (u / Mathf.Max(.05f, halfW)) + ny * ny) * .72f);
                        Color paperWarm = Color.Lerp(new Color(.88f, .54f, .22f, .94f), new Color(1f, .94f, .72f, 1f), core);
                        // Subtle dark bronze rim outline
                        if (dist > halfW - .038f) {
                            paperWarm = Color.Lerp(new Color(.24f, .15f, .09f, .95f), paperWarm, edge * .45f);
                        }
                        col = new Color(paperWarm.r, paperWarm.g, paperWarm.b, paperWarm.a * edge);
                    }
                }
                // Small hanging tassel below base
                else if (v >= .06f && v < .16f && Mathf.Abs(u) < .042f) {
                    float fade = Mathf.InverseLerp(.06f, .15f, v);
                    col = new Color(.68f, .36f, .18f, .75f * fade);
                }

                pixels[y * size + x] = col;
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
        chimeSource = gameObject.AddComponent<AudioSource>();
        chimeSource.playOnAwake = false;
        chimeSource.spatialBlend = 0f;
        chimeSource.volume = 0.72f;

        var root = new GameObject("Rescue father canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.sortingOrder = 31500;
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
        blackoutImage.color = new Color(0.028f, 0.022f, 0.018f, 0f);
        blackoutImage.raycastTarget = false;

        Sprite glowSprite = CreateGlowSprite(128);
        Sprite lanternSprite = CreateLanternBodySprite(128);

        // Three warm hanging lamps arranged in a calm ceremonial arc above center.
        Vector2[] lampPositions = {
            new Vector2(-235f, 128f),
            new Vector2(0f, 162f),
            new Vector2(235f, 128f)
        };
        for (int i = 0; i < 3; i++) {
            var lampRoot = DongbaUIStyle.Rect("Ritual lamp " + i, root.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), lampPositions[i], new Vector2(280, 280));
            lampRoots[i] = lampRoot;

            var haloGo = DongbaUIStyle.Rect("Lamp outer glow", lampRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(360, 360));
            lampGlows[i] = haloGo.gameObject.AddComponent<Image>();
            lampGlows[i].sprite = glowSprite;
            lampGlows[i].color = new Color(.88f, .53f, .20f, 0f);
            lampGlows[i].raycastTarget = false;

            var coreGo = DongbaUIStyle.Rect("Lamp inner flame glow", lampRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(150, 150));
            lampCores[i] = coreGo.gameObject.AddComponent<Image>();
            lampCores[i].sprite = glowSprite;
            lampCores[i].color = new Color(1f, .92f, .68f, 0f);
            lampCores[i].raycastTarget = false;

            var bodyGo = DongbaUIStyle.Rect("Lamp vessel", lampRoot, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 10f), new Vector2(124, 124));
            lampBodies[i] = bodyGo.gameObject.AddComponent<Image>();
            lampBodies[i].sprite = lanternSprite;
            lampBodies[i].color = new Color(1f, 1f, 1f, 0f);
            lampBodies[i].preserveAspect = true;
            lampBodies[i].raycastTarget = false;
        }

        // Father & Gaolequ reunion container beneath the three lamps.
        var reunionGo = DongbaUIStyle.Rect("Father and son reunion", root.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, -95f), new Vector2(620, 340));
        reunionGroup = reunionGo.gameObject.AddComponent<CanvasGroup>();
        reunionGroup.alpha = 0f;
        reunionGroup.blocksRaycasts = false;

        // Warm parchment lantern-light pools behind each glyph so authentic dark-ink Dongba strokes shine clearly on black.
        gaoRect = DongbaUIStyle.Rect("Gaolequ", reunionGo, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-118f, -6f), new Vector2(220, 260));
        gaoAura = CreateFigureAura(gaoRect, glowSprite, new Vector2(280, 300));
        gaoGlyph = CreateFigureGlyph(gaoRect, DongbaUIStyle.Glyph("player_glyph"), new Vector2(178, 208), flipX: false);

        Sprite fatherSprite = forest != null && forest.InterfaceFatherSprite != null
            ? forest.InterfaceFatherSprite
            : DongbaUIStyle.Glyph("father_glyph");
        fatherRect = DongbaUIStyle.Rect("Father", reunionGo, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(118f, 4f), new Vector2(220, 270));
        fatherAura = CreateFigureAura(fatherRect, glowSprite, new Vector2(280, 310));
        fatherGlyph = CreateFigureGlyph(fatherRect, fatherSprite, new Vector2(168, 218), flipX: true);

        if (mr) {
            var shader = Shader.Find("Dongba/Headset Paper UI");
            if (shader != null) {
                mrMaterial = new Material(shader);
                foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.material = mrMaterial;
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
        }
    }

    static Image CreateFigureAura(RectTransform parent, Sprite glowSprite, Vector2 size) {
        var outer = DongbaUIStyle.Rect("Warm lantern pool", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size * 1.34f);
        var outerImg = outer.gameObject.AddComponent<Image>();
        outerImg.sprite = glowSprite;
        outerImg.color = new Color(.84f, .52f, .20f, .46f);
        outerImg.raycastTarget = false;

        var inner = DongbaUIStyle.Rect("Parchment glow", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size * .96f);
        var innerImg = inner.gameObject.AddComponent<Image>();
        innerImg.sprite = glowSprite;
        innerImg.color = new Color(.95f, .84f, .62f, .86f);
        innerImg.raycastTarget = false;
        return innerImg;
    }

    static Image CreateFigureGlyph(RectTransform parent, Sprite sprite, Vector2 size, bool flipX) {
        var rect = DongbaUIStyle.Rect("Figure glyph", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size);
        if (flipX) rect.localScale = new Vector3(-1f, 1f, 1f);
        var img = rect.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = false;
        return img;
    }

    public static Action<string> OnVerificationMilestone;

    static float StepDt() => DongbaInterface.GameplayBlocked ? 0f : Mathf.Min(0.05f, Time.unscaledDeltaTime);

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

    public IEnumerator PlayLampsReunionAndReveal(ObliqueForest forest) {
        // Gentle pentatonic chimes (D5, F#5/E5, A5 warm warm resonance) as each lamp lights up.
        AudioClip[] chimes = {
            CreateLampChime(440f),
            CreateLampChime(523.25f),
            CreateLampChime(659.25f)
        };
        bool[] chimePlayed = new bool[3];
        float[] lampStarts = { 0.10f, 0.78f, 1.46f };
        const float lampLitDur = 0.85f;
        const float lampsTotal = 2.45f;

        // Phase 2: Three lamps light up one by one in the darkness.
        float elapsed = 0f;
        while (elapsed < lampsTotal && this != null) {
            elapsed += StepDt();
            for (int i = 0; i < 3; i++) {
                float u = Mathf.Clamp01((elapsed - lampStarts[i]) / lampLitDur);
                if (u > 0.02f && !chimePlayed[i]) {
                    chimePlayed[i] = true;
                    bool soundOn = forest == null || forest.ForestSoundEnabled;
                    float vol = forest != null ? Mathf.Clamp01(forest.ForestEffectsVolume * 0.9f) : 0.72f;
                    if (soundOn && chimeSource != null && chimes[i] != null) chimeSource.PlayOneShot(chimes[i], vol);
                }
                ApplyLampVisual(i, Mathf.SmoothStep(0f, 1f, u), elapsed);
            }
            yield return null;
        }
        for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
        OnVerificationMilestone?.Invoke("lamps-lit");

        // Phase 3: Gaolequ and Father emerge side by side beneath the three glowing lamps.
        const float reunionDuration = 2.35f;
        float reunionAge = 0f;
        while (reunionAge < reunionDuration && this != null) {
            float dt = StepDt();
            reunionAge += dt;
            elapsed += dt;
            for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);

            float fatherFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(reunionAge / 0.85f));
            float gaoFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((reunionAge - 0.30f) / 0.85f));
            float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((reunionAge - 0.35f) / 1.45f));

            reunionGroup.alpha = 1f;
            SetFigureAlpha(fatherRect, fatherFade);
            SetFigureAlpha(gaoRect, gaoFade);

            // Subtle tender step toward one another beneath the lamps.
            gaoRect.anchoredPosition = new Vector2(Mathf.Lerp(-124f, -86f, approach), -6f);
            fatherRect.anchoredPosition = new Vector2(Mathf.Lerp(124f, 86f, approach), 4f);
            yield return null;
        }
        OnVerificationMilestone?.Invoke("reunion-peak");

        // Phase 4: Blackout veil and three lamps gently fade out to reveal the Homeward Scroll underneath.
        const float revealDuration = 1.65f;
        float revealAge = 0f;
        while (revealAge < revealDuration && this != null) {
            float dt = StepDt();
            revealAge += dt;
            elapsed += dt;
            for (int i = 0; i < 3; i++) ApplyLampVisual(i, 1f, elapsed);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(revealAge / revealDuration));
            masterGroup.alpha = fade;
            yield return null;
        }

        if (masterGroup != null) masterGroup.alpha = 0f;
        DongbaAutoPlayIndicator.SetExternalAutoPlay(this, false);
        if (forest != null) forest.StartDeferredHomewardDialogue();
        if (activeInstance == this) activeInstance = null;
        Destroy(gameObject);
    }

    void ApplyLampVisual(int i, float lit, float time) {
        if (lampGlows[i] == null) return;
        float flicker = 0.94f + 0.06f * Mathf.Sin(time * (3.1f + i * 0.7f) + i * 2.1f);
        float glow = lit * flicker;
        lampGlows[i].color = new Color(.88f, .53f, .20f, .58f * glow);
        lampGlows[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(.68f, 1.04f, glow);
        lampCores[i].color = new Color(1f, .92f, .68f, .86f * glow);
        lampCores[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(.62f, 1.02f, glow);
        lampBodies[i].color = new Color(1f, 1f, 1f, lit);
    }

    static void SetFigureAlpha(RectTransform figureRoot, float a) {
        if (figureRoot == null) return;
        var cg = figureRoot.GetComponent<CanvasGroup>();
        if (cg == null) cg = figureRoot.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = a;
    }
}
}
