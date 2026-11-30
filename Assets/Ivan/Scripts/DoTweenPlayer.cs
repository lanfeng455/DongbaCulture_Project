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

    public void PlayTween(int index)
    {
        try
        {
            var tween = myTweens[index];
            switch (tween.tweenType)
            {
                case TweenType.DoPunchScale:
                {
                    transform.DOPunchScale(tween.parm, tween.duration).SetEase(tween.ease).SetDelay(tween.delay);
                    break;
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning(e);
        }
    }
}
