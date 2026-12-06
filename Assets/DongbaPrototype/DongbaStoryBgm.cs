using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DongbaPrototype {
// Persistent cross-scene BGM manager that plays the team's custom "署吉泽" (Shu Jize)
// instrumental chapters seamlessly across all narrative beats, scrolls, Beat 2-6 levels,
// and the rescue cutscene—yielding smoothly whenever ObliqueForest's adaptive 3-stem
// ForestBgm is active so the entire experience has cohesive music with zero silent gaps.
public sealed class DongbaStoryBgm : MonoBehaviour {
    static DongbaStoryBgm instance;
    public static DongbaStoryBgm Ensure(ObliqueForest forest) {
        if (instance == null) {
            var go = new GameObject("Dongba Story BGM");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DongbaStoryBgm>();
            instance.Init();
        }
        if (forest != null) instance.forest = forest;
        return instance;
    }

    ObliqueForest forest;
    AudioSource slotA, slotB;
    bool usingA = true;
    string currentTrackKey = "";
    float fadeA, fadeB;
    readonly Dictionary<string, AudioClip> clipCache = new();

    void Init() {
        slotA = CreateSlot("Story BGM Slot A");
        slotB = CreateSlot("Story BGM Slot B");
    }

    AudioSource CreateSlot(string label) {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var src = child.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.priority = 196;
        src.volume = 0f;
        return src;
    }

    AudioClip GetClip(string key) {
        if (string.IsNullOrEmpty(key)) return null;
        if (clipCache.TryGetValue(key, out var cached)) return cached;
        var loaded = Resources.Load<AudioClip>("Audio/StoryBgm/" + key);
        clipCache[key] = loaded;
        return loaded;
    }

    void OnDestroy() {
        if (instance == this) instance = null;
    }

    void Update() {
        if (slotA == null || slotB == null) return;
        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

        // Keep legacy scene AudioManager's BGS & SE untouched, but mute its BGM channel
        // so dialogue/scene cues in Beat 2-6 never layer a second BGM over DongbaStoryBgm.
        var legacyAudio = global::AudioManager.Instance;
        if (legacyAudio != null) {
            if (legacyAudio.BgmVolume > 0f) legacyAudio.BgmVolume = 0f;
            if (!string.IsNullOrEmpty(legacyAudio.CurrentBgmName)) legacyAudio.StopBgm(0.1f);
        }

        EvaluateDesiredTrack(out string desiredKey, out float targetVol);
        if (!string.IsNullOrEmpty(desiredKey) && forest != null && !forest.enabled) {
            forest.StopForestBgmFromStory();
        }

        if (desiredKey != currentTrackKey) {
            currentTrackKey = desiredKey;
            usingA = !usingA;
            var incoming = usingA ? slotA : slotB;
            var clip = GetClip(desiredKey);
            if (clip != null) {
                if (incoming.clip != clip) {
                    incoming.Stop();
                    incoming.clip = clip;
                    incoming.time = 0f;
                }
                if (!incoming.isPlaying) incoming.Play();
            }
        }

        float activeTarget = string.IsNullOrEmpty(currentTrackKey) ? 0f : targetVol;
        float targetA = usingA ? activeTarget : 0f;
        float targetB = usingA ? 0f : activeTarget;

        float fadeInRate = 1.15f;
        float fadeOutRate = 1.45f;
        fadeA = Mathf.Lerp(fadeA, targetA, 1f - Mathf.Exp(-dt * (targetA > fadeA ? fadeInRate : fadeOutRate)));
        fadeB = Mathf.Lerp(fadeB, targetB, 1f - Mathf.Exp(-dt * (targetB > fadeB ? fadeInRate : fadeOutRate)));

        slotA.volume = fadeA;
        slotB.volume = fadeB;

        if (fadeA < 0.002f && targetA <= 0f && slotA.isPlaying) slotA.Stop();
        if (fadeB < 0.002f && targetB <= 0f && slotB.isPlaying) slotB.Stop();
    }

    void EvaluateDesiredTrack(out string trackKey, out float volume) {
        trackKey = "";
        volume = 0f;

        bool soundEnabled = forest == null || forest.ForestSoundEnabled;
        if (!soundEnabled) return;

        float baseVol = forest != null ? Mathf.Clamp01(forest.ForestBgmVolume * 1.15f) : 0.32f;
        if (baseVol <= 0.001f) return;

        float duck = DongbaInterface.GameplayBlocked ? 0.45f : 1f;
        if (forest != null && forest.StoryBgmDialogueDucking) duck *= 0.68f;

        // 1) Rescue-Father micro-cutscene: warm, solemn intro motif under the three sacred Dongba lamps.
        if (RescueFatherCutscene.IsPlaying) {
            trackKey = "shu_intro";
            volume = baseVol * 0.62f * duck;
            return;
        }

        // 2) Middle puzzle chapters (Beat 2 through Beat 6).
        string beatTrack = ResolveLoadedBeatTrack(out float beatGain);
        if (!string.IsNullOrEmpty(beatTrack)) {
            trackKey = beatTrack;
            volume = baseVol * beatGain * duck;
            return;
        }

        if (forest == null) return;

        // 3) Forest story beats where adaptive ForestBgm yields:
        string forestBeatTrack = forest.ResolveStoryBgmTrack(out float forestBeatGain);
        if (!string.IsNullOrEmpty(forestBeatTrack)) {
            trackKey = forestBeatTrack;
            volume = baseVol * forestBeatGain * duck;
        }
    }

    static string ResolveLoadedBeatTrack(out float gain) {
        gain = 0.85f;
        int count = SceneManager.sceneCount;
        for (int i = 0; i < count; i++) {
            var s = SceneManager.GetSceneAt(i);
            if (!s.isLoaded) continue;
            switch (s.name) {
                case "Beat_2_Cleansing_Impurity":
                    gain = 0.82f;
                    return "shu_bridge";
                case "Beat_3 Fox 1":
                    gain = 0.84f;
                    return "shu_verse";
                case "Beat_4 Bear and Pig":
                    gain = 0.86f;
                    return "shu_chorus";
                case "Beat_5 Walkthrough Hills":
                    gain = 0.88f;
                    return "shu_condensed";
                case "Beat_6 Bird God":
                    gain = 0.90f;
                    return "shu_chorus_climax";
            }
        }
        return "";
    }
}
}
