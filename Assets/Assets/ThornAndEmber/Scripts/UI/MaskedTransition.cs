using System;
using DG.Tweening;
using UnityEngine;


public class MaskedTransition : MonoBehaviour
{
    public RectTransform irisMask;
    public CanvasGroup blocker;
    public CanvasGroup emblem;
    public float fullSize = 3400f;
    public float coverTime = 0.55f;
    public float holdTime = 0.3f;
    public float revealTime = 0.65f;

    public bool IsPlaying { get; private set; }

    void Awake()
    {
        irisMask.sizeDelta = Vector2.zero;
        if (blocker) blocker.blocksRaycasts = false;
        if (emblem) emblem.alpha = 0f;
    }

    public void Play(Action atCover, Action onFinished = null)
    {
        IsPlaying = true;
        if (blocker) blocker.blocksRaycasts = true;
        irisMask.DOKill();

        var s = DOTween.Sequence().SetUpdate(true);
        s.Append(irisMask.DOSizeDelta(Vector2.one * fullSize, coverTime).SetEase(Ease.InOutCubic));
        if (emblem) s.Join(emblem.DOFade(1f, coverTime * 0.6f).SetDelay(coverTime * 0.4f));
        s.AppendCallback(() => atCover?.Invoke());
        s.AppendInterval(holdTime);
        if (emblem) s.Append(emblem.DOFade(0f, 0.2f));
        s.Append(irisMask.DOSizeDelta(Vector2.zero, revealTime).SetEase(Ease.InOutCubic));
        s.OnComplete(() =>
        {
            IsPlaying = false;
            if (blocker) blocker.blocksRaycasts = false;
            onFinished?.Invoke();
        });
    }

    public void Boot(Action onRevealStart = null)
    {
        IsPlaying = true;
        if (blocker) blocker.blocksRaycasts = true;
        irisMask.sizeDelta = Vector2.one * fullSize;
        if (emblem) emblem.alpha = 1f;

        var s = DOTween.Sequence().SetUpdate(true);
        s.AppendInterval(0.7f);
        if (emblem) s.Append(emblem.DOFade(0f, 0.25f));
        s.AppendCallback(() => onRevealStart?.Invoke());
        s.Append(irisMask.DOSizeDelta(Vector2.zero, revealTime).SetEase(Ease.InOutCubic));
        s.OnComplete(() =>
        {
            IsPlaying = false;
            if (blocker) blocker.blocksRaycasts = false;
        });
    }
}
