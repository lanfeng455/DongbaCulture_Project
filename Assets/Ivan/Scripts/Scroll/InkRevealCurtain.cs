using UnityEngine;

namespace Ivan.Scroll
{
    // Keep the authored reveal timing/event contract, without laying another paper
    // rectangle or dark ink front over the continuous scene floor. The physical
    // puzzle gate belongs to Puzzle1Presentation and Puzzle1ExitJourney.
    [DisallowMultipleComponent]
    [AddComponentMenu("Scroll/Ink Reveal Curtain")]
    public class InkRevealCurtain : MonoBehaviour
    {
        [SerializeField] private Vector2 m_size = new Vector2(20f, 15f);
        [SerializeField, Min(0f)] private float m_revealDuration = 2.5f;
        [SerializeField] private UnityEngine.Events.UnityEvent m_onRevealComplete = new();
        private bool m_covering;
        private bool m_completeFired;
        private float m_revealAge = -1f;

        public bool IsCovering => m_covering;

        private void Awake() => CoverInstant();

        private void Update()
        {
            if (m_revealAge < 0f) return;
            m_revealAge += Time.deltaTime;
            if (m_revealAge < m_revealDuration) return;
            m_revealAge = -1f;
            m_covering = false;
            if (m_completeFired) return;
            m_completeFired = true;
            m_onRevealComplete?.Invoke();
        }

        [ContextMenu("揭开（播放动画）")]
        public void Reveal()
        {
            if (m_revealAge >= 0f || !m_covering) return;
            m_revealAge = 0f;
            m_completeFired = false;
        }

        [ContextMenu("重新盖上（测试）")]
        public void CoverInstant()
        {
            m_revealAge = -1f;
            m_covering = true;
            m_completeFired = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, .35f, .25f, .9f);
            Gizmos.DrawWireCube(transform.position, new Vector3(m_size.x, .2f, m_size.y));
        }
    }
}
