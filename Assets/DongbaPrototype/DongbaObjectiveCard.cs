using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DongbaPrototype {
// Shared top-left bookmark-paper objective card so ObliqueForest and every puzzle
// chapter present the exact same Dongba visual style and remain consistently visible.
public sealed class DongbaObjectiveCard {
    public RectTransform Panel {get;private set;}
    public CanvasGroup Fade {get;private set;}
    public Text ChapterNumber {get;private set;}
    public Text ChapterTag {get;private set;}
    public Text Title {get;private set;}
    public Text Detail {get;private set;}
    public DongbaChapterTab Tab {get;private set;}
    string lastSignature;
    float changedAt = -10f;

    public static DongbaObjectiveCard Create(Transform parent, RectTransform healthBelow = null, bool keepExpanded = true) {
        var card = new DongbaObjectiveCard();
        var panel = DongbaUIStyle.Rect("Current objective", parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -28), new Vector2(448, 145));
        var paper = DongbaUIStyle.Plate(panel, new Color(1, 1, 1, .98f), true);
        DongbaUIStyle.EdgeShadow(paper, .10f);
        card.Panel = panel;
        card.Fade = panel.gameObject.AddComponent<CanvasGroup>();

        var ribbon = DongbaUIStyle.Rect("Chapter bookmark", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, 4), new Vector2(40, 106));
        DongbaUIStyle.Plate(ribbon, DongbaUIStyle.Accent);

        card.ChapterNumber = DongbaUIStyle.Label("Chapter number", ribbon, "II", new Vector2(3, -28), new Vector2(34, 38), 25);
        card.ChapterNumber.color = new Color(.98f, .94f, .82f);
        card.ChapterNumber.alignment = TextAnchor.MiddleCenter;
        card.ChapterNumber.verticalOverflow = VerticalWrapMode.Truncate;
        DongbaUIStyle.Serif(card.ChapterNumber);

        card.ChapterTag = DongbaUIStyle.Label("Chapter", panel, "", new Vector2(71, -16), new Vector2(320, 23), 14);
        card.ChapterTag.color = DongbaUIStyle.Accent;
        card.ChapterTag.verticalOverflow = VerticalWrapMode.Truncate;

        card.Title = DongbaUIStyle.Label("Objective", panel, "", new Vector2(69, -46), new Vector2(356, 43), 26);
        card.Title.verticalOverflow = VerticalWrapMode.Overflow;
        DongbaUIStyle.Serif(card.Title);

        card.Detail = DongbaUIStyle.Label("Objective detail", panel, "", new Vector2(71, -95), new Vector2(349, 42), 18);
        card.Detail.color = DongbaUIStyle.Muted;
        card.Detail.verticalOverflow = VerticalWrapMode.Overflow;

        var mark = DongbaUIStyle.Label("Expand chapter note", panel, "−", new Vector2(407, -15), new Vector2(22, 25), 18);
        mark.color = DongbaUIStyle.Accent;
        mark.verticalOverflow = VerticalWrapMode.Truncate;

        card.Tab = panel.gameObject.AddComponent<DongbaChapterTab>();
        card.Tab.Initialize(panel, healthBelow, ribbon, card.Title, card.Detail, mark, keepExpanded);
        return card;
    }

    public void UpdateContent(bool visible, string number, string tag, string titleText, string detailText, bool allowTabKey = true) {
        if (Panel == null) return;
        Panel.gameObject.SetActive(visible);
        if (!visible) return;
        ChapterNumber.text = number ?? "";
        ChapterTag.text = tag ?? "";
        Title.text = titleText ?? "";
        Detail.text = detailText ?? "";
        string sig = number + "|" + tag + "|" + titleText + "|" + detailText;
        if (sig != lastSignature) {
            lastSignature = sig;
            changedAt = Time.unscaledTime;
            Tab?.Reveal();
        }
        if (allowTabKey && !DialogueAdvanceInput.GameplayInputBlocked && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) {
            Tab?.Toggle();
        }
        if (Fade != null) {
            Fade.alpha = Mathf.Lerp(.68f, 1f, Mathf.Clamp01((Time.unscaledTime - changedAt) / .28f));
        }
    }
}
}
