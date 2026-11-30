using UnityEngine;

namespace Ivan.Puzzle
{
    // 可晃动草：碰撞体自动做成 Trigger，不阻挡实体；
    // 有任何带刚体的东西（玩家 / 推着的物体）经过时，草的视觉子物体晃一下并播放沙沙声。
    //
    // 挂载：挂在草（Dictionary 可晃动草）的根上即可，不需要手动加碰撞体。
    [DisallowMultipleComponent]
    [AddComponentMenu("Puzzle/Shakeable Grass")]
    public class ShakeableGrass : MonoBehaviour
    {
        [Tooltip("晃动的视觉子物体；留空则自动取第一个 SpriteRenderer")]
        [SerializeField] private Transform m_visual;

        [Header("晃动")]
        [Tooltip("最大晃动角度（度）")]
        [SerializeField] private float m_shakeAngle = 7f;
        [Tooltip("晃动时长（秒）")]
        [SerializeField] private float m_shakeDuration = 0.45f;
        [Tooltip("两次晃动之间的最短间隔（秒），避免持续摩擦时抖个不停")]
        [SerializeField] private float m_cooldown = 0.35f;

        [Header("触发盒")]
        [Tooltip("触发盒相对字形包围盒的宽 / 高倍数")]
        [SerializeField] private Vector2 m_triggerScale = new Vector2(1.15f, 1.3f);

        [Header("声音")]
        [Tooltip("沙沙声；留空则只有晃动没有声音")]
        [SerializeField] private AudioClip m_rustleClip;
        [Range(0f, 1f)]
        [SerializeField] private float m_volume = 0.8f;

        private AudioSource m_audio;
        private Quaternion m_baseRotation;
        private float m_nextShakeTime;
        private float m_shakeAge = -1f;

        private void Awake()
        {
            if (m_visual == null)
            {
                var renderer = GetComponentInChildren<SpriteRenderer>();
                m_visual = renderer != null ? renderer.transform : transform;
            }

            m_baseRotation = m_visual.localRotation;
            EnsureTrigger();
            EnsureAudio();
        }

        private void Update()
        {
            if (m_shakeAge < 0f) return;

            m_shakeAge += Time.deltaTime;
            float t = Mathf.Clamp01(m_shakeAge / Mathf.Max(0.01f, m_shakeDuration));

            // 阻尼正弦：来回摆三次左右，幅度随进度衰减到 0
            float angle = Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * m_shakeAngle;
            m_visual.localRotation = m_baseRotation * Quaternion.Euler(0f, 0f, angle);

            if (t >= 1f)
            {
                m_shakeAge = -1f;
                m_visual.localRotation = m_baseRotation;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // 静态碰撞体（没有刚体）踩过去不算，避免画面外的东西误触发
            if (other.attachedRigidbody == null) return;
            if (Time.time < m_nextShakeTime) return;

            m_nextShakeTime = Time.time + m_cooldown;
            m_shakeAge = 0f;

            if (m_rustleClip != null && m_audio != null)
            {
                m_audio.PlayOneShot(m_rustleClip, m_volume);
            }
        }

        private void OnDisable()
        {
            if (m_visual != null)
            {
                m_visual.localRotation = m_baseRotation;
            }
            m_shakeAge = -1f;
        }

        // 没有碰撞体就按字形包围盒补一个 Trigger，保证「不挡路但能被穿过去」
        private void EnsureTrigger()
        {
            var collider = GetComponent<Collider>();

            if (collider == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                var renderer = m_visual.GetComponent<SpriteRenderer>();

                if (renderer != null)
                {
                    Bounds bounds = renderer.bounds;
                    Vector3 scale = transform.lossyScale;

                    box.size = new Vector3(
                        bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
                        bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
                        1f) * m_triggerScale;
                    box.center = transform.InverseTransformPoint(bounds.center);
                }

                collider = box;
            }

            collider.isTrigger = true;
        }

        private void EnsureAudio()
        {
            if (m_rustleClip == null) return;

            m_audio = GetComponent<AudioSource>();
            if (m_audio == null)
            {
                m_audio = gameObject.AddComponent<AudioSource>();
            }

            m_audio.playOnAwake = false;
            m_audio.spatialBlend = 0f;
        }
    }
}
