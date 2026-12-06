using System.Collections;
using Ivan.Diorama;
using Ivan.Scroll;
using Unity.Cinemachine;
using UnityEngine;

namespace DongbaPrototype {
// Smooths camera motion across Beat_6 Bird God and choreographs a gentle
// cinematic camera pan between the pine-nut / squirrel clearing and the
// sacred bird so the shift between the two sections feels fluid and cohesive.
public sealed class Beat6CameraTransition : MonoBehaviour {
    CinemachineCamera vcam;
    CinemachineFollow follow;
    DioramaPlayerController player;
    Transform focusProxy;
    Transform squirrel;
    Transform bird;
    StorySequencePlayer squirrelMeeting;
    StorySequencePlayer birdMeeting;

    bool birdTransitionPlayed;
    bool birdWasActive;
    bool inTransition;
    float baseOrthoSize = 8.5f;
    Vector3 proxyVelocity;

    void Start() {
        BindReferences();
        if (follow != null) {
            var tracker = follow.TrackerSettings;
            tracker.PositionDamping = new Vector3(0.65f, 0.55f, 0.65f);
            follow.TrackerSettings = tracker;
        }
        if (vcam != null) baseOrthoSize = vcam.Lens.OrthographicSize;
        if (bird != null) birdWasActive = bird.gameObject.activeInHierarchy;
    }

    void OnDestroy() {
        DongbaAutoPlayIndicator.SetExternalAutoPlay(this, false);
        RestorePlayerFollow();
        if (focusProxy != null) Destroy(focusProxy.gameObject);
    }

    void BindReferences() {
        var scene = gameObject.scene;
        if (!scene.IsValid() || !scene.isLoaded) return;
        foreach (var root in scene.GetRootGameObjects()) {
            if (vcam == null) vcam = root.GetComponentInChildren<CinemachineCamera>(true);
            if (follow == null) follow = root.GetComponentInChildren<CinemachineFollow>(true);
            if (player == null) player = root.GetComponentInChildren<DioramaPlayerController>(true);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                if (squirrel == null && t.name == "Dictionary 松鼠") squirrel = t;
                else if (bird == null && t.name == "Dictionary 神鸟") bird = t;
                else if (squirrelMeeting == null && t.name == "Beat 6 Squirrel Meeting") squirrelMeeting = t.GetComponent<StorySequencePlayer>();
                else if (birdMeeting == null && t.name == "Beat 6 Bird Meeting") birdMeeting = t.GetComponent<StorySequencePlayer>();
            }
        }
    }

    void EnsureFocusProxy() {
        if (focusProxy != null) return;
        var go = new GameObject("Beat6 Smooth Camera Focus");
        go.transform.position = player != null ? player.transform.position : transform.position;
        focusProxy = go.transform;
    }

    void RestorePlayerFollow() {
        if (vcam != null && player != null && !player.CameraHandoff) {
            vcam.Follow = player.transform;
            SetOrthoSize(baseOrthoSize);
        }
    }

    void SetOrthoSize(float size) {
        if (vcam == null) return;
        var lens = vcam.Lens;
        lens.OrthographicSize = size;
        vcam.Lens = lens;
    }

    void LateUpdate() {
        if (player == null || vcam == null || bird == null) {
            BindReferences();
            if (player == null || vcam == null) return;
        }

        bool birdNowActive = bird != null && bird.gameObject.activeInHierarchy;
        if (!birdTransitionPlayed && !birdWasActive && birdNowActive) {
            birdTransitionPlayed = true;
            StartCoroutine(PlaySquirrelToBirdPan());
        }
        birdWasActive = birdNowActive;

        if (inTransition || player.CameraHandoff || DongbaInterface.GameplayBlocked || Time.deltaTime <= 0f) return;

        // During Squirrel Meeting or Bird Meeting, gently frame the midpoint between
        // Gaolequ and the speaking companion instead of snapping or leaving them off-center.
        Transform activePartner = null;
        if (squirrelMeeting != null && squirrelMeeting.SequenceRunning && squirrel != null && squirrel.gameObject.activeInHierarchy) {
            activePartner = squirrel;
        } else if (birdMeeting != null && birdMeeting.SequenceRunning && bird != null && bird.gameObject.activeInHierarchy) {
            activePartner = bird;
        }

        if (activePartner != null) {
            EnsureFocusProxy();
            if (vcam.Follow != focusProxy) {
                focusProxy.position = player.transform.position;
                proxyVelocity = Vector3.zero;
                vcam.Follow = focusProxy;
            }
            Vector3 desired = Vector3.Lerp(player.transform.position, activePartner.position, 0.42f);
            desired.y = player.transform.position.y;
            focusProxy.position = Vector3.SmoothDamp(focusProxy.position, desired, ref proxyVelocity, 0.45f);
            float targetLens = Mathf.Lerp(vcam.Lens.OrthographicSize, baseOrthoSize - 0.55f, 1f - Mathf.Exp(-Time.deltaTime * 3.2f));
            SetOrthoSize(targetLens);
        } else if (focusProxy != null && vcam.Follow == focusProxy) {
            Vector3 target = player.transform.position;
            focusProxy.position = Vector3.SmoothDamp(focusProxy.position, target, ref proxyVelocity, 0.35f);
            float targetLens = Mathf.Lerp(vcam.Lens.OrthographicSize, baseOrthoSize, 1f - Mathf.Exp(-Time.deltaTime * 4f));
            SetOrthoSize(targetLens);
            if ((focusProxy.position - target).sqrMagnitude < 0.01f && Mathf.Abs(vcam.Lens.OrthographicSize - baseOrthoSize) < 0.02f) {
                vcam.Follow = player.transform;
                SetOrthoSize(baseOrthoSize);
            }
        }
    }

    IEnumerator PlaySquirrelToBirdPan() {
        if (vcam == null || player == null || bird == null) yield break;
        inTransition = true;
        EnsureFocusProxy();

        // Prepare gentle fade-in & subtle arrival glide on the sacred bird so it never pops in harshly.
        var birdRenderers = bird.GetComponentsInChildren<SpriteRenderer>(true);
        var originalAlphas = new float[birdRenderers.Length];
        for (int i = 0; i < birdRenderers.Length; i++) {
            originalAlphas[i] = birdRenderers[i].color.a;
            var c = birdRenderers[i].color;
            c.a = 0f;
            birdRenderers[i].color = c;
        }
        Vector3 birdEndPos = bird.position;
        Vector3 birdStartPos = birdEndPos + new Vector3(1.8f, 0.5f, 0f);
        bird.position = birdStartPos;

        bool mrTabletop = MRPuzzleInput.Active;
        Vector3 startFocus = player.transform.position;
        // Frame the sacred bird area gracefully without slamming into the eastern ground edge.
        Vector3 birdFocus = new Vector3(Mathf.Lerp(startFocus.x, birdEndPos.x, 0.85f), startFocus.y, Mathf.Lerp(startFocus.z, birdEndPos.z, 0.5f));
        float zoomInSize = Mathf.Max(7.2f, baseOrthoSize - 0.85f);

        if (!mrTabletop) {
            focusProxy.position = startFocus;
            vcam.Follow = focusProxy;
            player.SetStageMovementLock(true);
            DongbaAutoPlayIndicator.SetExternalAutoPlay(this, true);
        }

        try {
            if (mrTabletop) {
                // On the fixed PICO MR tabletop, glide & fade the sacred bird in without locking player movement.
                const float mrRevealDuration = 0.9f;
                float elapsed = 0f;
                while (elapsed < mrRevealDuration && !CurrentSceneSkip.Executing) {
                    if (!DongbaInterface.GameplayBlocked) {
                        elapsed += Time.deltaTime;
                        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / mrRevealDuration));
                        if (bird != null) bird.position = Vector3.Lerp(birdStartPos, birdEndPos, reveal);
                        for (int i = 0; i < birdRenderers.Length; i++) {
                            if (birdRenderers[i] == null) continue;
                            var c = birdRenderers[i].color;
                            c.a = originalAlphas[i] * reveal;
                            birdRenderers[i].color = c;
                        }
                    }
                    yield return null;
                }
            } else {
                // 1) Smooth ease-in-out pan from pine-nut clearing toward the sacred bird.
                const float panOutDuration = 1.35f;
                float elapsed = 0f;
                while (elapsed < panOutDuration && !CurrentSceneSkip.Executing) {
                    if (!DongbaInterface.GameplayBlocked) {
                        elapsed += Time.deltaTime;
                        float u = Mathf.Clamp01(elapsed / panOutDuration);
                        float ease = EaseInOutCubic(u);
                        focusProxy.position = Vector3.Lerp(startFocus, birdFocus, ease);
                        SetOrthoSize(Mathf.Lerp(baseOrthoSize, zoomInSize, ease));

                        // Sacred bird softly descends and materializes as the camera arrives.
                        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.92f, u));
                        if (bird != null) bird.position = Vector3.Lerp(birdStartPos, birdEndPos, reveal);
                        for (int i = 0; i < birdRenderers.Length; i++) {
                            if (birdRenderers[i] == null) continue;
                            var c = birdRenderers[i].color;
                            c.a = originalAlphas[i] * reveal;
                            birdRenderers[i].color = c;
                        }
                    }
                    yield return null;
                }

                if (bird != null) bird.position = birdEndPos;
                for (int i = 0; i < birdRenderers.Length; i++) {
                    if (birdRenderers[i] == null) continue;
                    var c = birdRenderers[i].color;
                    c.a = originalAlphas[i];
                    birdRenderers[i].color = c;
                }

                // 2) Brief poetic hold on the sacred bird.
                const float holdDuration = 0.72f;
                elapsed = 0f;
                while (elapsed < holdDuration && !CurrentSceneSkip.Executing) {
                    if (!DongbaInterface.GameplayBlocked) elapsed += Time.deltaTime;
                    yield return null;
                }

                // 3) Smooth ease-in-out glide back to Gaolequ.
                const float panBackDuration = 1.15f;
                elapsed = 0f;
                Vector3 returnStart = focusProxy.position;
                float returnStartSize = vcam.Lens.OrthographicSize;
                while (elapsed < panBackDuration && !CurrentSceneSkip.Executing) {
                    if (!DongbaInterface.GameplayBlocked) {
                        elapsed += Time.deltaTime;
                        float ease = EaseInOutCubic(Mathf.Clamp01(elapsed / panBackDuration));
                        focusProxy.position = Vector3.Lerp(returnStart, player.transform.position, ease);
                        SetOrthoSize(Mathf.Lerp(returnStartSize, baseOrthoSize, ease));
                    }
                    yield return null;
                }
            }
        } finally {
            if (bird != null) bird.position = birdEndPos;
            for (int i = 0; i < birdRenderers.Length; i++) {
                if (birdRenderers[i] == null) continue;
                var c = birdRenderers[i].color;
                c.a = originalAlphas[i];
                birdRenderers[i].color = c;
            }
            if (!mrTabletop) {
                if (player != null) player.SetStageMovementLock(false);
                RestorePlayerFollow();
                DongbaAutoPlayIndicator.SetExternalAutoPlay(this, false);
            }
            inTransition = false;
        }
    }

    static float EaseInOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
}
}
