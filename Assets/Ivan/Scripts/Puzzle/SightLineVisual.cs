using UnityEngine;
using UnityEngine.Rendering;
using Ivan.Diorama;

namespace Ivan.Puzzle
{
    // The gaze pulses slowly: clear at its crest, faint between beats. No puzzle rules change.
    [RequireComponent(typeof(LineRenderer))]
    [AddComponentMenu("Puzzle/Sight Line Visual")]
    public class SightLineVisual : MonoBehaviour
    {
        [Tooltip("线的起点（一般挂一条蛇）")]
        [SerializeField] private Transform m_from;

        [Tooltip("线的终点（一般挂另一条蛇）")]
        [SerializeField] private Transform m_to;

        [Tooltip("线宽（米），正常镜头下保持可辨认")]
        [SerializeField] private float m_width = 0.10f;

        [Tooltip("呼吸峰值不透明度 0~1；谷值为峰值的 18%")]
        [Range(0f, 1f)]
        [SerializeField] private float m_opacity = 0.80f;
        [SerializeField, Min(.5f)] private float m_pulsePeriod = 2.4f;
        private float m_pulseAge;

        [Tooltip("通畅时的颜色")]
        [SerializeField] private Color m_clearColor = new(0.38f, 0.86f, 0.96f, 1f);

        [Tooltip("被挡住时的颜色")]
        [SerializeField] private Color m_blockedColor = new(0.95f, 0.42f, 0.36f, 1f);

        [Tooltip("线离地高度（米），避免穿进角色身体")]
        [SerializeField] private float m_height = 0.12f;

        [Tooltip("初始是否显示（谜题里一般先隐藏，分开后才出现）")]
        [SerializeField] private bool m_visibleOnStart = false;

        private LineRenderer m_line;
        private bool m_isBlocked;
        private bool m_isVisible;

        private void Awake()
        {
            m_line = GetComponent<LineRenderer>();
            m_line.useWorldSpace = true;
            m_line.positionCount = 2;
            m_line.textureMode = LineTextureMode.Stretch;
            m_line.alignment = LineAlignment.View;
            m_line.numCapVertices = 2;
            m_line.shadowCastingMode = ShadowCastingMode.Off;
            m_line.receiveShadows = false;

            if (m_line.sharedMaterial == null)
            {
                m_line.sharedMaterial = CreateLineMaterial();
            }

            ApplyStyle();
            SetVisible(m_visibleOnStart);
        }

        private void LateUpdate()
        {
            if (!m_isVisible) return;
            m_pulseAge += Time.deltaTime;
            ApplyStyle();
            ApplyPositions();
        }

        private void OnValidate()
        {
            if (m_line == null)
            {
                m_line = GetComponent<LineRenderer>();
            }
            ApplyStyle();
        }

        public void SetVisible(bool visible)
        {
            if (visible && !m_isVisible) m_pulseAge = 0f;
            m_isVisible = visible;
            if (m_line == null) return;
            m_line.enabled = visible;
            if (visible)
            {
                ApplyPositions();
            }
        }

        // 通畅/被挡只改颜色，线本身一直在，玩家能直观看出「视线被打断了」
        public void SetBlocked(bool blocked)
        {
            if (m_isBlocked == blocked) return;
            m_isBlocked = blocked;
            ApplyStyle();
        }

        public void SetOpacity(float opacity)
        {
            m_opacity = Mathf.Clamp01(opacity);
            ApplyStyle();
        }

        public void SetWidth(float width)
        {
            m_width = Mathf.Max(0.001f, width);
            ApplyStyle();
        }

        private void ApplyPositions()
        {
            if (m_line == null) return;
            if (m_from == null || m_to == null)
            {
                m_line.enabled = false;
                return;
            }

            Vector3 a = m_from.position;
            Vector3 b = m_to.position;
            a.y = m_height;
            b.y = m_height;

            m_line.SetPosition(0, a);
            m_line.SetPosition(1, b);
            // 层级跟着两端中点走，避免线盖在近处角色脸上
            m_line.sortingOrder = DioramaRiver.SortingOrderFor((a + b) * 0.5f);
        }

        private void ApplyStyle()
        {
            if (m_line == null) return;

            m_line.startWidth = m_width;
            m_line.endWidth = m_width;

            Color color = m_isBlocked ? m_blockedColor : m_clearColor;
            float wave = .5f + .5f * Mathf.Cos(m_pulseAge * Mathf.PI * 2f / Mathf.Max(.5f, m_pulsePeriod));
            color.a = Mathf.Clamp01(m_opacity) * Mathf.Lerp(.18f, 1f, wave * wave * (3f - 2f * wave));
            m_line.startColor = color;
            m_line.endColor = color;
        }

        // 材质：用 Sprite 默认着色器（支持顶点色/透明），线的颜色由 startColor/endColor 控制
        private static Material CreateLineMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                return null;
            }
            return new Material(shader);
        }
    }
}
