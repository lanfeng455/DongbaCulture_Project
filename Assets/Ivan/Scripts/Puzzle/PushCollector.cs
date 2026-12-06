using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Ivan.Puzzle
{
    // 通用「接收器」：把带指定分类（PushCollectible）的推动物推进来，
    // 收到指定数量后触发完成事件。野猪/老熊的接收、松鼠收松子、神鸟收眼都用它。
    //
    // 判定方式与 Beat4TriggerZone 一致：进 Trigger 就算送到，不要求停在原地理。
    // 挂载：挂在接收方（NPC 或空物体）上，运行时自动补一个球形 Trigger。
    [DisallowMultipleComponent]
    [AddComponentMenu("Puzzle/Push Collector")]
    public class PushCollector : MonoBehaviour
    {
        [Header("接收规则")]
        [Tooltip("接收半径（米）")]
        [SerializeField] private float m_radius = 1.2f;
        [Tooltip("只接收这个分类的推动物；留空表示任何分类都收")]
        [SerializeField] private string m_acceptsKind = "";
        [Tooltip("需要收到几个才算完成")]
        [SerializeField] private int m_requiredCount = 1;
        [Tooltip("收到后是否把该物体隐藏（NPC 收下带走的效果）")]
        [SerializeField] private bool m_consumeOnReceive = true;

        [Header("事件")]
        [Tooltip("每收到一个触发")]
        [SerializeField] private UnityEvent m_onReceived = new();
        [Tooltip("收满时触发（挂后续剧情 / 淡出迷雾等）")]
        [SerializeField] private UnityEvent m_onCompleted = new();

        // 供脚本订阅：完成时广播
        public event Action Completed;
        public event Action<int, int> Progress;

        private int m_count;
        private readonly HashSet<int> m_collected = new();
        private static AudioClip s_fallbackReceiveClip;

        public int Count => m_count;
        public int RequiredCount => m_requiredCount;
        public bool IsCompleted => m_count >= m_requiredCount;

        private void Awake()
        {
            EnsureTrigger();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsCompleted) return;

            var collectible = other.GetComponentInParent<PushCollectible>();
            if (collectible == null) return;

            // 同一件东西的多个碰撞体只算一次
            int id = collectible.gameObject.GetInstanceID();
            if (m_collected.Contains(id)) return;

            if (!string.IsNullOrEmpty(m_acceptsKind) &&
                !string.Equals(collectible.Kind, m_acceptsKind, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            m_collected.Add(id);
            m_count++;

            m_onReceived?.Invoke();
            EnsureReceiveFeedback();
            Progress?.Invoke(m_count, m_requiredCount);
            Debug.Log($"[PushCollector] {name} 收到 {collectible.name}（{m_count}/{m_requiredCount}）", this);

            if (m_consumeOnReceive)
            {
                collectible.gameObject.SetActive(false);
            }

            if (IsCompleted)
            {
                Completed?.Invoke();
                m_onCompleted?.Invoke();
                Debug.Log($"[PushCollector] {name} 收齐 {m_requiredCount} 个，完成。", this);
            }
        }

        // 让同一接收器可以被复用（例如重开一段演出）
        public void ResetCollector()
        {
            m_count = 0;
            m_collected.Clear();
        }

        private void EnsureReceiveFeedback()
        {
            // Guarantee audible reception feedback (e.g. pine nuts delivered to squirrel)
            // even if the scene AudioSource resource is quiet or missing a direct clip binding.
            if (string.Equals(m_acceptsKind, "Nut", StringComparison.OrdinalIgnoreCase))
            {
                if (s_fallbackReceiveClip == null)
                {
                    s_fallbackReceiveClip = Resources.Load<AudioClip>("Audio/ForestSfx/feed");
                }
                var source = GetComponent<AudioSource>();
                if (source == null)
                {
                    source = gameObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.spatialBlend = 0f;
                }
                if (s_fallbackReceiveClip != null)
                {
                    source.PlayOneShot(s_fallbackReceiveClip, 0.85f);
                }
                else if (!source.isPlaying && (source.clip != null || source.resource != null))
                {
                    source.Play();
                }
            }
        }

        private void EnsureTrigger()
        {
            var sphere = GetComponent<SphereCollider>();
            if (sphere == null)
            {
                sphere = gameObject.AddComponent<SphereCollider>();
            }

            sphere.isTrigger = true;
            sphere.radius = m_radius;
            sphere.center = Vector3.zero;
        }
    }
}
