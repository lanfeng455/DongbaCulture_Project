using System;
using System.Collections;
using Ivan.Diorama;
using Ivan.Scroll;
using Unity.Cinemachine;
using UnityEngine;

namespace Ivan.Puzzle
{
    // Solving the snakes opens a route. Leaving remains a separate, player-driven action.
    [DisallowMultipleComponent, RequireComponent(typeof(Puzzle1Director))]
    public sealed class Puzzle1ExitJourney : MonoBehaviour
    {
        [SerializeField] Sprite m_whiteStone;
        public bool WhiteStoneReceived { get; private set; }
        [SerializeField] GameObject m_upperStone;
        [SerializeField] GameObject m_lowerStone;
        [SerializeField] GameObject m_upperOuterStone;
        [SerializeField] GameObject m_lowerOuterStone;
        [SerializeField] InkRevealCurtain m_curtain;
        [SerializeField] float m_exitX = 101f;
        [SerializeField] float m_pathCenterZ = 1.45f;
        [SerializeField] float m_pathHalfWidth = 1.95f;
        [SerializeField] float m_panDuration = 1.25f;
        [SerializeField] float m_stoneMoveDuration = 1.8f;
        [SerializeField] float m_returnDuration = 1.15f;

        Puzzle1Director director;
        DioramaPlayerController player;
        ScrollPlayDirector scroll;
        Camera view;
        CinemachineBrain brain;
        bool brainWasEnabled, cameraOwned, playerCameraOwned, movementOwned, priorCameraHandoff, started, crossedFromInside;
        Vector3 returnCameraPosition;
        Quaternion returnCameraRotation;
        float returnCameraZoom;
        Vector3 upperStart, lowerStart, upperOuterStart, lowerOuterStart;
        Coroutine opening;

        public event Action ExitReached;
        public bool ExitReady { get; private set; }
        public bool HasExited { get; private set; }
        public bool DepartureDialogueShown { get; private set; }
        public bool IsRevealing => started && !ExitReady;
        public float ExitX => m_exitX;
        public Vector3 ExitPosition => new Vector3(m_exitX, 0f, m_pathCenterZ);
        public float StoneOpeningProgress { get; private set; }
        public float UpperStoneTravel => m_upperStone == null ? 0 : Vector3.Distance(upperStart, m_upperStone.transform.position);
        public float LowerStoneTravel => m_lowerStone == null ? 0 : Vector3.Distance(lowerStart, m_lowerStone.transform.position);
        public float UpperOuterStoneTravel => m_upperOuterStone == null ? 0 : Vector3.Distance(upperOuterStart, m_upperOuterStone.transform.position);
        public float LowerOuterStoneTravel => m_lowerOuterStone == null ? 0 : Vector3.Distance(lowerOuterStart, m_lowerOuterStone.transform.position);

        void Awake()
        {
            director = GetComponent<Puzzle1Director>();
            director.PuzzleCompleted += BeginOpening;
        }

        void Start()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (player == null) player = root.GetComponentInChildren<DioramaPlayerController>();
                if (scroll == null) scroll = root.GetComponentInChildren<ScrollPlayDirector>();
                if (view == null) view = root.GetComponentInChildren<Camera>();
                if (m_curtain == null) m_curtain = root.GetComponentInChildren<InkRevealCurtain>();
            }
            ResolveStonePairs();
            if (scroll != null) scroll.DisableAutomaticCompletionWalk();
            if (director.IsCompleted) BeginOpening();
        }

        void ResolveStonePairs()
        {
            // The authored gate is one four-glyph prefab. Pair each bound inner stone
            // with its outward sibling, never a nearby unrelated landscape glyph.
            if (m_upperOuterStone == null) m_upperOuterStone = FindOutwardSibling(m_upperStone, 1f);
            if (m_lowerOuterStone == null) m_lowerOuterStone = FindOutwardSibling(m_lowerStone, -1f);
        }

        static GameObject FindOutwardSibling(GameObject inner, float direction)
        {
            if (inner == null || inner.transform.parent == null) return null;
            GameObject nearest = null;
            float bestDistance = float.PositiveInfinity;
            foreach (Transform sibling in inner.transform.parent)
            {
                if (sibling.gameObject == inner || sibling.GetComponent<DioramaObstacle>() == null ||
                    sibling.GetComponent<SpriteRenderer>() == null) continue;
                Vector3 offset = sibling.position - inner.transform.position;
                if (offset.z * direction <= 0f || Mathf.Abs(offset.x) > .5f) continue;
                if (offset.sqrMagnitude < bestDistance) { bestDistance = offset.sqrMagnitude; nearest = sibling.gameObject; }
            }
            return nearest;
        }

        void BeginOpening()
        {
            if (started) return;
            started = true;
            opening = StartCoroutine(OpenRoute());
        }

        IEnumerator OpenRoute()
        {
            // Wait for the final push/dialogue to finish before borrowing its movement lock.
            yield return null;
            while (DialogueDisplay.Instance != null && DialogueDisplay.Instance.IsPlaying) yield return null;
            if (scroll != null) scroll.SetMode(ScrollPlayDirector.PlayMode.Manual);
            if (player != null)
            {
                player.ClearAutoMoveInput();
                player.SetStageMovementLock(true);
                movementOwned = true;
                priorCameraHandoff = player.CameraHandoff;
                player.CameraHandoff = true;
                playerCameraOwned = true;
            }
            if (view != null)
            {
                returnCameraPosition = view.transform.position;
                returnCameraRotation = view.transform.rotation;
                returnCameraZoom = view.orthographicSize;
                brain = view.GetComponent<CinemachineBrain>();
                brainWasEnabled = brain != null && brain.enabled;
                if (brain != null) brain.enabled = false;
                cameraOwned = true;

                // Keep the actual camera's pitch and zoom; slide its ground focus to the gate.
                var ray = view.ViewportPointToRay(new Vector3(.5f, .5f, 0));
                var plane = new Plane(Vector3.up, Vector3.zero);
                Vector3 focus = player != null ? player.transform.position : new Vector3(70, 0, 0);
                if (plane.Raycast(ray, out float distance)) focus = ray.GetPoint(distance);
                float gateX = m_upperStone != null && m_lowerStone != null
                    ? (m_upperStone.transform.position.x + m_lowerStone.transform.position.x) * .5f : m_exitX - 4.7f;
                var gate = new Vector3(gateX, focus.y, m_pathCenterZ);
                yield return Pan(returnCameraPosition, returnCameraPosition + gate - focus, m_panDuration);
            }

            ResolveStonePairs();
            upperStart = m_upperStone == null ? Vector3.zero : m_upperStone.transform.position;
            lowerStart = m_lowerStone == null ? Vector3.zero : m_lowerStone.transform.position;
            upperOuterStart = m_upperOuterStone == null ? Vector3.zero : m_upperOuterStone.transform.position;
            lowerOuterStart = m_lowerOuterStone == null ? Vector3.zero : m_lowerOuterStone.transform.position;
            if (m_curtain != null) m_curtain.Reveal();
            float age = 0;
            while (age < m_stoneMoveDuration)
            {
                age += Time.deltaTime;
                float t = Smooth(age / m_stoneMoveDuration);
                StoneOpeningProgress = t;
                // Each pair is translated as a unit: no inner stone passes through its
                // stationary neighbour. Child obstacle footprints travel with the glyphs.
                Vector3 offset = Vector3.forward * (5f * t);
                if (m_upperStone != null) m_upperStone.transform.position = upperStart + offset;
                if (m_upperOuterStone != null) m_upperOuterStone.transform.position = upperOuterStart + offset;
                if (m_lowerStone != null) m_lowerStone.transform.position = lowerStart - offset;
                if (m_lowerOuterStone != null) m_lowerOuterStone.transform.position = lowerOuterStart - offset;
                Physics.SyncTransforms();
                yield return null;
            }
            StoneOpeningProgress = 1;
            while (m_curtain != null && m_curtain.IsCovering) yield return null;
            yield return new WaitForSeconds(.35f);
            if (view != null) yield return Pan(view.transform.position, returnCameraPosition, m_returnDuration);
            RestoreCamera();
            WhiteStoneReceived = true;
            if (m_whiteStone != null && player != null && view != null)
                StartCoroutine(ShowWhiteStone());
            ExitReady = true;
            // This is the character's intention, not a second gameplay tutorial.
            var dialogue = DialogueDisplay.Instance;
            if (dialogue != null && dialogue.gameObject.scene == gameObject.scene)
            {
                DepartureDialogueShown = true;
                dialogue.PlayBilingualLine("Gao", "The snakes left me a white stone. I'll take it to the next hill.", "双蛇送了我一块白石。收好了，去下一座山吧。", true);
                while (dialogue != null && dialogue.IsPlaying) yield return null;
                if (dialogue != null) dialogue.HideDialogue();
            }
            ReleaseMovement();
            crossedFromInside = player != null && player.transform.position.x < m_exitX;
            opening = null;
        }

        // Present the same glyph offered to Shu. No extra input or separate pickup gate.
        IEnumerator ShowWhiteStone()
        {
            var stone = new GameObject("White stone from the snakes").AddComponent<SpriteRenderer>();
            stone.transform.SetParent(transform, false);
            stone.sprite = m_whiteStone;
            stone.sortingOrder = 250;
            var shade = new GameObject("Ink edge").AddComponent<SpriteRenderer>();
            shade.transform.SetParent(stone.transform, false);
            shade.sprite = m_whiteStone;
            shade.sortingOrder = 249;
            shade.transform.localPosition = new Vector3(.045f, -.05f, 0);
            var body = player.BodyRenderer;
            for (float age = 0; age < 1.65f; age += Time.deltaTime)
            {
                float collect = Smooth((age - 1.1f) / .55f);
                float opacity = Smooth(age / .22f) * (1 - collect);
                float lift = 1.35f + .35f * Smooth(age / .6f);
                stone.transform.rotation = view.transform.rotation;
                stone.transform.localScale = Vector3.one * ((1 - .8f * collect) * 1.55f / m_whiteStone.bounds.size.x);
                stone.transform.position = body.bounds.center + view.transform.up * (lift * (1 - collect))
                    - stone.transform.TransformVector(m_whiteStone.bounds.center);
                stone.color = new Color(1, 1, 1, opacity);
                shade.color = new Color(.23f, .16f, .09f, opacity);
                yield return null;
            }
            Destroy(stone.gameObject);
        }

        IEnumerator Pan(Vector3 from, Vector3 to, float duration)
        {
            for (float age = 0; age < duration; age += Time.deltaTime)
            {
                if (view != null) view.transform.position = Vector3.LerpUnclamped(from, to, Smooth(age / duration));
                yield return null;
            }
            if (view != null) view.transform.position = to;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6 - 15) + 10); }

        void Update()
        {
            if (!ExitReady || HasExited || player == null || !director.IsCompleted || movementOwned ||
                (DialogueDisplay.Instance != null && DialogueDisplay.Instance.IsPlaying)) return;
            Vector3 feet = player.transform.position;
            if (feet.x < m_exitX) crossedFromInside = true;
            // Do not auto-leave on solve, from a debug teleport outside, or by skirting the road.
            if (!crossedFromInside || feet.x < m_exitX || Mathf.Abs(feet.z - m_pathCenterZ) > m_pathHalfWidth) return;
            HasExited = true;
            ExitReached?.Invoke();
        }

        void RestoreCamera()
        {
            if (cameraOwned && view != null)
            {
                view.transform.SetPositionAndRotation(returnCameraPosition, returnCameraRotation);
                view.orthographicSize = returnCameraZoom;
            }
            if (cameraOwned && brain != null) brain.enabled = brainWasEnabled;
            if (playerCameraOwned && player != null) player.CameraHandoff = priorCameraHandoff;
            cameraOwned = false;
            playerCameraOwned = false;
        }

        void ReleaseMovement() { if (movementOwned && player != null) player.SetStageMovementLock(false); movementOwned = false; }

        void OnDisable()
        {
            if (opening != null) { StopCoroutine(opening); opening = null; }
            RestoreCamera();
            ReleaseMovement();
        }

        void OnDestroy() { if (director != null) director.PuzzleCompleted -= BeginOpening; }
    }
}
