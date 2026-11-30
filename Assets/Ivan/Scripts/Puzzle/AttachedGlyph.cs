using UnityEngine;
using UnityEngine.Events;
using Ivan.Diorama;

namespace Ivan.Puzzle
{
    // 附着在某个目标（通常是玩家）身上的字形：默认跟随目标，
    // 可以切换贴图形态（闭眼 → 睁眼），并在释放时落回地面、变成可推动物体。
    //
    // Beat_6 的眼就是它：Attach() 出现在玩家头顶，OpenAndRelease() 睁眼并脱离。
    // 挂载：挂在眼的根上，把贴图换到 Glyph 的 SpriteRenderer 上。
    [DisallowMultipleComponent]
    [AddComponentMenu("Puzzle/Attached Glyph")]
    public class AttachedGlyph : MonoBehaviour
    {
        [Header("跟随")]
        [Tooltip("跟随的目标；留空时必须运行时调用 AttachToPlayer() 传入")]
        [SerializeField] private Transform m_followTarget;
        [Tooltip("相对目标的位置偏移（头顶）")]
        [SerializeField] private Vector3 m_offset = new Vector3(0f, 1.8f, 0f);
        [Tooltip("跟随时的平滑时间；0 表示硬跟随")]
        [SerializeField] private float m_followSmooth = 0.08f;

        [Header("形态")]
        [Tooltip("显示贴图的渲染器；留空则自动取子物体里的 SpriteRenderer")]
        [SerializeField] private SpriteRenderer m_renderer;
        [Tooltip("附着时的形态（闭眼）")]
        [SerializeField] private Sprite m_closedSprite;
        [Tooltip("释放后的形态（睁眼）")]
        [SerializeField] private Sprite m_openSprite;

        [Header("释放")]
        [Tooltip("释放后落回的地面高度")]
        [SerializeField] private float m_groundHeight = 0f;
        [Tooltip("释放后是否变成可推动物体")]
        [SerializeField] private bool m_makePushable = true;
        [Tooltip("释放时触发（挂后续剧情）")]
        [SerializeField] private UnityEvent m_onReleased = new();

        private bool m_isAttached;
        private Vector3 m_velocity;

        public bool IsAttached => m_isAttached;

        private void Awake()
        {
            if (m_renderer == null)
            {
                m_renderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        private void LateUpdate()
        {
            if (!m_isAttached || m_followTarget == null) return;

            Vector3 goal = m_followTarget.position + m_offset;

            if (m_followSmooth <= 0f)
            {
                transform.position = goal;
                return;
            }

            transform.position = Vector3.SmoothDamp(transform.position, goal, ref m_velocity, m_followSmooth);
        }

        // 附着到目标头顶，并切回「附着形态」
        public void Attach(Transform target)
        {
            m_followTarget = target;
            m_isAttached = true;
            gameObject.SetActive(true);
            SetSprite(m_closedSprite);
            SetPhysical(false);
        }

        public void AttachToPlayer()
        {
            var player = FindFirstObjectByType<DioramaPlayerController>();
            if (player == null)
            {
                Debug.LogWarning("[AttachedGlyph] 场景里找不到 DioramaPlayerController，无法附着。", this);
                return;
            }

            Attach(player.transform);
        }

        // 睁眼 + 脱离 + 落地 + 变成可推动物体
        public void OpenAndRelease()
        {
            m_isAttached = false;
            SetSprite(m_openSprite);

            Vector3 position = transform.position;
            position.y = m_groundHeight;
            transform.position = position;

            if (m_makePushable)
            {
                SetPhysical(true);
            }

            m_onReleased?.Invoke();
            Debug.Log($"[AttachedGlyph] {name} 已脱离并落在 ({position.x}, {position.y}, {position.z})。", this);
        }

        // 只睁眼，不脱离：眼继续跟着目标（Beat_6 用到）
        public void Open()
        {
            SetSprite(m_openSprite);
        }

        private void SetSprite(Sprite sprite)
        {
            if (m_renderer != null && sprite != null)
            {
                m_renderer.sprite = sprite;
            }
        }

        // 附着期间不要碰撞体 / 刚体；释放时补成和 PushableRock 一样的平面刚体
        private void SetPhysical(bool physical)
        {
            var colliders = GetComponentsInChildren<Collider>(true);
            foreach (var collider in colliders)
            {
                collider.enabled = physical;
            }

            var body = GetComponent<Rigidbody>();

            if (!physical)
            {
                if (body != null)
                {
                    body.isKinematic = true;
                }
                return;
            }

            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody>();
            }

            body.isKinematic = false;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            body.mass = 1f;
            body.linearDamping = 6f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;

            var obstacle = GetComponent<DioramaObstacle>();
            if (obstacle == null)
            {
                obstacle = gameObject.AddComponent<DioramaObstacle>();
            }
            obstacle.EnsureCollider();

            if (GetComponent<PushableRock>() == null)
            {
                gameObject.AddComponent<PushableRock>();
            }
        }
    }
}
