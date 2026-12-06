using System.Collections;
using UnityEngine;
using DG.Tweening;

public enum TweenType
{
    DoScale,
    DoPunchScale
}

public class DoTweenPlayer : MonoBehaviour
{
    [System.Serializable]
    public struct MyTween
    {
        public TweenType tweenType;
        public Ease ease;
        public float duration;
        public float delay;
        public Vector3 parm;
    }

    [SerializeField] private MyTween[] myTweens;
    private Vector3 m_baseScale;
    private Vector3 m_baseLocalPosition;
    private bool m_baseCached;
    private Coroutine m_activeRoutine;
    private int m_playCount;

    public bool IsAnimating => m_activeRoutine != null;
    public int PlayCount => m_playCount;

    private void Awake()
    {
        CacheBaseTransform();
    }

    private void OnDisable()
    {
        if (m_activeRoutine != null)
        {
            StopCoroutine(m_activeRoutine);
            m_activeRoutine = null;
        }
        if (m_baseCached)
        {
            transform.localScale = m_baseScale;
            transform.localPosition = m_baseLocalPosition;
        }
    }

    private void CacheBaseTransform()
    {
        if (m_baseCached) return;
        m_baseCached = true;
        m_baseScale = transform.localScale;
        m_baseLocalPosition = transform.localPosition;
    }

    public void PlayTween(int index)
    {
        if (myTweens == null || index < 0 || index >= myTweens.Length) return;
        CacheBaseTransform();
        var tween = myTweens[index];
        if (!isActiveAndEnabled) return;

        if (m_activeRoutine != null)
        {
            StopCoroutine(m_activeRoutine);
            m_activeRoutine = null;
        }
        transform.localScale = m_baseScale;
        transform.localPosition = m_baseLocalPosition;
        m_playCount++;

        // Pure Unity 6000.3-native animation (avoids legacy precompiled DOTween.dll Vector3 ABI mismatch).
        switch (tween.tweenType)
        {
            case TweenType.DoPunchScale:
                m_activeRoutine = StartCoroutine(PlayPunchScaleRoutine(tween));
                break;
            case TweenType.DoScale:
                m_activeRoutine = StartCoroutine(PlayScaleRoutine(tween));
                break;
        }
    }

    private IEnumerator PlayPunchScaleRoutine(MyTween tween)
    {
        if (tween.delay > 0f) yield return new WaitForSeconds(tween.delay);

        float dur = Mathf.Max(0.36f, tween.duration);
        Vector3 punch = new Vector3(
            Mathf.Sign(tween.parm.x == 0f ? 1f : tween.parm.x) * Mathf.Max(0.28f, Mathf.Abs(tween.parm.x)),
            Mathf.Sign(tween.parm.y == 0f ? 1f : tween.parm.y) * Mathf.Max(0.34f, Mathf.Abs(tween.parm.y)),
            Mathf.Sign(tween.parm.z == 0f ? 1f : tween.parm.z) * Mathf.Max(0.22f, Mathf.Abs(tween.parm.z)));

        const float hopHeight = 0.42f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            // Crisp elastic squash-and-stretch punch + joyful upward paper hop.
            float wave = Mathf.Sin(u * Mathf.PI * 3.5f) * Mathf.Exp(-u * 3.1f);
            float hop = Mathf.Sin(u * Mathf.PI) * hopHeight;
            transform.localScale = new Vector3(
                m_baseScale.x * (1f + punch.x * wave),
                m_baseScale.y * (1f + punch.y * wave),
                m_baseScale.z * (1f + punch.z * wave));
            transform.localPosition = m_baseLocalPosition + new Vector3(0f, hop, 0f);
            yield return null;
        }

        transform.localScale = m_baseScale;
        transform.localPosition = m_baseLocalPosition;
        m_activeRoutine = null;
    }

    private IEnumerator PlayScaleRoutine(MyTween tween)
    {
        if (tween.delay > 0f) yield return new WaitForSeconds(tween.delay);

        float dur = Mathf.Max(0.05f, tween.duration);
        Vector3 startScale = transform.localScale;
        Vector3 endScale = tween.parm;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            transform.localScale = Vector3.LerpUnclamped(startScale, endScale, u);
            yield return null;
        }

        transform.localScale = endScale;
        m_activeRoutine = null;
    }
}
