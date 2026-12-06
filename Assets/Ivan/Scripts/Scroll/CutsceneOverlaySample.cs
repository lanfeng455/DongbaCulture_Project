using UnityEngine;

namespace Ivan.Scroll
{
    // 示例 overlay：把 Animation clip 的三种表现（位移/翻面/淡出）
    // 暴露成 Play 与 Scrub 两个入口，方便在 Inspector 里接 cue。
    // 编辑动画本身仍走 Animation 窗口，这里只负责播放/采样。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animation), typeof(CanvasGroup))]
    public class CutsceneOverlaySample : MonoBehaviour
    {
        [SerializeField] private Animation m_animation;
        [SerializeField] private AnimationClip m_clip;
        [SerializeField] private CanvasGroup m_canvasGroup;
        [SerializeField] private RectTransform m_rect;

        private Vector2 m_restAnchoredPosition;
        private bool m_missingClipWarned;

        /// <summary>Legacy Animation 正在播放？供外部（Director）检测是否暂停行走。</summary>
        public bool IsPlaying => m_animation != null && m_animation.isPlaying;

        /// <summary>Play() 前 ResetOverlay() 会停动画，所以 IsPlaying 变为 true 后才返回。</summary>
        public bool HasClip => m_clip != null;

        private void Awake()
        {
            if (m_animation == null)
            {
                m_animation = GetComponent<Animation>();
            }

            if (m_canvasGroup == null)
            {
                m_canvasGroup = GetComponent<CanvasGroup>();
            }

            if (m_rect == null)
            {
                m_rect = (RectTransform)transform;
            }

            if (m_clip == null && m_animation != null && m_animation.GetClipCount() > 0)
            {
                foreach (AnimationState state in m_animation)
                {
                    m_clip = state.clip;
                    break;
                }
            }

            m_restAnchoredPosition = m_rect.anchoredPosition;

            if (m_clip == null)
            {
                WarnMissingClipOnce("AnimationClip 未指定");
            }

            ResetOverlay();
        }

        // OneShot cue：从 0 播完整段示例动画
        public void Play()
        {
            if (m_animation == null || m_clip == null)
            {
                WarnMissingClipOnce("Animation 组件或 AnimationClip 缺失");
                return;
            }

            // Legacy Animation 只认已登记的状态；clip 没标 Legacy 时这里拿不到状态，
            // 提前拦下，避免 Unity 每次调用都刷一屏错误
            if (m_animation[m_clip.name] == null)
            {
                WarnMissingClipOnce(
                    $"Animation 组件上没有名为 '{m_clip.name}' 的状态（clip 需要在 Inspector 勾选 Legacy）");
                return;
            }

            ResetOverlay();
            m_animation.Play(m_clip.name);
        }

        // Scrubbed cue：按进度直接采样，不推进 Animation 自身时间
        public void Scrub(float progress01)
        {
            if (m_clip == null)
            {
                WarnMissingClipOnce("AnimationClip 未指定，Scrubbed cue 被跳过");
                return;
            }

            if (m_animation != null)
            {
                m_animation.Stop();
            }

            m_clip.SampleAnimation(gameObject, Mathf.Clamp01(progress01) * m_clip.length);
        }

        private void WarnMissingClipOnce(string reason)
        {
            if (m_missingClipWarned)
            {
                return;
            }

            m_missingClipWarned = true;
            Debug.LogWarning($"[CutsceneOverlaySample] {reason}，overlay 动画不会播放。", this);
        }

        public void ResetOverlay()
        {
            if (m_animation != null)
            {
                m_animation.Stop();
            }

            // 遮罩层的"休止"状态是完全透明（不挡画面），
            // Play() 触发后由 AnimationClip 把 alpha 从 0 渐变到 1 再变回 0。
            // 之前这里写成 1f 会导致 Awake 就把整个屏幕盖黑。
            if (m_canvasGroup != null)
            {
                m_canvasGroup.alpha = 0f;
            }

            if (m_rect != null)
            {
                m_rect.anchoredPosition = m_restAnchoredPosition;
                m_rect.localScale = Vector3.one;
            }
        }
    }
}
