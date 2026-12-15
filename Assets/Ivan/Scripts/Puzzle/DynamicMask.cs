using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Ivan.Puzzle
{
    // Beat_7 动态光照遮罩：黑色全屏 Canvas + Shader 挖椭圆洞。
    // 锚定到火堆世界坐标的屏幕投影位置——玩家/相机都不会把它带跑。
    [DisallowMultipleComponent]
    [AddComponentMenu("Puzzle/Dynamic Mask")]
    public class DynamicMask : MonoBehaviour
    {
        [Header("锚点")]
        [Tooltip("火堆 Transform；遮罩洞会在 LateUpdate 里投影到屏幕跟随这个点")]
        [SerializeField] private Transform m_worldAnchor;

        [Header("遮罩尺寸（世界单位）")]
        [Tooltip("初始小洞半径，只看到火堆附近（外圈 = 全黑边界）")]
        [SerializeField] private float m_smallRadius = 8f;

        [Tooltip("内圈：火堆正中心完全透明的半径（世界单位）—— 像点光源的亮区")]
        [SerializeField] private float m_innerRadiusSmall = 3f;

        [Tooltip("云雾散开后的大遮罩，覆盖整个火塘区域（外圈）")]
        [SerializeField] private float m_largeRadiusX = 22f;

        [SerializeField] private float m_largeRadiusY = 12f;

        [Tooltip("大遮罩内圈半径（世界单位）")]
        [SerializeField] private float m_innerRadiusLarge = 8f;

        [Header("过渡")]
        [Tooltip("从小变大 / 从大变小 / 淡出的时长（秒）")]
        [SerializeField] private float m_transitionSeconds = 2f;

        [Header("火堆 Flicker")]
        [Tooltip("仅 Small 状态启用：椭圆洞半径小幅呼吸抖动，模拟点光源闪烁")]
        [SerializeField] private bool m_enableFlicker = true;
        [Tooltip("Flicker 呼吸速度（越小越慢越稳）")]
        [SerializeField] private float m_flickSpeed = 1.8f;
        [Tooltip("Flicker 幅度（半径相对基础值的 ±百分比；0.02 = ±2%）")]
        [SerializeField, Range(0f, 0.1f)] private float m_flickAmount = 0.025f;

        [Header("层级")]
        [Tooltip("遮罩不压对白字幕（对白是 31000），默认 30000")]
        [SerializeField] private int m_sortingOrder = 30000;

        private enum MaskState { Small, Large, Off }
        private MaskState m_state = MaskState.Small;

        private Canvas m_canvas;
        private Image m_maskImage;
        private Material m_maskMaterial;
        private CanvasGroup m_canvasGroup;
        private Camera m_camera;
        private bool m_initialized;

        // Shader uniform 缓存
        private static readonly int k_centerID = Shader.PropertyToID("_MaskCenter");
        private static readonly int k_radiusID = Shader.PropertyToID("_MaskRadius");
        private static readonly int k_innerRadiusID = Shader.PropertyToID("_InnerRadius");
        private static readonly int k_enabledID = Shader.PropertyToID("_MaskEnabled");
        private static readonly int k_canvasSizeID = Shader.PropertyToID("_CanvasSize");

        // 动画中的当前半径（世界单位）
        private float m_currentRadiusX;
        private float m_currentRadiusY;
        private float m_currentInnerRadius;

        // ===== 聚合日志：每秒一次性 Flush =====
        private static readonly StringBuilder s_logBuffer = new();
        private static float s_nextFlushTime;
        private static void Log(string msg)
        {
            s_logBuffer.AppendLine(msg);
            if (Time.realtimeSinceStartup >= s_nextFlushTime)
            {
                Debug.Log(s_logBuffer.ToString());
                s_logBuffer.Clear();
                s_nextFlushTime = Time.realtimeSinceStartup + 1f;
            }
        }
        private static void LogNow(string _)
        {
            // Debug.Log(msg);
            // s_logBuffer.Clear();
            // s_nextFlushTime = Time.realtimeSinceStartup + 1f;
        }

        // Runtime bootstrap：场景加载完主动找 DynamicMask 组件并初始化。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            LogNow($"[DynamicMask] Bootstrap() → FindObjectsByType<DynamicMask>...");
            var all = FindObjectsByType<DynamicMask>(FindObjectsSortMode.None);
            LogNow($"[DynamicMask] found {all.Length} instance(s)");
            foreach (var dm in all)
            {
                LogNow($"[DynamicMask] GO='{dm.gameObject.name}' activeSelf={dm.gameObject.activeSelf} enabled={dm.enabled}");
                if (!dm.gameObject.activeSelf) dm.gameObject.SetActive(true);
                if (!dm.enabled) dm.enabled = true;
                dm.ForceInitialize();
            }
        }

        /// <summary>供 Bootstrap 或外部代码主动触发初始化，不依赖 Awake。</summary>
        public void ForceInitialize()
        {
            if (m_initialized) return;
            m_camera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            EnsureUi();
            m_currentRadiusX = m_smallRadius;
            m_currentRadiusY = m_smallRadius;
            m_currentInnerRadius = m_innerRadiusSmall;
            m_initialized = true;
            LogNow($"[DynamicMask] ForceInitialize OK. cam={m_camera?.name}, anchor={m_worldAnchor?.name}, smallR={m_smallRadius}");
        }

        private void Awake()
        {
            LogNow($"[DynamicMask] Awake fired. GO='{gameObject.name}' activeSelf={gameObject.activeSelf} enabled={enabled}");
            ForceInitialize();
        }

        private void LateUpdate()
        {
            if (m_canvas == null || m_camera == null || m_maskMaterial == null) return;

            // 1. 世界锚点 → Canvas 像素中心坐标
            Vector2 center = Vector2.zero;
            if (m_worldAnchor != null)
            {
                Vector3 screenPos = m_camera.WorldToScreenPoint(m_worldAnchor.position);
                center = new Vector2(
                    screenPos.x - Screen.width * 0.5f,
                    screenPos.y - Screen.height * 0.5f
                );
            }
            m_maskMaterial.SetVector(k_centerID, new Vector4(center.x, center.y, 0f, 0f));

            // 2. 世界单位半径 → 屏幕像素半径
            float worldHeight = m_camera.orthographicSize * 2f;
            float worldUnitsPerPixel = worldHeight / Screen.height;
            float radiusXPx = m_currentRadiusX / worldUnitsPerPixel;
            float radiusYPx = m_currentRadiusY / worldUnitsPerPixel;
            m_maskMaterial.SetVector(k_radiusID, new Vector4(radiusXPx, radiusYPx, 0f, 0f));

            // 2.5 内圈（点光源亮区）也上传
            float innerPx = m_currentInnerRadius / worldUnitsPerPixel;

            // 2.6 Flicker：sin 波小幅呼吸抖动（±2.5%），模拟点光源闪烁。
            // 跟 Mask 状态无关——Small/Large 都闪，只是基础半径不同。
            if (m_enableFlicker)
            {
                float flick = Mathf.Sin(Time.time * m_flickSpeed) * m_flickAmount;
                float outerK = 1f + flick;
                float innerK = 1f + flick * 0.6f; // 内圈抖动略小
                radiusXPx *= outerK;
                radiusYPx *= outerK;
                innerPx *= innerK;
            }

            m_maskMaterial.SetVector(k_innerRadiusID, new Vector4(innerPx, innerPx, 0f, 0f));

            // 3. 始终启用遮罩
            m_maskMaterial.SetFloat(k_enabledID, 1f);
            m_maskMaterial.SetVector(k_canvasSizeID, new Vector4(Screen.width, Screen.height, 0f, 0f));

            // 每秒 1 条状态行
            if (Time.realtimeSinceStartup >= s_nextFlushTime - 0.01f || Time.frameCount % 60 == 0)
            {
                float worldSize = m_camera.orthographicSize * 2f;
                Log($"[DynamicMask] state: small={m_smallRadius} largeXY=({m_largeRadiusX},{m_largeRadiusY}) curXY=({m_currentRadiusX:F2},{m_currentRadiusY:F2}) state={m_state} anchor={m_worldAnchor?.name ?? "null"} radiusPX=({radiusXPx:F0},{radiusYPx:F0}) canvas={Screen.width}x{Screen.height} orthoSize={m_camera.orthographicSize} worldH={worldSize:F1}");
            }
        }

        // ========== 公共 API（供 UnityEvent 调用） ==========

        public void SetSmall()  => TransitionTo(MaskState.Small);
        public void SetLarge()  => TransitionTo(MaskState.Large);
        public void SetOff()    => TransitionTo(MaskState.Off);
        public void SetWorldAnchor(Transform anchor) => m_worldAnchor = anchor;

        private void TransitionTo(MaskState target)
        {
            m_state = target;
            LogNow($"[DynamicMask] TransitionTo {target}. cur=({m_currentRadiusX:F2},{m_currentRadiusY:F2}) small={m_smallRadius} largeXY=({m_largeRadiusX},{m_largeRadiusY})");

            if (target == MaskState.Off)
            {
                StopAllCoroutines();
                StartCoroutine(FadeOutRoutine(m_transitionSeconds));
                return;
            }

            m_canvas.enabled = true;
            if (m_canvasGroup.alpha < 1f) m_canvasGroup.alpha = 1f;

            float rx = (target == MaskState.Small) ? m_smallRadius : m_largeRadiusX;
            float ry = (target == MaskState.Small) ? m_smallRadius : m_largeRadiusY;
            float ri = (target == MaskState.Small) ? m_innerRadiusSmall : m_innerRadiusLarge;

            StopAllCoroutines();
            StartCoroutine(LerpMaskRoutine(rx, ry, ri, m_transitionSeconds));
        }

        private System.Collections.IEnumerator LerpMaskRoutine(float targetRX, float targetRY, float targetRI, float duration)
        {
            float startRX = m_currentRadiusX;
            float startRY = m_currentRadiusY;
            float startRI = m_currentInnerRadius;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                m_currentRadiusX = Mathf.Lerp(startRX, targetRX, k);
                m_currentRadiusY = Mathf.Lerp(startRY, targetRY, k);
                m_currentInnerRadius = Mathf.Lerp(startRI, targetRI, k);
                yield return null;
            }
            m_currentRadiusX = targetRX;
            m_currentRadiusY = targetRY;
            m_currentInnerRadius = targetRI;
        }

        private System.Collections.IEnumerator FadeOutRoutine(float duration)
        {
            float startA = m_canvasGroup.alpha;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                m_canvasGroup.alpha = Mathf.Lerp(startA, 0f, k);
                yield return null;
            }
            m_canvasGroup.alpha = 0f;
            m_canvas.enabled = false;
        }

        // ========== UI 构建 ==========

        private void EnsureUi()
        {
            if (m_canvas != null) return;

            var canvasGo = new GameObject("Dynamic Mask Canvas");
            canvasGo.transform.SetParent(transform, false);

            m_canvas = canvasGo.AddComponent<Canvas>();
            m_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            m_canvas.sortingOrder = m_sortingOrder;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            m_canvasGroup = canvasGo.AddComponent<CanvasGroup>();
            m_canvasGroup.alpha = 1f;

            // 全屏黑色 Image + Custom Shader
            m_maskImage = CreateFullScreenImage(canvasGo.transform, "Ellipse Mask Image");
            m_maskImage.color = Color.black;

            var shader = Shader.Find("UI/EllipseMask");
            LogNow($"[DynamicMask] Shader.Find: {(shader != null ? shader.name : "NULL!")}");
            if (shader == null)
            {
                Debug.LogError("[DynamicMask] Shader 'UI/EllipseMask' 找不到！请确认 UI_EllipseMask.shader 已导入 Unity。", this);
                return;
            }
            m_maskMaterial = new Material(shader);
            LogNow($"[DynamicMask] Canvas+Material OK. shader={shader.name}");
            m_maskImage.material = m_maskMaterial;
        }

        private static Image CreateFullScreenImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        private void OnDestroy()
        {
            if (m_maskMaterial != null) { Destroy(m_maskMaterial); m_maskMaterial = null; }
        }
    }
}
