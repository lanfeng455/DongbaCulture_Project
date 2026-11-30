using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Ivan.Puzzle
{
    // 把一组 SpriteRenderer 依次淡出（默认按世界 X 从左到右），用于迷雾散去。
    // 只淡出列出来的渲染器，不碰它们的父物体上别的东西。
    [DisallowMultipleComponent]
    [AddComponentMenu("Puzzle/Fade Out Group")]
    public class FadeOutGroup : MonoBehaviour
    {
        [Header("目标")]
        [Tooltip("要淡出的渲染器；可以拖多个迷雾")]
        [SerializeField] private SpriteRenderer[] m_targets;

        [Header("节奏")]
        [Tooltip("单个目标淡出时长（秒）")]
        [SerializeField] private float m_duration = 2.5f;
        [Tooltip("相邻两个目标之间的延迟（秒），0 表示一起淡出")]
        [SerializeField] private float m_stagger = 0.25f;
        [Tooltip("按世界 X 从小到大排序，做出「从左向右散去」的效果")]
        [SerializeField] private bool m_sortByX = true;
        [Tooltip("淡完后隐藏对应物体")]
        [SerializeField] private bool m_disableWhenDone = true;

        public bool HasFinished { get; private set; }
        private bool started; private int remaining;
        public void FadeOut()
        {
            if (m_targets == null || m_targets.Length == 0)
            {
                Debug.LogWarning("[FadeOutGroup] 没有指定要淡出的渲染器。", this);
                return;
            }

            if(started)return;started=true;
            var ordered = new List<SpriteRenderer>(m_targets);
            ordered.RemoveAll(t=>t==null);remaining=ordered.Count;HasFinished=remaining==0;
            if (m_sortByX)
            {
                ordered.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                SpriteRenderer target = ordered[i];
                if (target == null) continue;

                float delay = i * m_stagger;
                DOTween.To(() => target.color.a, alpha => {var tint=target.color;tint.a=alpha;target.color=tint;}, 0f, m_duration).SetDelay(delay).SetLink(target.gameObject).OnComplete(() =>
                {
                    HasFinished=--remaining<=0;
                    if (m_disableWhenDone && target != null)
                    {
                        target.gameObject.SetActive(false);
                    }
                });
            }

            Debug.Log($"[FadeOutGroup] {ordered.Count} 个目标开始淡出。", this);
        }
    }
}
