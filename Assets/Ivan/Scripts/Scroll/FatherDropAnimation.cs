using UnityEngine;
using DG.Tweening;

namespace Ivan.Scroll
{
    // Beat 7 父亲降落演出：挂着的父亲从天花板降落 + 淡出，站着的父亲同步淡入。
    // 显式引用挂在 Inspector 里，不做任何运行时自动查找。
    public class FatherDropAnimation : MonoBehaviour
    {
        [Header("挂着的父亲（需要从天花板掉落 + 淡出的那个）")]
        [SerializeField] private Transform m_hangingFatherTransform;
        [SerializeField] private SpriteRenderer m_hangingFatherRenderer;

        [Header("站着的父亲（从透明淡入的那个）")]
        [SerializeField] private SpriteRenderer m_standingFatherRenderer;

        [Header("演出参数")]
        [Tooltip("挂着的父亲要落到的目标 Z（俯视角场景，Z=深度轴）")]
        [SerializeField] private float m_landZ = 0f;
        [Tooltip("降落耗时（秒）")]
        [SerializeField] private float m_dropDuration = 2f;
        [Tooltip("淡入淡出耗时（秒）")]
        [SerializeField] private float m_fadeDuration = 1.5f;
        [Tooltip("站着的父亲淡入后的半透明度")]
        [SerializeField, Range(0f, 1f)] private float m_finalAlpha = 0.5f;

        [SerializeField] private SpriteRenderer m_binding;
        internal bool BindingReleased => m_binding && !m_binding.enabled;
        private bool m_hasPlayed;

        private void OnEnable()
        {
            if (m_hasPlayed) return;
            // 延迟一帧让 Player C step 3 里其他 SetActive 先执行完
            DOVirtual.DelayedCall(0.1f, Play);
        }

        /// <summary>供 UnityEvent 调用。先把挂着的父亲 SetActive(true) 再播动画。</summary>
        public void Play()
        {
            if (m_hasPlayed) return;
            m_hasPlayed = true;

            if (m_hangingFatherTransform == null)
            {
                Debug.LogError("[FatherDropAnimation] m_hangingFatherTransform 未配置！", this);
                return;
            }
            if (m_hangingFatherRenderer == null)
            {
                Debug.LogError("[FatherDropAnimation] m_hangingFatherRenderer 未配置！", this);
                return;
            }
            if (m_standingFatherRenderer == null)
            {
                Debug.LogError("[FatherDropAnimation] m_standingFatherRenderer 未配置！", this);
                return;
            }

            Debug.Log($"[FatherDropAnimation] Play() 开始 — landZ={m_landZ}, drop={m_dropDuration}s, fade={m_fadeDuration}s", this);

            // 1. 先确保挂着的父亲 active（否则 DOTween 不生效）
            if (!m_hangingFatherTransform.gameObject.activeSelf)
            {
                Debug.Log("[FatherDropAnimation] 挂着的父亲 inactive → SetActive(true)");
                m_hangingFatherTransform.gameObject.SetActive(true);
            }

            // 1.5 停掉吊挂晃动（HangingSway 在 SetActive 时自动开始晃，降落前要先停 + 复位 X）
            if (m_hangingFatherTransform.TryGetComponent<HangingSway>(out var sway))
            {
                sway.StopSway();
            }

            // 2. 站着的父亲先 alpha=0 隐藏，等挂着的消失后再淡入
            Color c = m_standingFatherRenderer.color;
            c.a = 0f;
            m_standingFatherRenderer.color = c;

            // 3. 挂着的父亲：DOMoveZ 降落（俯视角 Z=深度轴） + DOFade 淡出
            if (m_binding)
            {
                var cord = m_binding.transform;
                float half = m_binding.sprite.bounds.size.y * cord.localScale.y * .5f;
                // Keep the upper end fixed while the freed end draws up.
                DOTween.Sequence().SetLink(gameObject)
                    .Append(cord.DOLocalMoveY(cord.localPosition.y + half, .42f).SetEase(Ease.OutQuad))
                    .Join(cord.DOScaleY(0, .42f).SetEase(Ease.OutQuad))
                    .Join(m_binding.DOFade(0, .42f))
                    .OnComplete(() => { if (m_binding) m_binding.enabled = false; });
            }
            m_hangingFatherTransform.DOMoveZ(m_landZ, m_dropDuration).SetEase(Ease.OutCubic);
            m_hangingFatherRenderer.DOFade(0f, m_fadeDuration).SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    Debug.Log("[FatherDropAnimation] 挂着的父亲淡出完成 → SetActive(false) + 站着的父亲 DOFade");
                    m_hangingFatherTransform.gameObject.SetActive(false);
                    m_standingFatherRenderer.DOFade(m_finalAlpha, m_fadeDuration).SetEase(Ease.OutQuad);
                });
        }
    }
}
