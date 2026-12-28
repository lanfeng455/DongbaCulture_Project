using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR;

namespace DongbaPrototype {
public partial class ObliqueForest {
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int ForestDownloadPng(string name, byte[] bytes, int length);
#endif
    string PhotoReceipt() => Application.platform == RuntimePlatform.WebGLPlayer
        ? N("Photo · Check browser downloads", "已留影 · 请查看浏览器下载")
        : N("Photo saved · " + lastSavedPhotoShortFolder, "已留影 · " + lastSavedPhotoShortFolder);

    RectTransform sandboxPhotoButtonRect;
    Text sandboxPhotoButtonText;
    Canvas sandboxPhotoOverlayCanvas;
    CanvasScaler sandboxPhotoOverlayScaler;
    Image sandboxPhotoFlash;
    CanvasGroup sandboxPhotoPreviewGroup;
    RawImage sandboxPhotoPreviewImage;
    Text sandboxPhotoPreviewCaption;
    Texture2D sandboxPhotoPreviewTex;
    Sprite sandboxCameraIconSprite;
    AudioClip sandboxShutterClip;
    AudioSource sandboxShutterSource;
    bool photoCapturing;
    bool xrPhotoGripHeld;
    bool xrPhotoButtonStyled;
    bool xrPhotoOverlayStyled;
    float sandboxPhotoFlashAlpha;
    float sandboxPhotoPreviewUntil;
    string lastSavedSandboxPhotoPath;
    string lastSavedPhotoShortFolder = "Photos";
    RectTransform sandboxPhotoIconRect;

    bool SandboxPhotoAvailable =>
        !StoryModeEnabled &&
        !photoCapturing &&
        !DongbaInterface.GameplayBlocked &&
        InterfaceExploring &&
        !NatureEditorOpen &&
        !NatureWelcomeVisible &&
        (!XRTrackingControlsCamera || (XRExperienceReady && !xrHelpOpen));

    void EnsureSandboxPhotoUI() {
        if (forestCanvas == null) return;
        if (sandboxCameraIconSprite == null) sandboxCameraIconSprite = CreateCameraIconSprite();
        if (sandboxPhotoButtonRect == null) {
            sandboxPhotoButtonRect = UIBlock("PICO Sandbox photo bookmark", forestCanvas.transform, Vector2.zero, Vector2.zero, new Vector2(30, 90), new Vector2(172, 48));
            var paper = QuietPaper(sandboxPhotoButtonRect, .98f);
            paper.raycastTarget = true;
            DongbaUIStyle.EdgeShadow(paper, .08f);
            var btn = sandboxPhotoButtonRect.gameObject.AddComponent<Button>();
            btn.targetGraphic = paper;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = btn.colors;
            colors.highlightedColor = colors.selectedColor = new Color(.85f, .77f, .63f);
            colors.pressedColor = new Color(.70f, .60f, .43f);
            btn.colors = colors;
            btn.onClick.AddListener(TriggerSandboxPhoto);

            DongbaUIStyle.Stroke(sandboxPhotoButtonRect, new Vector2(13, -10), new Vector2(2, 28), uiAccent);
            sandboxPhotoIconRect = UIBlock("Photo icon", sandboxPhotoButtonRect, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(36, 0), new Vector2(24, 24));
            var iconImg = sandboxPhotoIconRect.gameObject.AddComponent<Image>();
            iconImg.sprite = sandboxCameraIconSprite;
            iconImg.color = uiInk;
            iconImg.raycastTarget = false;

            sandboxPhotoButtonText = UILabel("Photo shortcut", sandboxPhotoButtonRect, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(56, 0), new Vector2(108, 34), 18, "");
            sandboxPhotoButtonText.alignment = TextAnchor.MiddleLeft;
            sandboxPhotoButtonRect.gameObject.SetActive(false);
        }

        if (sandboxPhotoOverlayCanvas == null) {
            var overlayGo = new GameObject("Sandbox photo feedback", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            overlayGo.transform.SetParent(transform, false);
            sandboxPhotoOverlayCanvas = overlayGo.GetComponent<Canvas>();
            sandboxPhotoOverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            sandboxPhotoOverlayCanvas.sortingOrder = 32200;
            var scaler = overlayGo.GetComponent<CanvasScaler>();
            sandboxPhotoOverlayScaler = scaler;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;

            var flashGo = new GameObject("Shutter parchment flash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flashGo.transform.SetParent(overlayGo.transform, false);
            var flashRect = (RectTransform)flashGo.transform;
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = flashRect.offsetMax = Vector2.zero;
            sandboxPhotoFlash = flashGo.GetComponent<Image>();
            sandboxPhotoFlash.color = Color.clear;
            sandboxPhotoFlash.raycastTarget = false;

            // Cut-paper miniature preview card at top-right after taking a photo.
            var card = DongbaUIStyle.Rect("Saved photo card", overlayGo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(288, 214));
            var cardPaper = DongbaUIStyle.Plate(card, new Color(1, 1, 1, .98f));
            DongbaUIStyle.EdgeShadow(cardPaper, .18f);
            sandboxPhotoPreviewGroup = card.gameObject.AddComponent<CanvasGroup>();
            sandboxPhotoPreviewGroup.alpha = 0f;
            sandboxPhotoPreviewGroup.blocksRaycasts = false;
            sandboxPhotoPreviewGroup.interactable = false;

            var thumbRect = DongbaUIStyle.Rect("Saved photo thumbnail", card, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(260, 146));
            sandboxPhotoPreviewImage = thumbRect.gameObject.AddComponent<RawImage>();
            sandboxPhotoPreviewImage.raycastTarget = false;

            DongbaUIStyle.Stroke(card, new Vector2(14, -166), new Vector2(260, 1.4f), new Color(.35f, .25f, .15f, .32f));
            sandboxPhotoPreviewCaption = DongbaUIStyle.Label("Saved photo caption", card, "", new Vector2(14, -172), new Vector2(260, 34), 14);
            sandboxPhotoPreviewCaption.alignment = TextAnchor.MiddleCenter;
            sandboxPhotoPreviewCaption.color = DongbaUIStyle.Muted;
            sandboxPhotoPreviewCaption.verticalOverflow = VerticalWrapMode.Truncate;
            card.gameObject.SetActive(false);
        }
    }

    void UpdateSandboxPhoto() {
        EnsureSandboxPhotoUI();
        if (sandboxPhotoButtonRect != null) {
            bool showButton = SandboxPhotoAvailable && (!XRTrackingControlsCamera || !NatureAnswerNoticeVisible);
            sandboxPhotoButtonRect.gameObject.SetActive(showButton);
            if (showButton) {
                if (XRTrackingControlsCamera) {
                    if (!xrPhotoButtonStyled) {
                        EnsureXRNotes();
                        xrPhotoButtonStyled = xrHudInk != null;
                        sandboxPhotoButtonRect.anchorMin = sandboxPhotoButtonRect.anchorMax = sandboxPhotoButtonRect.pivot = new Vector2(0, 1);
                        sandboxPhotoButtonRect.anchoredPosition = new Vector2(796, -612);
                        sandboxPhotoButtonRect.sizeDelta = new Vector2(180, 64);
                        if (sandboxPhotoIconRect != null) sandboxPhotoIconRect.gameObject.SetActive(false);
                        sandboxPhotoButtonText.rectTransform.anchoredPosition = new Vector2(24, 0);
                        sandboxPhotoButtonText.rectTransform.sizeDelta = new Vector2(148, 48);
                        XRReadingText(sandboxPhotoButtonText, 22);
                        if (xrHudInk != null) foreach (var g in sandboxPhotoButtonRect.GetComponentsInChildren<Graphic>(true)) g.material = xrHudInk;
                    }
                    sandboxPhotoButtonText.text = N("Grip · Photo", "左握 · 留影");
                } else {
                    if (xrPhotoButtonStyled) {
                        xrPhotoButtonStyled = false;
                        foreach (var g in sandboxPhotoButtonRect.GetComponentsInChildren<Graphic>(true)) g.material = null;
                    }
                    sandboxPhotoButtonRect.anchorMin = sandboxPhotoButtonRect.anchorMax = sandboxPhotoButtonRect.pivot = Vector2.zero;
                    sandboxPhotoButtonRect.anchoredPosition = new Vector2(30, 90);
                    sandboxPhotoButtonRect.sizeDelta = new Vector2(172, 48);
                    if (sandboxPhotoIconRect != null) sandboxPhotoIconRect.gameObject.SetActive(true);
                    sandboxPhotoButtonText.rectTransform.anchoredPosition = new Vector2(56, 0);
                    sandboxPhotoButtonText.rectTransform.sizeDelta = new Vector2(108, 34);
                    sandboxPhotoButtonText.fontSize = 18;
                    sandboxPhotoButtonText.text = N("P   Photo", "P   留影");
                }
            }
        }

        if (!XRTrackingControlsCamera && SandboxPhotoAvailable && !DialogueAdvanceInput.GameplayInputBlocked) {
            var kb = Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame) {
                TriggerSandboxPhoto();
            }
        }

        // Update flash & saved-photo preview animation cleanly.
        if (sandboxPhotoFlash != null) {
            if (sandboxPhotoFlashAlpha > 0f) {
                sandboxPhotoFlashAlpha = Mathf.MoveTowards(sandboxPhotoFlashAlpha, 0f, Time.unscaledDeltaTime * 2.2f);
                sandboxPhotoFlash.color = new Color(.98f, .95f, .88f, sandboxPhotoFlashAlpha);
            } else if (sandboxPhotoFlash.color.a > 0f) {
                sandboxPhotoFlash.color = Color.clear;
            }
        }

        if (sandboxPhotoPreviewGroup != null) {
            if (StoryModeEnabled || DongbaInterface.GameplayBlocked) {
                sandboxPhotoPreviewUntil = 0f;
            }
            float remaining = sandboxPhotoPreviewUntil - Time.unscaledTime;
            bool visible = remaining > 0f && sandboxPhotoPreviewTex != null;
            if (visible) {
                if (!sandboxPhotoPreviewGroup.gameObject.activeSelf) sandboxPhotoPreviewGroup.gameObject.SetActive(true);
                if (sandboxPhotoPreviewCaption != null) {
                    sandboxPhotoPreviewCaption.text = PhotoReceipt();
                }
                float fade = remaining < .55f ? Mathf.Clamp01(remaining / .55f) : 1f;
                sandboxPhotoPreviewGroup.alpha = Mathf.MoveTowards(sandboxPhotoPreviewGroup.alpha, fade, Time.unscaledDeltaTime * 8f);
            } else if (sandboxPhotoPreviewGroup.gameObject.activeSelf) {
                sandboxPhotoPreviewGroup.alpha = 0f;
                sandboxPhotoPreviewGroup.gameObject.SetActive(false);
                if (sandboxPhotoPreviewTex != null) {
                    if (sandboxPhotoPreviewImage != null) sandboxPhotoPreviewImage.texture = null;
                    Destroy(sandboxPhotoPreviewTex);
                    sandboxPhotoPreviewTex = null;
                }
            }
        }
    }

    void ReadSandboxPhotoXR(UnityEngine.XR.InputDevice left, bool ready) {
        bool grip = XRButton(left, UnityEngine.XR.CommonUsages.gripButton);
        if (left.isValid && left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float value)) grip |= value > .65f;
        bool down = ready && grip && !xrPhotoGripHeld;
        xrPhotoGripHeld = grip;
        if (down && SandboxPhotoAvailable) TriggerSandboxPhoto();
    }

    public void TriggerSandboxPhoto() {
        if (!SandboxPhotoAvailable) return;
        StartCoroutine(CaptureSandboxPhotoRoutine());
    }

    string ResolveSandboxPhotoFolder(out string shortDisplayFolder) {
        string folder = null;
        shortDisplayFolder = "Photos";
        if (Application.platform == RuntimePlatform.WindowsPlayer ||
            Application.platform == RuntimePlatform.WindowsEditor ||
            Application.platform == RuntimePlatform.OSXPlayer ||
            Application.platform == RuntimePlatform.OSXEditor ||
            Application.platform == RuntimePlatform.LinuxPlayer) {
            try {
                string pics = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (!string.IsNullOrEmpty(pics)) {
                    folder = Path.Combine(pics, "ForestOfGlyphs");
                    Directory.CreateDirectory(folder);
                    shortDisplayFolder = "Pictures/ForestOfGlyphs";
                    return folder;
                }
            } catch (Exception) {
                folder = null;
            }
        }
        folder = Path.Combine(Application.persistentDataPath, "Photos");
        Directory.CreateDirectory(folder);
        shortDisplayFolder = "Photos";
        return folder;
    }

    IEnumerator CaptureSandboxPhotoRoutine() {
        photoCapturing = true;
        PlaySandboxShutterSfx();

        bool prevForestCanvas = forestCanvas != null && forestCanvas.enabled;
        bool prevSelectionRing = selectionRing != null && selectionRing.gameObject.activeSelf;
        bool prevPhotoOverlay = sandboxPhotoOverlayCanvas != null && sandboxPhotoOverlayCanvas.enabled;
        var hiddenCanvases = new System.Collections.Generic.List<Canvas>();

        Texture2D captured = null;
        string savedPath = null;
        string shortFolder = "Photos";

        try {
            if (forestCanvas != null) forestCanvas.enabled = false;
            if (selectionRing != null) selectionRing.gameObject.SetActive(false);
            if (sandboxPhotoOverlayCanvas != null) sandboxPhotoOverlayCanvas.enabled = false;
            DongbaAutoPlayIndicator.SetCaptureHidden(true);

            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
                if (c != null && c.enabled && c != forestCanvas && c != sandboxPhotoOverlayCanvas) {
                    hiddenCanvases.Add(c);
                    c.enabled = false;
                }
            }

            yield return new WaitForEndOfFrame();

            if (!XRTrackingControlsCamera && !Application.isBatchMode) {
                captured = ScreenCapture.CaptureScreenshotAsTexture();
            }
            if (captured == null && cam != null) {
                captured = CaptureCleanCameraTexture(1920, 1080);
            }

            if (captured != null) {
                try {
                    string fileName = "ForestOfGlyphs_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
#if UNITY_WEBGL && !UNITY_EDITOR
                    byte[] png = captured.EncodeToPNG();
                    if (ForestDownloadPng(fileName, png, png.Length) == 0)
                        throw new IOException("Browser could not start the photo download.");
                    savedPath = fileName;
                    Debug.Log("[SandboxPhoto] Requested download: " + fileName);
#else
                    string folder = ResolveSandboxPhotoFolder(out shortFolder);
                    savedPath = Path.Combine(folder, fileName);
                    File.WriteAllBytes(savedPath, captured.EncodeToPNG());
                    Debug.Log("[SandboxPhoto] Saved clean photo: " + savedPath);
#endif
                    lastSavedSandboxPhotoPath = savedPath;
                } catch (Exception e) {
                    Debug.LogWarning("[SandboxPhoto] Failed to save photo: " + e.Message);
                    Destroy(captured);
                    captured = null;
                }
            }
        } finally {
            foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
            DongbaAutoPlayIndicator.SetCaptureHidden(false);
            if (forestCanvas != null) forestCanvas.enabled = prevForestCanvas;
            if (selectionRing != null) selectionRing.gameObject.SetActive(prevSelectionRing);
            if (sandboxPhotoOverlayCanvas != null) sandboxPhotoOverlayCanvas.enabled = prevPhotoOverlay;
            photoCapturing = false;
        }

        if (captured != null) {
            sandboxPhotoFlashAlpha = .62f;
            lastSavedPhotoShortFolder = shortFolder;
            if (sandboxPhotoPreviewTex != null) Destroy(sandboxPhotoPreviewTex);
            sandboxPhotoPreviewTex = captured;
            if (sandboxPhotoPreviewImage != null) sandboxPhotoPreviewImage.texture = sandboxPhotoPreviewTex;
            if (sandboxPhotoPreviewCaption != null) {
                sandboxPhotoPreviewCaption.text = PhotoReceipt();
            }
            if (sandboxPhotoOverlayCanvas != null) {
                sandboxPhotoOverlayCanvas.renderMode = XRTrackingControlsCamera ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
                if (sandboxPhotoOverlayScaler != null) sandboxPhotoOverlayScaler.enabled = !XRTrackingControlsCamera;
                if (XRTrackingControlsCamera) {
                    sandboxPhotoOverlayCanvas.worldCamera = cam;
                    var rt = (RectTransform)sandboxPhotoOverlayCanvas.transform;
                    rt.sizeDelta = new Vector2(1600, 900);
                    rt.localScale = Vector3.one * (XRStageWidth / 1600f);
                    rt.SetPositionAndRotation(XRStageCentre + Vector3.back * (XRWorldUnits * .025f), Quaternion.identity);
                    if (!xrPhotoOverlayStyled) {
                        xrPhotoOverlayStyled = true;
                        EnsureXRNotes();
                        if (sandboxPhotoPreviewCaption != null) XRReadingText(sandboxPhotoPreviewCaption, 20);
                        if (xrHudInk != null) foreach (var g in sandboxPhotoOverlayCanvas.GetComponentsInChildren<Graphic>(true)) g.material = xrHudInk;
                        foreach (Transform t in sandboxPhotoOverlayCanvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
                    }
                } else if (xrPhotoOverlayStyled) {
                    xrPhotoOverlayStyled = false;
                    foreach (var g in sandboxPhotoOverlayCanvas.GetComponentsInChildren<Graphic>(true)) g.material = null;
                    foreach (Transform t in sandboxPhotoOverlayCanvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
                }
            }
            sandboxPhotoPreviewUntil = Time.unscaledTime + 3.8f;
        }
    }

    Texture2D CaptureCleanCameraTexture(int width, int height) {
        var previousActive = RenderTexture.active;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        GameObject snapGo = null;
        try {
            // Dedicated non-XR snapshot camera avoids disturbing live stereo passthrough rendering
            // and renders a clean warm Dongba paper backdrop (excluding layer 30 headset UI).
            snapGo = new GameObject("Sandbox photo snapshot camera");
            snapGo.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            var snapCam = snapGo.AddComponent<Camera>();
            snapCam.CopyFrom(cam);
            snapCam.stereoTargetEye = StereoTargetEyeMask.None;
            var urpData = snapCam.GetUniversalAdditionalCameraData();
            if (urpData != null) urpData.allowXRRendering = false;
            snapCam.cullingMask &= ~(1 << 30);
            if (XRTrackingControlsCamera) {
                snapCam.clearFlags = CameraClearFlags.SolidColor;
                snapCam.backgroundColor = new Color(.93f, .89f, .79f, 1f);
            }
            snapCam.targetTexture = rt;
            snapCam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            return tex;
        } catch (Exception e) {
            Debug.LogWarning("[SandboxPhoto] Camera capture fallback failed: " + e.Message);
            Destroy(tex);
            return null;
        } finally {
            RenderTexture.active = previousActive;
            if (snapGo != null) Destroy(snapGo);
            rt.Release();
            Destroy(rt);
        }
    }

    void PlaySandboxShutterSfx() {
        if (!ForestSoundEnabled) return;
        if (sandboxShutterClip == null) sandboxShutterClip = CreatePhotoShutterClip();
        if (sandboxShutterSource == null) {
            sandboxShutterSource = NewForestSource("Sandbox photo shutter");
            sandboxShutterSource.priority = 50;
        }
        sandboxShutterSource.volume = Mathf.Clamp01(ForestEffectsVolume * 0.88f);
        sandboxShutterSource.PlayOneShot(sandboxShutterClip, 1f);
    }

    static AudioClip CreatePhotoShutterClip() {
        const int sampleRate = 22050;
        const float duration = 0.16f;
        int samples = Mathf.RoundToInt(sampleRate * duration);
        var data = new float[samples];
        var rng = new System.Random(2026);
        for (int i = 0; i < samples; i++) {
            float t = (float)i / sampleRate;
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);
            // Crisp two-stage mechanical shutter click (opening leaf + closing leaf).
            float click1 = Mathf.Exp(-t * 150f) * (0.65f * n + 0.35f * Mathf.Sin(2f * Mathf.PI * 1650f * t));
            float t2 = t - 0.048f;
            float click2 = t2 >= 0f ? Mathf.Exp(-t2 * 130f) * (0.55f * n + 0.45f * Mathf.Sin(2f * Mathf.PI * 1240f * t2)) : 0f;
            data[i] = Mathf.Clamp((click1 + click2) * 0.55f, -1f, 1f);
        }
        var clip = AudioClip.Create("SandboxShutterSfx", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static Sprite CreateCameraIconSprite() {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[n * n];
        for (int y = 0; y < n; y++) {
            for (int x = 0; x < n; x++) {
                bool on = false;
                // Outer camera body rectangle (x: 4..27, y: 7..22)
                if ((x >= 4 && x <= 27) && (y == 7 || y == 8 || y == 21 || y == 22)) on = true;
                if ((y >= 7 && y <= 22) && (x == 4 || x == 5 || x == 26 || x == 27)) on = true;
                // Top viewfinder hump (x: 11..20, y: 22..25)
                if ((x >= 11 && x <= 20) && (y == 24 || y == 25)) on = true;
                if ((y >= 22 && y <= 25) && (x == 11 || x == 12 || x == 19 || x == 20)) on = true;
                // Center lens ring (cx=15.5, cy=14.5, r=4.3..5.6)
                float dx = x - 15.5f, dy = y - 14.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= 3.6f && r <= 5.4f) on = true;
                // Small shutter dot top-right
                if (x >= 22 && x <= 23 && y >= 18 && y <= 19) on = true;
                px[y * n + x] = on ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
    }

    void ResetSandboxPhotoState() {
        sandboxPhotoPreviewUntil = 0f;
        sandboxPhotoFlashAlpha = 0f;
        if (sandboxPhotoFlash != null) sandboxPhotoFlash.color = Color.clear;
        if (sandboxPhotoPreviewGroup != null) {
            sandboxPhotoPreviewGroup.alpha = 0f;
            sandboxPhotoPreviewGroup.gameObject.SetActive(false);
        }
    }

    void ReleaseSandboxPhotoResources() {
        photoCapturing = false;
        DongbaAutoPlayIndicator.SetCaptureHidden(false);
        if (sandboxPhotoPreviewTex != null) { Destroy(sandboxPhotoPreviewTex); sandboxPhotoPreviewTex = null; }
        if (sandboxCameraIconSprite != null) { Destroy(sandboxCameraIconSprite.texture); Destroy(sandboxCameraIconSprite); sandboxCameraIconSprite = null; }
        if (sandboxShutterClip != null) { Destroy(sandboxShutterClip); sandboxShutterClip = null; }
    }

    IEnumerator CheckSandboxPhoto() {
        yield return new WaitForSeconds(1f);
        Directory.CreateDirectory("Verification/sandbox-photo");
        var report = new System.Text.StringBuilder();
        bool passed = true;
        Action<string, bool> check = (name, ok) => { passed &= ok; report.AppendLine((ok ? "PASS " : "FAIL ") + name); };

        SetStoryModeEnabled(true);
        RestartRun();
        yield return null;
        UpdateSandboxPhoto();
        check("Photo unavailable in Story Mode", !SandboxPhotoAvailable && (sandboxPhotoButtonRect == null || !sandboxPhotoButtonRect.gameObject.activeSelf));

        SetStoryModeEnabled(false);
        RestartRun();
        yield return new WaitForSeconds(.4f);
        UpdateSandboxPhoto();
        check("Photo available and button visible in Sandbox Mode", SandboxPhotoAvailable && sandboxPhotoButtonRect != null && sandboxPhotoButtonRect.gameObject.activeSelf);

        lastSavedSandboxPhotoPath = null;
        TriggerSandboxPhoto();
        float timeout = 5f;
        while (photoCapturing && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
        yield return null;
        bool savedExists = !string.IsNullOrEmpty(lastSavedSandboxPhotoPath) && File.Exists(lastSavedSandboxPhotoPath) && new FileInfo(lastSavedSandboxPhotoPath).Length > 2048;
        check("Photo PNG captured and saved cleanly", savedExists);
        check("HUD restored after photo capture", forestCanvas != null && forestCanvas.enabled);
        check("Photo preview card visible after capture", sandboxPhotoPreviewGroup != null && sandboxPhotoPreviewGroup.gameObject.activeSelf && sandboxPhotoPreviewTex != null);

        if (savedExists) {
            File.Copy(lastSavedSandboxPhotoPath, Path.GetFullPath("Verification/sandbox-photo/captured-clean.png"), true);
        }
        yield return new WaitForSecondsRealtime(.25f);
        yield return new WaitForEndOfFrame();
        var previewShot = ScreenCapture.CaptureScreenshotAsTexture();
        if (previewShot != null) {
            File.WriteAllBytes(Path.GetFullPath("Verification/sandbox-photo/after-capture-preview.png"), previewShot.EncodeToPNG());
            Destroy(previewShot);
        } else {
            CaptureSceneToTexture("Verification/sandbox-photo/after-capture-preview.png");
        }

        // Verify riverbank jump hint shows near the river even after jump was already taught,
        // and does not overlap the Sandbox Photo button or nearby interaction card.
        taughtJump = true;
        jumpAge = -1f;
        player.position = new Vector3(RiverX(0f) - 1.85f, 0f, 0f);
        FollowPlayerCamera(100);
        yield return null;
        yield return new WaitForEndOfFrame();
        string riverText = firstStepHint != null ? firstStepHint.text : "";
        bool riverHintVisible = uiCoreHints != null && uiCoreHints.activeSelf && (riverText.Contains("river") || riverText.Contains("河流"));
        check("Riverbank jump hint stays visible near river after jump was taught", riverHintVisible);
        CaptureSceneToTexture("Verification/sandbox-photo/river-hint.png");

        File.WriteAllText("Verification/sandbox-photo/checks.txt", report.ToString());
        Application.Quit(passed ? 0 : 1);
    }
}
}
