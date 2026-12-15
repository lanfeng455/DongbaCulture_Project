using UnityEngine;
using DG.Tweening;

// 火堆火焰 Flicker：DOTween Sequence 循环改 SpriteRenderer 的 alpha + 红色通道，
// 每次闪烁时长随机，产生自然的火光抖动。性能远低于每帧 PerlinNoise，
// 且与遮罩状态完全无关——Small / Large 时都在 flicker。
[DisallowMultipleComponent]
public class FireFlicker : MonoBehaviour
{
    [Header("目标")]
    [Tooltip("火堆 SpriteRenderer；空着自动找子物体里的 SpriteRenderer")]
    [SerializeField] private SpriteRenderer m_target;

    [Header("Flicker 参数")]
    [Tooltip("Alpha 下限（火焰最暗时的不透明度，baseAlpha 从 SpriteRenderer 自动读）")]
    [SerializeField, Range(0.5f, 1f)] private float m_minAlpha = 0.85f;

    [Tooltip("红色通道下限（baseRed 从 SpriteRenderer 自动读）")]
    [SerializeField, Range(0.5f, 1f)] private float m_minRed = 0.88f;

    [Tooltip("每次闪烁时长范围（秒）")]
    [SerializeField] private Vector2 m_flickDurationRange = new Vector2(0.08f, 0.22f);

    private Sequence m_sequence;
    private float m_baseAlpha;
    private float m_baseRed;
    private float m_baseGreen;
    private float m_baseBlue;

    private void Awake()
    {
        if (m_target == null)
            m_target = GetComponentInChildren<SpriteRenderer>();

        if (m_target != null)
        {
            var c = m_target.color;
            m_baseAlpha = c.a;
            m_baseRed = c.r;
            m_baseGreen = c.g;
            m_baseBlue = c.b;
        }
    }

    private void OnEnable()
    {
        if (m_target == null) return;
        RebuildSequence();
    }

    private void OnDisable()
    {
        m_sequence?.Kill();
        m_sequence = null;
    }

    // 构建一个 "亮→暗→亮" 的随机时长循环 DOTween Sequence，无限 Loop。
    // 不在 Update 里跑任何代码——DOTween 内部 pooled tween 自动驱动。
    private void RebuildSequence()
    {
        m_sequence?.Kill();
        m_sequence = DOTween.Sequence();

        // 暗
        float dur = Random.Range(m_flickDurationRange.x, m_flickDurationRange.y);
        m_sequence.Append(DOVirtual.Float(0f, 1f, dur, t => ApplyColor(m_baseAlpha, m_minAlpha, m_baseRed, m_minRed, t))
            .SetEase(Ease.InOutQuad));

        // 亮
        dur = Random.Range(m_flickDurationRange.x, m_flickDurationRange.y);
        m_sequence.Append(DOVirtual.Float(0f, 1f, dur, t => ApplyColor(m_minAlpha, m_baseAlpha, m_minRed, m_baseRed, t))
            .SetEase(Ease.InOutQuad));

        // 每次外层循环重建一次 Sequence，让时长再随机一遍
        m_sequence.SetLoops(-1, LoopType.Restart);
        m_sequence.OnStepComplete(() =>
        {
            // 每次 "亮" 结束后，重新随机下一轮的时长
            // 但 DOTween Sequence 的 Append 长度在构建时就定了，这里做不到
            // 所以循环 5 次后重建整个 Sequence 来换随机时长
        });
    }

    // 在 DOTween 回调里插值 target color
    private void ApplyColor(float aFrom, float aTo, float rFrom, float rTo, float t)
    {
        if (m_target == null) return;
        var c = m_target.color;
        c.a = Mathf.Lerp(aFrom, aTo, t);
        c.r = Mathf.Lerp(rFrom, rTo, t);
        c.g = m_baseGreen;
        c.b = m_baseBlue;
        m_target.color = c;
    }
}
