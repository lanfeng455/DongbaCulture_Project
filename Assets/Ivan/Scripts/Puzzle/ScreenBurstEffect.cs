using UnityEngine;
using UnityEngine.UI;

namespace Ivan.Puzzle
{
    // 全屏瞬时演出：白色闪光 + 向外扩散的光环。
    // Beat_6 用在「神鸟睁眼」之前，作为 Bird Approach 的开场。
    // 运行时自建 Canvas，不依赖场景里已有的 UI 层级。
    [DisallowMultipleComponent]
    [AddComponentMenu("Puzzle/Screen Burst Effect")]
    public class ScreenBurstEffect : MonoBehaviour
    {
        [Header("外观")]
        [Tooltip("闪光颜色；alpha 表示最大不透明度")]
        [SerializeField] private Color m_flashColor = new Color(1f, 0.98f, 0.9f, 0.92f);
        [Tooltip("光环颜色")]
        [SerializeField] private Color m_ringColor = new Color(1f, 1f, 0.85f, 1f);

        [Header("时长")]
        [Tooltip("闪光淡出的秒数")]
        [SerializeField] private float m_flashDuration = 0.55f;
        [Tooltip("光环扩散的秒数")]
        [SerializeField] private float m_ringDuration = 0.75f;
        [Tooltip("光环相对闪光延迟出现的秒数")]
        [SerializeField] private float m_ringDelay = 0.05f;

        [Header("层级")]
        [Tooltip("要压过对白字幕（31000），所以默认更高")]
        [SerializeField] private int m_sortingOrder = 32000;

        private Canvas m_canvas;
        private Image m_flash;
        private Image m_ring;
        private float m_time;
        private bool m_playing;
        private DongbaPrototype.MRPuzzleStage m_mrStage;
        private SpriteRenderer m_mrRing;private Sprite m_ownedRing;private Material m_mrMaterial;
        private Ivan.Diorama.DioramaPlayerController m_actor;

        // 供 UnityEvent 调用
        public void Play()
        {
            m_mrStage=FindFirstObjectByType<DongbaPrototype.MRPuzzleStage>();
            if(m_mrStage!=null){
                m_actor=FindFirstObjectByType<Ivan.Diorama.DioramaPlayerController>();
                if(m_mrRing==null){
                    var node=new GameObject("Bird eye / local MR shimmer");node.transform.SetParent(m_mrStage.transform,false);node.layer=30;
                    m_mrRing=node.AddComponent<SpriteRenderer>();m_ownedRing=CreateRingSprite(256);m_mrRing.sprite=m_ownedRing;
                    m_mrMaterial=new Material(Resources.Load<Shader>("MRPuzzleInk"));m_mrMaterial.SetFloat("_Sprite",1);m_mrMaterial.SetFloat("_StageAlpha",1);m_mrRing.sharedMaterial=m_mrMaterial;m_mrRing.sortingOrder=120;
                }
                m_time=0;m_playing=true;m_mrRing.enabled=true;return;
            }
            EnsureUi();

            m_time = 0f;
            m_playing = true;
            m_canvas.enabled = true;

            m_flash.color = m_flashColor;
            m_flash.enabled = true;

            m_ring.color = m_ringColor;
            m_ring.rectTransform.localScale = Vector3.one * 0.35f;
            m_ring.enabled = true;
        }

        private void Update()
        {
            if (!m_playing) return;

            // 用不受 timeScale 影响的时间，暂停时特效也能播完
            m_time += Time.unscaledDeltaTime;

            if(m_mrStage!=null&&m_mrRing!=null){
                float t=Mathf.Clamp01(m_time/Mathf.Max(.01f,m_ringDuration));
                var origin=m_actor!=null?m_actor.transform.position+Vector3.up*1.8f:transform.position;
                m_mrRing.transform.position=m_mrStage.MapPoint(origin);
                var eyes=m_mrStage.Surface.worldCamera;
                m_mrRing.transform.rotation=Quaternion.LookRotation(m_mrRing.transform.position-eyes.transform.position);
                m_mrRing.transform.localScale=Vector3.one*Mathf.Lerp(.5f,3f,t);
                var tint=m_ringColor;tint.a=.55f*(1-t)*Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.12f));m_mrRing.color=tint;
                if(t>=1){m_mrRing.enabled=false;m_playing=false;}return;
            }
            float flashT = Mathf.Clamp01(m_time / Mathf.Max(0.01f, m_flashDuration));
            Color flash = m_flashColor;
            flash.a *= 1f - flashT * flashT;
            m_flash.color = flash;

            float ringT = Mathf.Clamp01((m_time - m_ringDelay) / Mathf.Max(0.01f, m_ringDuration));
            float scale = Mathf.Lerp(0.35f, 9f, ringT);
            m_ring.rectTransform.localScale = new Vector3(scale, scale, 1f);

            Color ring = m_ringColor;
            ring.a *= 1f - ringT;
            m_ring.color = ring;

            if (flashT >= 1f && ringT >= 1f)
            {
                m_playing = false;
                m_flash.enabled = false;
                m_ring.enabled = false;
                m_canvas.enabled = false;
            }
        }

        private void EnsureUi()
        {
            if (m_canvas != null) return;

            var canvasGo = new GameObject("Screen Burst Canvas");
            canvasGo.transform.SetParent(transform, false);

            m_canvas = canvasGo.AddComponent<Canvas>();
            m_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            m_canvas.sortingOrder = m_sortingOrder;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            m_flash = CreateFullScreenImage(canvasGo.transform, "Flash", null);

            var ringGo = new GameObject("Ring", typeof(RectTransform));
            ringGo.transform.SetParent(canvasGo.transform, false);
            m_ring = ringGo.AddComponent<Image>();
            m_ownedRing=CreateRingSprite(256);m_ring.sprite=m_ownedRing;
            m_ring.raycastTarget = false;
            m_ring.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            m_ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            m_ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            m_ring.rectTransform.sizeDelta = new Vector2(420f, 420f);
            m_ring.rectTransform.anchoredPosition = Vector2.zero;

            m_canvas.enabled = false;
        }

        void OnDestroy(){
            if(m_mrRing!=null)Destroy(m_mrRing.gameObject);
            if(m_ownedRing!=null){Destroy(m_ownedRing.texture);Destroy(m_ownedRing);}
            if(m_mrMaterial!=null)Destroy(m_mrMaterial);
        }
        private static Image CreateFullScreenImage(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;

            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        // 运行时生成一张圆环贴图，省掉额外美术资源
        private static Sprite CreateRingSprite(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;

            float center = (size - 1) * 0.5f;
            float outer = center;
            float inner = center * 0.88f;
            float mid = (inner + outer) * 0.5f;
            float halfBand = Mathf.Max(1f, (outer - inner) * 0.5f);

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - Mathf.Abs(distance - mid) / halfBand);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
