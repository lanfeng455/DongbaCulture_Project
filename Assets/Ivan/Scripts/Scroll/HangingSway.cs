using UnityEngine;
using DG.Tweening;

namespace Ivan.Scroll
{
    // 俄高勒（挂着的）吊挂晃动：X 轴小幅平移钟摆缓动。
    // 俯视角下旋转难以表现，改用平移：中→右→穿中→左→回中 无限循环。
    // FatherDropAnimation 降落前调 StopSway() 停止并复位 X。
    [DisallowMultipleComponent]
    public class HangingSway : MonoBehaviour
    {
        [Tooltip("单侧最大平移距离（世界单位）")]
        [SerializeField] private float m_amplitude = 0.15f;

        [Tooltip("单程（中→右）时长（秒）；完整钟摆一圈约 4 倍")]
        [SerializeField] private float m_halfCycleSeconds = 2.2f;

        private Sequence m_sequence;
        private Vector3 m_basePosition;

        private void Awake()
        {
            m_basePosition = transform.localPosition;
        }

        private void OnEnable()
        {
            StartSway();
        }

        private void OnDisable()
        {
            StopSway();
        }

        private void StartSway()
        {
            StopSway();

            m_sequence = DOTween.Sequence();
            // 中 → 右（半程）
            m_sequence.Append(transform.DOLocalMoveX(m_basePosition.x + m_amplitude, m_halfCycleSeconds).SetEase(Ease.InOutSine));
            // 右 → 左（全程，穿过中间）
            m_sequence.Append(transform.DOLocalMoveX(m_basePosition.x - m_amplitude, m_halfCycleSeconds * 2f).SetEase(Ease.InOutSine));
            // 左 → 中（半程）
            m_sequence.Append(transform.DOLocalMoveX(m_basePosition.x, m_halfCycleSeconds).SetEase(Ease.InOutSine));
            m_sequence.SetLoops(-1, LoopType.Restart);
        }

        /// <summary>停晃并复位 X（不动 Y/Z，避免干扰 FatherDropAnimation 的 Z 轴降落）。</summary>
        public void StopSway()
        {
            m_sequence?.Kill();
            m_sequence = null;

            var p = transform.localPosition;
            p.x = m_basePosition.x;
            transform.localPosition = p;
        }
    }
}
