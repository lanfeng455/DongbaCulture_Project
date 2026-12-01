using UnityEngine;

namespace Ivan.Puzzle
{
    public partial class Beat4Puzzle
    {
        // Keep the existing game-prop silhouette. The golden-grain prop currently
        // reuses the chestnut glyph; it is not a verified dictionary glyph for rice.
        static readonly Color GoldenGrainInk = new Color(.55f, .31f, .065f, 1f);
        static readonly Color NutHalfPushInk = new Color(.74f, .23f, .055f, 1f);
        const float GoldenGrainScale = .8f;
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
            // Preserve the already-shipped in-game prop, not the scene's white-stone placeholder.
            if (m_dustSprite != null) renderer.sprite = m_dustSprite;
            renderer.color = GoldenGrainInk;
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
