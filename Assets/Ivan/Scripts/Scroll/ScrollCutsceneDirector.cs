using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

using DongbaPrototype;
using Ivan.Diorama;

namespace Ivan.Scroll
{
    // cue 的两种播放模式：
    // OneShot 只在玩家越过起点 X 时触发一次；
    // Scrubbed 在 [X, endX] 区间内每帧回传 0..1 进度，适合跟随行走的滑入/淡出。
    public enum CutsceneCueMode
    {
        OneShot,
        Scrubbed
    }

    [Serializable]
    public class CutsceneCue
    {
        [Header("触发位置")]
        [Tooltip("拖一个场景里的空物体，自动用它的世界 X 作为触发位置（推荐）")]
        [SerializeField] private Transform m_targetMarker;

        [Tooltip("触发/开始的世界 X（自动跟随 targetMarker；没拖就手动填）")]
        [SerializeField] private float m_x;

        [Tooltip("Scrubbed 模式：拖结束位置的标记物体")]
        [SerializeField] private Transform m_endMarker;

        [Tooltip("Scrubbed 模式的结束 X；<= m_x 时回退到导演终点")]
        [SerializeField] private float m_endX;

        [Header("行为")]
        [SerializeField] private CutsceneCueMode m_mode = CutsceneCueMode.OneShot;

        [Tooltip("OneShot 到达时触发一次")]
        [SerializeField] private UnityEvent m_onEnter = new UnityEvent();

        [Tooltip("Scrubbed 模式回传 0..1 进度")]
        [SerializeField] private UnityEvent<float> m_onScrub = new UnityEvent<float>();

        // 运行时优先读 marker 的实际位置，marker 为空才退回序列化值
        public float X => m_targetMarker != null ? m_targetMarker.position.x : m_x;
        public float EndX => m_endMarker != null ? m_endMarker.position.x : m_endX;
        public CutsceneCueMode Mode => m_mode;
        public UnityEvent OnEnter => m_onEnter;
        public UnityEvent<float> OnScrub => m_onScrub;

#if UNITY_EDITOR
        // Inspector 里拖 marker 后立刻同步一次数值，让用户看到 cue 实际在 X 几
        public void SyncFromMarkers()
        {
            if (m_targetMarker != null) m_x = m_targetMarker.position.x;
            if (m_endMarker != null) m_endX = m_endMarker.position.x;
        }
#endif
    }

    // 单一进度驱动的卷轴过场导演：
    // 进度来自玩家实际 X（不是相机 X，相机在边界处会停住），
    // 行走仍交给 DioramaPlayerController 的自动输入，保留物理与碰撞。
    //
    // Cue 配置：
    //   - CutsceneCue.m_targetMarker：拖场景里一个空 GameObject，自动读它的 X 作为触发位置（推荐）
    //   - 没拖 marker 才手动填 m_x 数字
    //   - Scrubbed 模式额外拖 m_endMarker
    //
    // Cue.OnEnter 常用绑定（直接选导演自身的便捷方法）：
    //   - PlayDialogueRange(int from, int to)  播第 from 到 to 句（含）
    //   - PlayDialogueLine(int index)          只播第 index 句
    //   - PlayDialogue("0/3" 或 "all")         字符串形式
    [DisallowMultipleComponent]
    public class ScrollCutsceneDirector : MonoBehaviour
    {
        private const float k_arrivalTolerance = 0.1f;
        private const float k_minSkipHoldSeconds = 0.05f;

        private const float k_gizmoHalfDepth = 21f;
        private const float k_gizmoHeight = 3f;
        private const float k_gizmoLineY = 0.02f;

        [Header("行走")]
        [Tooltip("被驱动的玩家；留空时在 Awake 里找场景中的第一个 DioramaPlayerController")]
        [SerializeField] private DioramaPlayerController m_player;

        [Tooltip("进度起点（世界 X）")]
        [SerializeField] private float m_startX = 51f;

        [Tooltip("进度终点（世界 X）；玩家到达后结束过场")]
        [SerializeField] private float m_endX = 182.8f;

        [Tooltip("注入自动输入时的目标速度；实际速度仍受玩家 MoveSpeed 上限约束")]
        [SerializeField] private float m_walkSpeed = 4f;

        [Tooltip("对话期间自动停下（等字幕播完再继续走）。勾上之后就不会再出现对话被走打断的情况")]
        [SerializeField] private bool m_pauseWalkingDuringDialogue = true;

        [Header("演出")]
        [Tooltip("演出期间自动停下；可以挂多个，任一在播就停走")]
        [SerializeField] private CutsceneOverlaySample[] m_sceneCutscenes = System.Array.Empty<CutsceneOverlaySample>();

        [Header("跳过（长按）")]
        [SerializeField] private bool m_enableHoldSkip = true;

        [Tooltip("长按跳过的按键；沿用项目「长按确认」语义")]
        [SerializeField] private Key m_skipKey = Key.Tab;

        [Tooltip("长按达到该秒数后跳到终点")]
        [SerializeField] private float m_skipHoldSeconds = 1.3f;

        [Tooltip("长按进度 0..1，可接到 Image.fillAmount 做反馈")]
        [SerializeField] private UnityEvent<float> m_onSkipHoldProgress = new UnityEvent<float>();

        [Header("Cue")]
        [Tooltip("按 X 排序后依次触发；运行时按世界 X 判定，不依赖碰撞体")]
        [SerializeField] private List<CutsceneCue> m_cues = new List<CutsceneCue>();

        [Header("完成")]
        [SerializeField] private UnityEvent m_onCompleted = new UnityEvent();

        public event Action Completed;

        public float Progress01 { get; private set; }
        public float SkipHoldProgress01 { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsFinished { get; private set; }
        public bool AnyBlackoutActive
        {
            get
            {
                if (m_sceneCutscenes == null) return false;
                for (int i = 0; i < m_sceneCutscenes.Length; i++)
                {
                    var o = m_sceneCutscenes[i];
                    if (o != null && o.IsBlackoutOverlay && o.CurrentAlpha > 0.35f) return true;
                }
                return false;
            }
        }

        /// <summary>
        /// 运行时调行走速度（m/s），给 Cue 的 UnityEvent 用。
        /// 蒙太奇常用：演出期间放慢 → 演出完加速 → 配合节奏变化。
        /// </summary>
        public void SetWalkSpeed(float speed)
        {
            if (speed <= 0.01f) speed = 0.01f;
            m_walkSpeed = speed;
        }

        /// <summary>当前行走速度（Inspector 也能看）。</summary>
        public float CurrentWalkSpeed => m_walkSpeed;

        private readonly List<CutsceneCue> m_sortedCues = new List<CutsceneCue>();
        private bool[] m_oneShotFired = Array.Empty<bool>();
        private float[] m_lastScrub01 = Array.Empty<float>();
        private float m_skipHoldElapsed;

        private void Awake()
        {
            if (m_player == null)
            {
                m_player = FindFirstObjectByType<DioramaPlayerController>();
            }

            RebuildSortedCues();
        }

        private void Start()
        {
            BeginCutscene();
        }

        private void OnDisable()
        {
            if (m_player != null && IsRunning)
            {
                m_player.ClearAutoMoveInput();
            }

            IsRunning = false;
            ResetSkipHold();
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            // 编辑器里每个 cue 的 marker 位置同步到 float 字段，让用户看到实际数值
            foreach (var cue in m_cues) cue.SyncFromMarkers();
#endif
            // 编辑器里增删 cue 后立刻按 X 排好，Inspector 顺序即执行顺序
            m_cues.Sort((a, b) => a.X.CompareTo(b.X));
        }

        // ------------------------------------------------------------------
        // 便捷方法：Cue.OnEnter 的 UnityEvent 里可以直接选这些，
        // 不用每次手动拖 DialogueDisplay + 拼字符串参数。
        // ------------------------------------------------------------------

        [Tooltip("可选：场景里的 DialogueDisplay；留空时运行时自动找 Instance")]
        [SerializeField] private DialogueDisplay m_dialogueDisplay;

        // 播对话库里 from~to 句（含两端）；from/to 填 -1 或 0 就从 0 开始
        public void PlayDialogueRange(int fromIndex, int toIndex)
        {
            var display = ResolveDisplay();
            if (display != null)
            {
                display.PlayRange(fromIndex, toIndex);
            }
        }

        // 单句便捷：只播第 index 句
        public void PlayDialogueLine(int index)
        {
            var display = ResolveDisplay();
            if (display != null)
            {
                display.PlayRange(index, index);
            }
        }

        // 完整字符串解析：和 DialogueDisplay.PlayRange(string) 一样支持 "0/3"、"5"、"all"
        public void PlayDialogue(string rangeSpec)
        {
            var display = ResolveDisplay();
            if (display != null)
            {
                display.PlayRange(rangeSpec);
            }
        }

        private DialogueDisplay ResolveDisplay()
        {
            if (m_dialogueDisplay != null) return m_dialogueDisplay;

            var instance = DialogueDisplay.Instance;
            if (instance != null) return instance;

            Debug.LogWarning("[ScrollCutsceneDirector] 找不到 DialogueDisplay，对话跳过。", this);
            return null;
        }

        public void BeginCutscene()
        {
            if (m_player == null)
            {
                Debug.LogError("[ScrollCutsceneDirector] 缺少 DioramaPlayerController，过场未启动。", this);
                return;
            }

            IsFinished = false;
            IsRunning = true;
            ResetSkipHold();
            Progress01 = ComputeProgress01();
        }

        // 跳过：推进位置并清理未播完的叠层与字幕，直接走正常完成流程，避免跳过后再触发整段叠层/对白
        public void SkipToEnd()
        {
            if (m_player == null || IsFinished)
            {
                return;
            }

            m_player.ClearAutoMoveInput();
            m_player.TeleportToX(m_endX);
            Progress01 = 1f;
            MarkAllCuesHandled();
            ResetSceneOverlays();
            var display = ResolveDisplay();
            if (display != null)
            {
                display.HideDialogue();
            }
            FinishCutscene();
        }

        private void Update()
        {
            if (!IsRunning || IsFinished)
            {
                return;
            }

            if (DongbaInterface.GameplayBlocked || MRPuzzleInput.MenuOpen)
            {
                if (m_player != null) m_player.SetAutoMoveInput(Vector2.zero);
                ResetSkipHold();
                return;
            }

            if (CurrentSceneSkip.Executing)
            {
                SkipToEnd();
                return;
            }

            Progress01 = ComputeProgress01();
            ProcessCues();
            HandleSkipHold();
            PushWalkInput();
            CheckArrival();
        }

        private float ComputeProgress01()
        {
            if (m_player == null)
            {
                return 0f;
            }

            return Mathf.Clamp01(Mathf.InverseLerp(m_startX, m_endX, m_player.transform.position.x));
        }

        private void ProcessCues()
        {
            float x = m_player.transform.position.x;

            for (int i = 0; i < m_sortedCues.Count; i++)
            {
                CutsceneCue cue = m_sortedCues[i];

                if (cue.Mode == CutsceneCueMode.OneShot)
                {
                    if (!m_oneShotFired[i] && x >= cue.X)
                    {
                        m_oneShotFired[i] = true;
                        cue.OnEnter?.Invoke();
                    }

                    continue;
                }

                if (x < cue.X)
                {
                    continue;
                }

                float endX = cue.EndX > cue.X ? cue.EndX : m_endX;
                float t = Mathf.Clamp01(Mathf.InverseLerp(cue.X, endX, x));
                if (Mathf.Approximately(t, m_lastScrub01[i]))
                {
                    continue;
                }

                m_lastScrub01[i] = t;
                cue.OnScrub?.Invoke(t);
            }
        }

        private void FireAllPendingCues()
        {
            for (int i = 0; i < m_sortedCues.Count; i++)
            {
                CutsceneCue cue = m_sortedCues[i];

                if (cue.Mode == CutsceneCueMode.OneShot)
                {
                    if (m_oneShotFired[i])
                    {
                        continue;
                    }

                    m_oneShotFired[i] = true;
                    cue.OnEnter?.Invoke();
                    continue;
                }

                if (Mathf.Approximately(m_lastScrub01[i], 1f))
                {
                    continue;
                }

                m_lastScrub01[i] = 1f;
                cue.OnScrub?.Invoke(1f);
            }
        }

        private void MarkAllCuesHandled()
        {
            for (int i = 0; i < m_sortedCues.Count; i++)
            {
                m_oneShotFired[i] = true;
                m_lastScrub01[i] = 1f;
            }
        }

        private void ResetSceneOverlays()
        {
            for (int i = 0; i < m_sceneCutscenes.Length; i++)
            {
                if (m_sceneCutscenes[i] != null) m_sceneCutscenes[i].ResetOverlay();
            }
            foreach (var overlay in FindObjectsByType<CutsceneOverlaySample>(FindObjectsSortMode.None))
            {
                if (overlay != null && overlay.gameObject.scene == gameObject.scene)
                {
                    overlay.ResetOverlay();
                }
            }
        }

        private void HandleSkipHold()
        {
            // Avoid colliding with Tab (DongbaObjectiveCard toggle); unified CurrentSceneSkip handles skip on PC & MR.
            if (!m_enableHoldSkip || Keyboard.current == null || m_skipKey == Key.Tab || DongbaInterface.GameplayBlocked || MRPuzzleInput.MenuOpen)
            {
                return;
            }

            if (Keyboard.current[m_skipKey].isPressed)
            {
                m_skipHoldElapsed += Time.unscaledDeltaTime;
                SkipHoldProgress01 = Mathf.Clamp01(m_skipHoldElapsed / Mathf.Max(k_minSkipHoldSeconds, m_skipHoldSeconds));
                m_onSkipHoldProgress?.Invoke(SkipHoldProgress01);

                if (m_skipHoldElapsed >= m_skipHoldSeconds)
                {
                    SkipToEnd();
                }

                return;
            }

            if (m_skipHoldElapsed > 0f)
            {
                ResetSkipHold();
                m_onSkipHoldProgress?.Invoke(0f);
            }
        }

        private void ResetSkipHold()
        {
            m_skipHoldElapsed = 0f;
            SkipHoldProgress01 = 0f;
        }

        private void PushWalkInput()
        {
            if (m_player == null)
            {
                return;
            }

            // 对话期间暂停行走：字幕播完自动恢复
            if (m_pauseWalkingDuringDialogue &&
                DialogueDisplay.Instance != null &&
                DialogueDisplay.Instance.IsPlaying)
            {
                m_player.SetAutoMoveInput(Vector2.zero);
                return;
            }

            // 演出期间也暂停：Legacy Animation 播完 IsPlaying 自动变 false，行走自然恢复
            for (int i = 0; i < m_sceneCutscenes.Length; i++)
            {
                if (m_sceneCutscenes[i] != null && m_sceneCutscenes[i].IsPlaying)
                {
                    m_player.SetAutoMoveInput(Vector2.zero);
                    return;
                }
            }

            // 和 ScrollPlayDirector 一致：输入幅度封顶 1，实际速度取 MoveSpeed 与目标速度的较小值
            float moveSpeed = m_player.MoveSpeed;
            float ratio = moveSpeed <= 0.01f ? 0f : Mathf.Clamp01(m_walkSpeed / moveSpeed);
            m_player.SetAutoMoveInput(new Vector2(ratio, 0f));
        }

        private void CheckArrival()
        {
            if (m_player == null)
            {
                return;
            }

            if (m_player.transform.position.x >= m_endX - k_arrivalTolerance)
            {
                Progress01 = 1f;
                FireAllPendingCues();
                FinishCutscene();
            }
        }

        private void FinishCutscene()
        {
            if (IsFinished)
            {
                return;
            }

            IsFinished = true;
            IsRunning = false;

            if (m_player != null)
            {
                m_player.ClearAutoMoveInput();
            }

            Completed?.Invoke();
            m_onCompleted?.Invoke();
            Debug.Log($"[ScrollCutsceneDirector] 过场完成，进度 {Progress01:F2}。", this);
        }

        private void RebuildSortedCues()
        {
            m_sortedCues.Clear();
            m_sortedCues.AddRange(m_cues);
            m_sortedCues.Sort((a, b) => a.X.CompareTo(b.X));

            m_oneShotFired = new bool[m_sortedCues.Count];
            m_lastScrub01 = new float[m_sortedCues.Count];

            for (int i = 0; i < m_lastScrub01.Length; i++)
            {
                m_lastScrub01[i] = -1f;
            }
        }

        private void OnDrawGizmos()
        {
            if (m_cues == null)
            {
                return;
            }

            // 起点/终点用绿/橙区分，cue 用黄（OneShot）与蓝（Scrubbed）
            Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.9f);
            DrawVerticalLine(m_startX);

            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            DrawVerticalLine(m_endX);

            foreach (CutsceneCue cue in m_cues)
            {
                Gizmos.color = cue.Mode == CutsceneCueMode.Scrubbed
                    ? new Color(0.2f, 0.6f, 1f, 0.9f)
                    : new Color(1f, 0.85f, 0.2f, 0.9f);

                DrawVerticalLine(cue.X);
                Gizmos.DrawLine(
                    new Vector3(cue.X, k_gizmoLineY, 0f),
                    new Vector3(cue.X, k_gizmoHeight, 0f));
            }
        }

        private void DrawVerticalLine(float worldX)
        {
            Gizmos.DrawLine(
                new Vector3(worldX, k_gizmoLineY, -k_gizmoHalfDepth),
                new Vector3(worldX, k_gizmoLineY, k_gizmoHalfDepth));
        }
    }
}
