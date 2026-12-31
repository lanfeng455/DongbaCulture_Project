using UnityEngine;

namespace Ivan.Puzzle
{
    public partial class Beat4Puzzle
    {
        static readonly Color NutHalfPushInk = new Color(.74f, .23f, .055f, 1f);
        const float GoldenGrainScale = 1f;
        Quaternion m_grainFrontRotation = Quaternion.identity;

        public SpriteRenderer GoldenGrainRenderer => m_grainObject != null
            ? m_grainObject.GetComponent<SpriteRenderer>() : null;
        public int NutHalfCount => m_halves.Count;
        public PushableRock NutHalfPushFeedback(int index) => index >= 0 && index < m_halves.Count
            && m_halves[index].Root != null ? m_halves[index].Root.GetComponent<PushableRock>() : null;

        static void ConfigureNutHalfFeedback(GameObject half)
        {
            var feedback = half.GetComponent<PushableRock>();
            if (feedback == null)
            {
                // Adding the reusable feedback also runs its body setup. Preserve
                // the split fruit's already-configured mass and drag.
                var body = half.GetComponent<Rigidbody>();
                float mass = body != null ? body.mass : 1f;
                float damping = body != null ? body.linearDamping : 6f;
                feedback = half.AddComponent<PushableRock>();
                if (body != null) { body.mass = mass; body.linearDamping = damping; }
            }
            feedback.enabled = true;
            feedback.SetPushColor(NutHalfPushInk);
            feedback.SetPushFeedback(true, true);
        }

        void ApplyGoldenGrainPresentation()
        {
            var renderer = GoldenGrainRenderer;
            if (renderer == null) return;
            renderer.sortingOrder = m_dustOrder + 2;
            // Match the native upright glyph plane. Keep this face throughout the
            // giveaway; a full Y spin can leave a sprite edge-on when it stops.
            m_grainFrontRotation = m_nutGlyph != null
                ? m_nutGlyph.rotation : m_grainObject.transform.rotation;
        }

        void ResetGoldenGrainPose()
        {
            if (m_grainObject == null) return;
            m_grainObject.transform.localScale = Vector3.one * GoldenGrainScale;
            m_grainObject.transform.rotation = m_grainFrontRotation;
        }
    }
}
