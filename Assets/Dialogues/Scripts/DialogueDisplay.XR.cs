using UnityEngine;
using UnityEngine.UI;

public partial class DialogueDisplay
{
    Camera headsetCamera;
    float headsetWorldUnits = 1f;
    bool headsetPresentationVisible = true;
    Material headsetPaperMaterial;
    Shader headsetTextShader;
    readonly System.Collections.Generic.List<Material> headsetTextMaterials = new();
    readonly System.Collections.Generic.HashSet<int> headsetStyledGraphics = new();
    readonly System.Collections.Generic.Dictionary<int, TMPro.TMP_FontAsset> headsetStyledFonts = new();
    readonly System.Collections.Generic.List<Graphic> headsetGraphics = new();
    internal bool UsesHeadsetPresentation => headsetCamera != null;
    internal string HeadsetContinuePrompt => DongbaPrototype.DongbaLanguage.Chinese ? "A   继续" : "A   Continue";

    // Reuse our paper strip, portraits, typography and dialogue playback. Only its
    // canvas placement changes for the headset; it no longer belongs to the side HUD.
    public void ConfigureHeadsetPresentation(Camera camera, float worldUnitsPerMetre)
    {
        if (camera == null) return;
        headsetWorldUnits = worldUnitsPerMetre;
        if (headsetCamera == camera && m_canvas != null && m_canvas.transform.parent == camera.transform) { RefreshHeadsetGeometry(); return; }
        EnsureUi();
        headsetCamera = camera;
        SetPaperPresentation(false, paperManual);
        m_canvas.renderMode = RenderMode.WorldSpace;
        m_canvas.worldCamera = camera;
        m_canvas.sortingOrder = 30010;
        var rect = (RectTransform)m_canvas.transform;
        rect.SetParent(camera.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = m_referenceResolution;
        rect.localRotation = Quaternion.identity;
        var scaler = m_canvas.GetComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 4;
        ApplyLayout();
        if (m_visibleEntry != null) FitBackgroundToText(FormatLine(m_visibleEntry));
        ApplyHeadsetReadability();
    }

    void RefreshHeadsetGeometry()
    {
        if (!UsesHeadsetPresentation || m_canvas == null || m_canvas.renderMode != RenderMode.WorldSpace || m_background == null) return;
        var rect = (RectTransform)m_canvas.transform;
        var panel = m_background.rectTransform;
        // Recompute from the shared paper's measured height, including longer English
        // lines. Changing typography must not leave the headset at an old layout.
        const float distance = 1.1f, stripWidth = 1.12f, downAngle = 18f;
        float metresPerPixel = stripWidth / Mathf.Max(1, panel.rect.width);
        float centre = panel.localPosition.y + panel.rect.center.y;
        float localUnits = headsetWorldUnits / Mathf.Max(.0001f, headsetCamera.transform.lossyScale.x);
        rect.localScale = Vector3.one * (metresPerPixel * localUnits);
        rect.localPosition = new Vector3(0, -distance * Mathf.Tan(downAngle * Mathf.Deg2Rad) - centre * metresPerPixel, distance) * localUnits;
        rect.localRotation = Quaternion.identity;
    }

    public void SetHeadsetPresentationVisible(bool visible)
    {
        headsetPresentationVisible = visible;
        if (UsesHeadsetPresentation && m_canvas != null)
            m_canvas.enabled = visible && (DongbaPrototype.DongbaInterface.Instance == null || !DongbaPrototype.DongbaInterface.Instance.ModalOpen);
    }

    void ApplyHeadsetReadability()
    {
        if (!UsesHeadsetPresentation) return;
        // A real world-space canvas gives both eyes the same comfortable depth.
        // UI-only materials keep a nearby table or tree from cutting through it.
        if (headsetPaperMaterial == null)
            headsetPaperMaterial = new Material(Shader.Find("Dongba/Headset Paper UI"));
        if (headsetTextShader == null) headsetTextShader = Resources.Load<Material>("HeadsetTextOverlay").shader;
        m_canvas.GetComponentsInChildren(true, headsetGraphics);
        foreach (var graphic in headsetGraphics)
        {
            if (graphic is TMPro.TMP_Text text)
            {
                if (headsetStyledFonts.TryGetValue(graphic.GetInstanceID(), out var oldFont) && oldFont == text.font && text.fontSharedMaterial.shader == headsetTextShader) continue;
                var material = new Material(text.fontSharedMaterial);
                material.shader = headsetTextShader;
                text.fontSharedMaterial = material;
                headsetTextMaterials.Add(material);
                headsetStyledFonts[graphic.GetInstanceID()] = text.font;
            }
            else if (graphic is TMPro.TMP_SubMeshUI submesh && submesh.sharedMaterial != null && submesh.sharedMaterial.shader != headsetTextShader)
            {
                // Dynamic CJK atlases can create submeshes after the first line.
                var material = new Material(submesh.sharedMaterial);
                material.shader = headsetTextShader;
                submesh.sharedMaterial = material;
                headsetTextMaterials.Add(material);
            }
            else if (graphic is Image && headsetStyledGraphics.Add(graphic.GetInstanceID())) graphic.material = headsetPaperMaterial;
        }
    }

    void ReleaseHeadsetPresentation()
    {
        if (headsetPaperMaterial != null) Destroy(headsetPaperMaterial);
        foreach (var material in headsetTextMaterials) if (material != null) Destroy(material);
        headsetTextMaterials.Clear();
        headsetStyledFonts.Clear();
        if (UsesHeadsetPresentation && m_canvas != null) Destroy(m_canvas.gameObject);
    }
}
