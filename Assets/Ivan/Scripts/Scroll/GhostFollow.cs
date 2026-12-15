using UnityEngine;

// Beat_7 父亲幽灵：落地后半透明跟随 Gao 走。
// 只是视觉跟随，不加入物理系统——幽灵该穿墙就穿墙。
[DisallowMultipleComponent]
public class GhostFollow : MonoBehaviour
{
    [Header("跟随目标")]
    [Tooltip("高勒趣的根 Transform；空着会自动找 DioramaPlayerController")]
    [SerializeField] private Transform m_followTarget;

    [Header("跟随参数")]
    [Tooltip("跟随位置与玩家之间的滞后距离（越小越贴紧）")]
    [SerializeField] private float m_followBehindDistance = 1.2f;

    [Tooltip("玩家朝左走时幽灵在右侧 = +1（X 更大），朝右走时在左侧 = -1")]
    [SerializeField] private int m_followSideSign = 1;

    [Tooltip("Lerp 速度：越大跟得越快")]
    [SerializeField] private float m_followSpeed = 4f;

    [Tooltip("始终保持的半透明度")]
    [SerializeField, Range(0f, 1f)] private float m_alpha = 0.5f;

    [Header("启动")]
    [Tooltip("父亲落地后默认不跟随，等高勒趣走过来 + 寒暄完再由 Event 调 ResumeFollow()")]
    [SerializeField] private bool m_startStopped = true;

    private SpriteRenderer m_spriteRenderer;
    private bool m_stopped;
    private bool m_stopping;
    private float m_stopAge;
    private float m_baseFollowSpeed;

    private void Awake()
    {
        if (m_followTarget == null)
        {
            var player = FindFirstObjectByType<Ivan.Diorama.DioramaPlayerController>();
            if (player != null) m_followTarget = player.transform;
        }

        m_spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (m_spriteRenderer != null)
        {
            Color c = m_spriteRenderer.color;
            c.a = m_alpha;
            m_spriteRenderer.color = c;
        }

        m_stopped = m_startStopped;

        Debug.Log($"[GhostFollow] Awake — target={(m_followTarget != null ? m_followTarget.name : "null")}, sideSign={m_followSideSign}, behindDist={m_followBehindDistance}, speed={m_followSpeed}, startStopped={m_startStopped}", this);
    }

    private void Update()
    {
        if (m_followTarget == null) return;

        if (m_stopping)
        {
            m_stopAge += Time.deltaTime;
            const float k_stopDuration = 0.5f;
            float t = Mathf.Clamp01(m_stopAge / k_stopDuration);
            m_followSpeed = Mathf.Lerp(m_baseFollowSpeed, 0f, t);
            if (t >= 1f)
            {
                m_stopping = false;
                m_stopped = true;
            }
        }

        if (m_stopped) return;

        Vector3 playerPos = m_followTarget.position;
        Vector3 desired = new Vector3(
            playerPos.x + m_followSideSign * m_followBehindDistance,
            transform.position.y,
            transform.position.z
        );

        transform.position = Vector3.Lerp(transform.position, desired,
            Mathf.Clamp01(m_followSpeed * Time.deltaTime));
    }

    // 供 UnityEvent 调用：开始减速停下（0.5 秒内减速到 0）
    public void StopFollow()
    {
        Debug.Log($"[GhostFollow] StopFollow() called — was stopped={m_stopped}, stopping={m_stopping}, currentSpeed={m_followSpeed}", this);
        if (m_stopped || m_stopping) return;
        m_stopping = true;
        m_stopAge = 0f;
        m_baseFollowSpeed = m_followSpeed;
    }

    // 供 UnityEvent 调用：重新开始跟随
    public void ResumeFollow()
    {
        m_stopped = false;
        m_stopping = false;
        m_stopAge = 0f;
    }

    /// <summary>半透明 alpha 暴露出来，方便外部 DOTween 消散动画。</summary>
    public SpriteRenderer TargetRenderer => m_spriteRenderer;
}
