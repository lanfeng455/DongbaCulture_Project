using DongbaPrototype;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class DialogueDisplay
{
    // The same manuscript metrics serve forest, puzzle, PC and spatial subtitles.
    const float PaperMargin = 34f, PaperInset = 32f, PaperPortraitInset = 146f;
    const float PaperPromptHeight = 34f;
    static TMP_FontAsset sharedReadingFont;
    Rect paperLastSafeArea;
    Image paperTopInk, paperBottomInk;
    internal Rect PaperSafeArea => ReadingSafeRect();
    internal string ContinuePromptText => paperContinue == null ? "" : paperContinue.text;

    static TMP_FontAsset SharedReadingFont()
    {
        if (sharedReadingFont != null) return sharedReadingFont;
        // Tracked source font, not an OS font or the separately distributed 131 MB atlas.
        var source = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
        if (source == null) return null;
        sharedReadingFont = TMP_FontAsset.CreateFontAsset(source);
        sharedReadingFont.name = "Dongba shared dialogue reading font";
        sharedReadingFont.isMultiAtlasTexturesEnabled = true;
        return sharedReadingFont;
    }

    void StylePaperTypography()
    {
        var font = ResolveFont();
        if (m_text != null)
        {
            m_text.font = font;
            m_text.fontStyle = FontStyles.Normal;
            m_text.fontSize = m_fontSize;
            m_text.lineSpacing = 5f;
            m_text.paragraphSpacing = 5f;
            m_text.enableAutoSizing = false;
        }
        if (paperContinue != null)
        {
            paperContinue.font = font;
            paperContinue.fontStyle = FontStyles.Normal;
            paperContinue.fontSize = 17f;
            paperContinue.color = DongbaUIStyle.Muted;
        }
        if (paperTopInk == null)
        {
            paperTopInk = DongbaUIStyle.Stroke(m_background.transform, new Vector2(PaperInset, -13), new Vector2(100, 1.4f), new Color(.28f, .19f, .11f, .24f));
            paperTopInk.name = "Shared upper ink edge";
            paperBottomInk = DongbaUIStyle.Stroke(m_background.transform, new Vector2(PaperInset, -13), new Vector2(100, 1.2f), new Color(.28f, .19f, .11f, .18f));
            paperBottomInk.name = "Shared lower ink edge";
            paperBottomInk.rectTransform.anchorMin = paperBottomInk.rectTransform.anchorMax = new Vector2(0, 0);
            paperBottomInk.rectTransform.anchoredPosition = new Vector2(PaperInset, 12);
        }
    }

    Rect ReadingSafeRect()
    {
        var canvas = (RectTransform)m_canvas.transform;
        var full = canvas.rect;
        if (UsesHeadsetPresentation || m_canvas.renderMode == RenderMode.WorldSpace || Screen.width < 1 || Screen.height < 1) return full;
        var safe = Screen.safeArea;
        var camera = m_canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : m_canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, safe.min, camera, out var lower) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, safe.max, camera, out var upper)) return full;
        return Rect.MinMaxRect(Mathf.Max(full.xMin, lower.x), Mathf.Max(full.yMin, lower.y),
            Mathf.Min(full.xMax, upper.x), Mathf.Min(full.yMax, upper.y));
    }

    void ApplyPaperLayout(string line)
    {
        if (m_canvas == null || m_background == null || m_text == null) return;
        var canvas = (RectTransform)m_canvas.transform;
        var safe = ReadingSafeRect();
        // Include the portrait leaf's protruding edge in the safe-area allowance.
        float width = Mathf.Max(240, Mathf.Min(canvas.rect.width * m_widthRatio, safe.width - 2 * (PaperMargin + 16)));
        float left = paperPortraitLeaf != null && paperPortraitLeaf.gameObject.activeSelf ? PaperPortraitInset : PaperInset;
        paperTextLeft = left; paperTextRight = PaperInset;
        float prompt = paperManual ? PaperPromptHeight : 0;
        m_text.fontSize = m_fontSize;
        var preferred = m_text.GetPreferredValues(line ?? "", Mathf.Max(80, width - left - PaperInset), Mathf.Infinity);
        float height = Mathf.Max(m_minHeightInPixels, preferred.y + m_textPadding.y * 2 + prompt);
        var rect = m_background.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, paperAtTop ? 1 : 0);
        rect.pivot = new Vector2(.5f, paperAtTop ? 1 : 0);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(safe.center.x - canvas.rect.center.x, paperAtTop
            ? safe.yMax - canvas.rect.yMax - PaperMargin : safe.yMin - canvas.rect.yMin + PaperMargin);
        m_background.color = m_backgroundColor;
        m_text.color = m_textColor;
        m_text.rectTransform.offsetMin = new Vector2(left, m_textPadding.y + prompt);
        m_text.rectTransform.offsetMax = new Vector2(-PaperInset, -m_textPadding.y);
        if (paperTopInk != null)
        {
            paperTopInk.rectTransform.sizeDelta = new Vector2(width - 2 * PaperInset, 1.4f);
            paperBottomInk.rectTransform.sizeDelta = new Vector2(width - 2 * PaperInset, 1.2f);
        }
        RefreshHeadsetGeometry();
    }
}
