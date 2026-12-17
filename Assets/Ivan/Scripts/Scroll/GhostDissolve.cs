using UnityEngine;
using DG.Tweening;

// 灵魂消散演出：粒子 + SpriteRenderer 渐出，完成后自动隐藏 GO。
// 挂在"俄高勒（站着的）"上；Player F 末尾的 UnityEvent 调 Play()。
// 粒子的形状 / 颜色 / 速率在 ParticleSystem 组件上自行调整。
[DisallowMultipleComponent]
public class GhostDissolve : MonoBehaviour
{
    [Header("目标")]
    [Tooltip("要渐出的 SpriteRenderer；空着自动找子物体里的")]
    [SerializeField] private SpriteRenderer m_target;

    [Tooltip("消散粒子；空着自动找子物体里的 ParticleSystem")]
    [SerializeField] private ParticleSystem m_particles;

    [Header("参数")]
    [Tooltip("渐出时长（秒）")]
    [SerializeField] private float m_fadeSeconds = 2f;

    [Tooltip("渐出完成后自动 SetActive(false)")]
    [SerializeField] private bool m_deactivateWhenDone = true;

    private Tween m_tween;

    private void Awake()
    {
        if (m_target == null) m_target = GetComponentInChildren<SpriteRenderer>();
        if (m_particles == null) m_particles = GetComponentInChildren<ParticleSystem>();
    }

    // Player F 末尾 UnityEvent 调这个
    public void Play()
    {
        if (m_target == null)
        {
            Debug.LogError("[GhostDissolve] 没找到 SpriteRenderer，消散动画不会执行", this);
            return;
        }

        m_particles?.Play();

        m_tween?.Kill();
        m_tween = m_target.DOFade(0f, m_fadeSeconds)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                if (m_deactivateWhenDone) gameObject.SetActive(false);
            });
    }

    private void OnDisable()
    {
        m_tween?.Kill();
        m_tween = null;
    }
}
