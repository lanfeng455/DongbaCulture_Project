using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

using DongbaPrototype;
using Ivan.Diorama;

namespace Ivan.Scroll
{
    // 剧情节拍序列器：按顺序执行「对话 → 事件 → 等待 → 对话 …」的多步演出。
    // 与 Story Tripwire 的区别：绊线只能触发一段对话；本组件能在对话之间
    // 夹游戏事件（如让纠缠蛇对 Split）和停顿，适合谜题区的关键节拍。
    //
    // 触发方式（Inspector 选）：
    //   Cross X       玩家向右越过本物体的 X 坐标（与绊线相同）
    //   Enter Trigger 玩家进入本物体的触发器（接近传感器；
    //                 物体上没有 Collider 时自动创建一个 BoxCollider，自己调大小）
    //
    // 步骤类型（从上往下依次执行）：
    //   Dialogue  播对话库 from~to 句（等播完才进下一步）
    //   Wait      停顿指定秒数
    //   Event     调用 UnityEvent 里绑定的方法（把目标物体拖进来选方法即可）
    [DisallowMultipleComponent]
    [AddComponentMenu("Scroll/Story Sequence Player")]
    public class StorySequencePlayer : MonoBehaviour
    {
        public enum TriggerKind
        {
            CrossX,       // 玩家 X 越过本物体 X
            EnterTrigger, // 玩家进入本物体触发器
            Manual,       // Invoked only by authored completion events.
        }

        public enum StepKind
        {
            Dialogue,
            Wait,
            Event,
            Graph,
        }

        [System.Serializable]
        public class StoryStep
        {
            [Tooltip("这一步做什么")]
            public StepKind m_kind = StepKind.Dialogue;

            [Tooltip("对话起始条目索引（含）")]
            public int m_fromIndex = 0;

            [Tooltip("对话结束条目索引（含）")]
            public int m_toIndex = 0;

            [Tooltip("Wait 步的停顿秒数")]
            public float m_seconds = 1f;

            [Tooltip("Event 步要调用的方法：把目标物体拖进来选方法（如 EntangledSnakePair.Split）")]
            public UnityEvent m_onEvent = new();

            [Tooltip("Graph 步要播放的对话图资产（Dongba/Dialogue Graph 编辑）")]
            public ForestDialogueGraph m_graph;

            [Tooltip("Graph 步从哪个入口开始")]
            public ForestDialogueGraph.Entry m_entry;
        }

        [Header("触发")]
        [Tooltip("Cross X = 玩家向右越过本物体 X；Enter Trigger = 玩家进入本物体触发器")]
        [SerializeField] private TriggerKind m_trigger = TriggerKind.EnterTrigger;

        [Header("行走")]
        [Tooltip("演出期间锁住玩家移动（谜题区手动模式下同样生效），序列结束后自动恢复")]
        [SerializeField] private bool m_lockPlayerMovement = true;

        [Tooltip("停走型（仅卷轴自动模式生效）：对话步期间请导演站定，播完恢复")]
        [SerializeField] private bool m_pauseWalking = false;

        [Header("步骤（从上往下依次执行）")]
        [SerializeField] private List<StoryStep> m_steps = new();

        private DioramaPlayerController m_player;
        private ScrollPlayDirector m_director;
        private bool m_hasFired;

        // 全局计数器：所有 Player 都跑完才真正解锁玩家。
        // 避免 "Player A 在 Event 里 Fire Player B，但 Player A 的 finally 先解锁" 的覆盖问题
        private static int s_activeLockCount;

        public bool HasFired => m_hasFired;
        public TriggerKind Trigger => m_trigger;

        private void Awake()
        {
            if (m_trigger != TriggerKind.EnterTrigger) return;

            // 接近触发需要碰撞体；用户没摆就自动给一个能用的 Box，再自己调大小
            var collider = GetComponent<Collider>();
            if (collider == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(2.5f, 2f, 4f);
                box.center = new Vector3(0f, 1f, 0f);
            }
            else if (!collider.isTrigger)
            {
                // 已有碰撞体但不是触发器：会变成一堵物理墙把玩家挡在绊线前，
                // 表现为"快碰到就停下、播完也不动"——强制改成触发器
                collider.isTrigger = true;
            }
        }

        private void Start()
        {
            m_player = FindFirstObjectByType<DioramaPlayerController>();
            m_director = FindFirstObjectByType<ScrollPlayDirector>();
        }

        private void Update()
        {
            if (m_trigger != TriggerKind.CrossX || m_hasFired) return;

            // 组件可能被外部先禁用、之后才启用（如谜题打通后才开绊线），
            // Start 没跑过也要能自己拿到玩家
            if (m_player == null)
            {
                m_player = FindFirstObjectByType<DioramaPlayerController>();
            }
            if (m_player == null) return;

            if (m_player.transform.position.x >= transform.position.x)
            {
                Fire();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (m_trigger != TriggerKind.EnterTrigger || m_hasFired) return;

            // 只认玩家（玩家可能挂在父级层级下，向上找）
            if (other.GetComponentInParent<DioramaPlayerController>() == null) return;

            Fire();
        }

        // 编辑器预演 / 外部强制触发
        public void Fire()
        {
            if (m_hasFired) return;
            m_hasFired = true;

            _ = RunSequenceAsync();
        }

        public bool SequenceRunning {get;private set;}
        private async Awaitable RunSequenceAsync()
        {
            SequenceRunning = true;

            // 全局 ref count：防止 "Player A Fire Player B 后 Player A 先 finally 解锁" 的覆盖 bug
            bool weAcquiredLock = false;
            if (m_lockPlayerMovement && m_player != null)
            {
                if (s_activeLockCount == 0)
                {
                    m_player.SetStageMovementLock(true);
                }
                s_activeLockCount++;
                weAcquiredLock = true;
            }

            try
            {
                var scroll = DongbaPrototype.MemoryScroll.ForShu(this);
                bool releasePending=false;
                foreach (StoryStep step in m_steps)
                {
                    // 组件被销毁/禁用就中断，防止场景切换后继续跑
                    if (this == null || !isActiveAndEnabled) return;

                    // The original pause and second bargain are replaced by Gao's answer.
                    if (releasePending && (step.m_kind==StepKind.Wait ||
                        step.m_kind==StepKind.Dialogue && step.m_fromIndex==23)) continue;
                    switch (step.m_kind)
                    {
                        case StepKind.Dialogue:
                        {
                            if (Beat2DebugSkip.IsSkipping) break;

                            var display = DialogueDisplay.Instance;
                            if (display == null) continue;

                            if (scroll != null && name == "Beat 7 Puzzle Appears" && step.m_fromIndex == 19 && scroll.ExchangeComplete)
                            {
                                await scroll.Conclude();
                                releasePending=true;
                                break;
                            }
                            // Shu confronts the pair through the two visible memories instead of reciting the entire tally.
                            if (scroll != null && name == "Beat 7 Father Reveal" && step.m_fromIndex == 13)
                            {
                                display.PlayBilingualLine("Shu","And all the others? Can the two of you ever repay that debt?","那其他的呢？你们父子俩，还得清吗？",true);
                                await display.WaitUntilPlaybackStopsAsync();
                                continue;
                            }
                            display.PlayRange(step.m_fromIndex, step.m_toIndex);
                            if (m_pauseWalking && m_director != null)
                            {
                                m_director.HoldForDialogue();
                            }
                            await display.WaitUntilPlaybackStopsAsync();
                            break;
                        }

                        case StepKind.Wait:
                        {
                            if (Beat2DebugSkip.IsSkipping) break;

                            if (step.m_seconds > 0f)
                            {
                                await Awaitable.WaitForSecondsAsync(step.m_seconds);
                            }
                            break;
                        }

                        case StepKind.Event:
                        {
                            // Finish the squirrel memory before this event activates the bird and starts its camera pan.
                            if (name == "Beat 6 Nuts Delivered" && gameObject.scene.name == "Beat_6 Bird God")
                            {
                                DialogueDisplay.Instance?.HideDialogue();
                                await DongbaPrototype.MemoryScroll.SquirrelFarewell(this);
                                if (this == null || !isActiveAndEnabled) return;
                            }
                            step.m_onEvent?.Invoke();
                            if (releasePending && scroll)
                            {
                                releasePending=false;
                                await scroll.ReleaseFather();
                            }
                            break;
                        }

                        case StepKind.Graph:
                        {
                            if (step.m_graph == null) break;

                            var start = step.m_graph.StartFor(step.m_entry);
                            if (start == null)
                            {
                                Debug.LogWarning(
                                    $"[{GetType().Name}] 图「{step.m_graph.name}」里没有入口 {step.m_entry}，该步跳过。", this);
                                break;
                            }

                            await DialogueGraphPlayer.PlayAsync(step.m_graph, start.id, Beat2DebugSkip.IsSkipping);
                            break;
                        }
                    }
                }
                if (scroll != null && name == "Beat 7 Father Reveal") await scroll.BeginExchange();
            }
            finally
            {
                SequenceRunning = false;
                if (weAcquiredLock)
                {
                    s_activeLockCount--;
                    if (s_activeLockCount <= 0)
                    {
                        s_activeLockCount = 0;
                        if (m_player != null)
                        {
                            m_player.SetStageMovementLock(false);
                        }
                    }
                }
            }
        }

        // 金色 = 触发范围/触发线；触发后变灰
        private void OnDrawGizmos()
        {
            Gizmos.color = m_hasFired
                ? new Color(0.5f, 0.5f, 0.5f, 0.6f)
                : new Color(1f, 0.8f, 0.2f, 0.8f);

            if (m_trigger == TriggerKind.CrossX)
            {
                Vector3 basePos = transform.position;
                Gizmos.DrawLine(basePos + new Vector3(0f, 0f, -30f), basePos + new Vector3(0f, 0f, 30f));
            }
            else
            {
                var collider = GetComponent<Collider>();
                if (collider != null)
                {
                    Gizmos.DrawWireCube(collider.bounds.center, collider.bounds.size);
                }
            }

#if UNITY_EDITOR
            UnityEditor.Handles.Label(
                transform.position + new Vector3(0f, 2.5f, 0f),
                $"Sequence [{m_steps.Count} steps]{(m_hasFired ? " (done)" : "")}");
#endif
        }
    }
}
