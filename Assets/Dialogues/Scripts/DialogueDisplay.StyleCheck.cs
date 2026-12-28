using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DongbaPrototype;
using Ivan.Scroll;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Opt-in rendered regression, never active during ordinary play.
public sealed class DialogueStyleCheck : MonoBehaviour
{
    const string Folder = "Verification/dialogue-style-20261205";
    readonly List<string> checks = new();
    int failures;
    TMP_FontAsset expectedFont;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartRequestedCheck()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--dialogue-style-check") < 0) return;
        var runner = new GameObject("Shared dialogue style verification").AddComponent<DialogueStyleCheck>();
        DontDestroyOnLoad(runner.gameObject);
    }
    void Check(string name, bool ok)
    {
        checks.Add((ok ? "PASS " : "FAIL ") + name); if (!ok) failures++;
        File.WriteAllLines(Folder + "/checks.txt", checks);
    }
    IEnumerator Shot(string file)
    {
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Folder + "/" + file + ".png", image.EncodeToPNG()); Destroy(image);
    }
    void CheckLayout(DialogueDisplay display, string context)
    {
        Canvas.ForceUpdateCanvases(); display.SubtitleText.ForceMeshUpdate();
        var panel = display.SubtitlePanel;
        var canvas = panel.GetComponentInParent<Canvas>();
        var corners = new Vector3[4];
        bool fits = true;
        foreach (var rect in panel.GetComponentsInChildren<RectTransform>(true))
        {
            if (!rect.gameObject.activeInHierarchy) continue;
            rect.GetWorldCorners(corners);
            foreach (var p in corners)
            {
                var local = canvas.transform.InverseTransformPoint(p);
                var safe = display.PaperSafeArea;
                fits &= local.x >= safe.xMin - .1f && local.x <= safe.xMax + .1f && local.y >= safe.yMin - .1f && local.y <= safe.yMax + .1f;
            }
        }
        var text = display.SubtitleText;
        Check(context + " all paper, portrait and text bounds fit the safe area", fits);
        Check(context + " measured body fits without shrinking", text.preferredHeight <= text.rectTransform.rect.height + 1 && text.fontSize == 28 && !text.enableAutoSizing);
        Check(context + " original manuscript and ink edges", panel.GetComponent<Image>().sprite == DongbaUIStyle.PaperSprite && panel.Find("Shared upper ink edge") != null && panel.Find("Shared lower ink edge") != null);
        Check(context + " shared regular font", text.font == expectedFont && text.fontStyle == FontStyles.Normal);
        var plain = Regex.Replace(text.text, "<.*?>", "");
        Check(context + " glyph coverage", plain.All(c => char.IsWhiteSpace(c) || text.font.HasCharacter(c, true, true)));
    }
    void StopSceneSequences()
    {
        foreach (var t in FindObjectsByType<StoryTripwire>(FindObjectsSortMode.None)) t.enabled = false;
        foreach (var t in FindObjectsByType<StorySequencePlayer>(FindObjectsSortMode.None)) t.enabled = false;
        foreach (var t in FindObjectsByType<ScrollPlayDirector>(FindObjectsSortMode.None)) t.enabled = false;
        foreach (var t in FindObjectsByType<ObliqueForest>(FindObjectsSortMode.None)) t.enabled = false;
        foreach (var t in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (t.GetType().Name == "Beat3Arrival" || t.GetType().Name == "Beat6Arrival" || t.GetType().Name == "ScrollCutsceneDirector") t.enabled = false;
        DialogueDisplay.Instance?.HideDialogue();
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(Folder); Application.runInBackground = true;
        float deadline = Time.realtimeSinceStartup + 30;
        while ((DialogueDisplay.Instance == null || SceneManager.GetActiveScene().name == "Title") && Time.realtimeSinceStartup < deadline) yield return null;
        Check("shared dialogue owner available", DialogueDisplay.Instance != null);
        if (DialogueDisplay.Instance == null) { Application.Quit(1); yield break; }
        Screen.SetResolution(1598, 898, false); yield return new WaitForSecondsRealtime(.3f);
        Screen.SetResolution(1600, 900, false); yield return new WaitForSecondsRealtime(.3f);
        string[] scenes = { "ObliqueForest", "Beat_2_Cleansing_Impurity", "Beat_3 Fox 1", "Beat_4 Bear and Pig", "Beat_5 Walkthrough Hills", "Beat_6 Bird God" };
        for (int i = 0; i < scenes.Length; i++)
        {
            if (SceneManager.GetActiveScene().name != scenes[i]) { yield return SceneManager.LoadSceneAsync(scenes[i]); yield return new WaitForSecondsRealtime(.5f); }
            StopSceneSequences();
            var display = DialogueDisplay.Instance;
            Check(scenes[i] + " has shared display", display != null);
            if (display == null) continue;
            display.SetCharactersPerSecond(500);
            foreach (var locale in new[] { DongbaLocale.Chinese, DongbaLocale.English })
            {
                DongbaLanguage.Set(locale, false);
                display.PlayBilingualLine("Gaolequ", "Father, the forest is quiet. The <color=#FFDC88>river</color> still runs past our home, but I can no longer hear the animals among the trees.",
                    "爹，山林安静下来了。<color=#FFDC88>河水</color>还从家门前流过，可树木之间，再也听不见动物的声音。", true);
                yield return null; display.CompleteCurrentLine(); yield return new WaitForSecondsRealtime(.35f);
                if (expectedFont == null) expectedFont = display.SubtitleText.font;
                string stamp = i + "-" + locale;
                CheckLayout(display, stamp);
                Check(stamp + " shared portrait and readable source color markup", display.PaperSpeakerGlyph != null && display.SubtitleText.text.Contains("#8A3E22") && !display.SubtitleText.text.Contains("#FFDC88"));
                Check(stamp + " desktop continue wording", display.ContinuePromptText == (locale == DongbaLocale.Chinese ? "任意键   继续" : "ANY KEY   Continue"));
                yield return Shot(stamp);
                display.HideDialogue();
            }
            if (display.Library != null)
            {
                var all = string.Join("", display.Library.Entries.Where(e => e != null).Select(e => e.content + e.chineseContent + e.speaker));
                all = Regex.Replace(all, "<.*?>", "");
                var missing = all.Distinct().Where(c => !char.IsWhiteSpace(c) && !expectedFont.HasCharacter(c, true, true)).ToArray();
                Check(scenes[i] + " full library has no missing glyphs [" + new string(missing) + "]", missing.Length == 0);
            }
        }
        var finalDisplay = DialogueDisplay.Instance;
        foreach (var resolution in new[] { new Vector2Int(1280,720), new Vector2Int(1366,768), new Vector2Int(1920,1080), new Vector2Int(2560,1440), new Vector2Int(3440,1440) })
        {
            Screen.SetResolution(resolution.x,resolution.y,false); yield return new WaitForSecondsRealtime(.4f);
            finalDisplay.PlayBilingualLine("", "The mountain keeps its silence. A path remains between the trees.", "群山沉默着，林间还留着一条路。", true);
            yield return null; finalDisplay.CompleteCurrentLine(); yield return new WaitForSecondsRealtime(.3f);
            CheckLayout(finalDisplay, "Narrator " + resolution);
            Check("Narrator has no stale portrait " + resolution, finalDisplay.PaperSpeakerGlyph == null && finalDisplay.SubtitleText.rectTransform.offsetMin.x == 32);
            yield return Shot("narrator-" + resolution.x);
        }
        finalDisplay.HideDialogue();
        var camera = Camera.main;
        // The scene's Cinemachine brain would restore its desktop lens each frame.
        // A headset owns its projection, so keep that desktop driver out of this simulation.
        foreach (var driver in camera.GetComponents<Behaviour>())
            if (driver.GetType().Name == "CinemachineBrain") driver.enabled = false;
        camera.orthographic = false; camera.fieldOfView = 60;
        finalDisplay.ConfigureHeadsetPresentation(camera,1);
        finalDisplay.PlayBilingualLine("Gaolequ", "The same paper follows my gaze, while the forest stays where it was placed.", "纸上的话留在眼前，山林仍在原来的地方。", true);
        yield return null; finalDisplay.CompleteCurrentLine(); yield return new WaitForSecondsRealtime(.35f);
        CheckLayout(finalDisplay,"Headset layout simulation");
        Check("Headset shares paper and A prompt",finalDisplay.UsesHeadsetPresentation && finalDisplay.ContinuePromptText == (DongbaLanguage.Chinese ? "A   继续" : "A   Continue"));
        var subtitleCanvas = finalDisplay.SubtitlePanel.GetComponentInParent<Canvas>();
        Check("Headset uses a head-following world-space canvas",subtitleCanvas.renderMode==RenderMode.WorldSpace && subtitleCanvas.transform.parent==camera.transform);
        var bounds=new Vector3[4];finalDisplay.SubtitlePanel.GetWorldCorners(bounds);
        checks.Add("Simulated headset projection fov="+camera.fieldOfView+", corners="+string.Join("; ",bounds.Select(p=>camera.WorldToViewportPoint(p).ToString("F3"))));
        Check("Headset paper inside lower view",bounds.All(p=>{var v=camera.WorldToViewportPoint(p);return v.z>0&&v.x>0&&v.x<1&&v.y>0&&v.y<.5f;}));
        yield return Shot("headset-layout-simulation");
        checks.Add("Headset layout only is simulated here; native A input and comfort require the MR integration/device checks.");
        File.WriteAllLines(Folder+"/checks.txt",checks);
        Application.Quit(failures==0?0:1);
    }
}
