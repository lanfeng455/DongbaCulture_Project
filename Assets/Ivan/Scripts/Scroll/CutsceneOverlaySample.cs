using System;
using System.Collections;
using DongbaPrototype;
using UnityEngine;
using UnityEngine.UI;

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
        private Coroutine m_fallbackRoutine;

        /// <summary>Legacy Animation 或兜底淡入淡出正在播放？供外部（Director）检测是否暂停行走。</summary>
        public bool IsPlaying => (m_animation != null && m_animation.isPlaying) || m_fallbackRoutine != null;

        /// <summary>当前 CanvasGroup 透明度。</summary>
        public float CurrentAlpha => m_canvasGroup != null ? m_canvasGroup.alpha : 0f;

        /// <summary>是否为全屏黑幕过渡叠层。</summary>
        public bool IsBlackoutOverlay => name.IndexOf("Blackfade", StringComparison.OrdinalIgnoreCase) >= 0;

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

            // Give parchment vignette frames the authentic Dongba paper texture with a slightly deeper warm tone
            // so white Dongba animal glyphs (bears/boars) read sharply against the paper.
            if (!IsBlackoutOverlay && DongbaUIStyle.PaperSprite != null)
            {
                var bgImg = GetComponent<Image>();
                if (bgImg != null && bgImg.sprite == null && bgImg.color.r > 0.5f)
                {
                    bgImg.sprite = DongbaUIStyle.PaperSprite;
                    bgImg.type = Image.Type.Sliced;
                    bgImg.color = new Color(0.84f, 0.77f, 0.64f, 1f);
                }
                var backing = transform.Find("Image");
                if (backing != null)
                {
                    var backingImg = backing.GetComponent<Image>();
                    if (backingImg != null && backingImg.sprite == null)
                    {
                        backingImg.enabled = false;
                    }
                }
            }

            if (m_clip == null)
            {
                WarnMissingClipOnce("AnimationClip 未指定");
            }

            ResetOverlay();
        }

        private void Update()
        {
            if (m_animation != null && m_animation.isPlaying && m_clip != null)
            {
                var state = m_animation[m_clip.name];
                if (state != null)
                {
                    state.speed = (DongbaInterface.GameplayBlocked || MRPuzzleInput.MenuOpen) ? 0f : 1f;
                }
            }
        }

        // OneShot cue：从 0 播完整段示例动画
        public void Play()
        {
            ResetOverlay();
            if (m_animation == null || m_clip == null)
            {
                if (IsBlackoutOverlay)
                {
                    m_fallbackRoutine = StartCoroutine(PlayBlackfadeFallback());
                    return;
                }
                WarnMissingClipOnce("Animation 组件或 AnimationClip 缺失");
                return;
            }

            // Legacy Animation 只认已登记的状态；clip 没标 Legacy 时这里拿不到状态，
            // 提前拦下，避免 Unity 每次调用都刷一屏错误
            if (m_animation[m_clip.name] == null)
            {
                m_animation.AddClip(m_clip, m_clip.name);
            }

            if (m_animation[m_clip.name] == null)
            {
                if (IsBlackoutOverlay)
                {
                    m_fallbackRoutine = StartCoroutine(PlayBlackfadeFallback());
                    return;
                }
                WarnMissingClipOnce(
                    $"Animation 组件上没有名为 '{m_clip.name}' 的状态（clip 需要在 Inspector 勾选 Legacy）");
                return;
            }

            m_animation[m_clip.name].speed = 1f;
            m_animation.Play(m_clip.name);
        }

        private IEnumerator PlayBlackfadeFallback()
        {
            if (m_canvasGroup == null) { m_fallbackRoutine = null; yield break; }
            float t = 0f;
            const float total = 3.6f;
            while (t < total)
            {
                if (!DongbaInterface.GameplayBlocked && !MRPuzzleInput.MenuOpen) t += Time.deltaTime;
                float a = t < 0.9f
                    ? Mathf.SmoothStep(0f, 1f, t / 0.9f)
                    : t < 2.3f
                        ? 1f
                        : 1f - Mathf.SmoothStep(0f, 1f, (t - 2.3f) / 1.3f);
                m_canvasGroup.alpha = a;
                yield return null;
            }
            m_canvasGroup.alpha = 0f;
            m_fallbackRoutine = null;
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
            if (m_fallbackRoutine != null)
            {
                StopCoroutine(m_fallbackRoutine);
                m_fallbackRoutine = null;
            }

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

            // Never overwrite a root Canvas's RectTransform (MRPuzzleStage owns WorldSpace Canvas placement & scale).
            if (m_rect != null && GetComponent<Canvas>() == null)
            {
                m_rect.anchoredPosition = m_restAnchoredPosition;
                m_rect.localScale = Vector3.one;
            }
        }
    }
}
