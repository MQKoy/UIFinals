using System;
using DG.Tweening;
using UnityEngine;


[RequireComponent(typeof(CanvasGroup))]
public class ScreenPanel : MonoBehaviour
{
    public enum Style { Fade, ScalePop, SlideUp }

    public Style style = Style.Fade;
    public RectTransform content;
    public float openDuration = 0.4f;
    public float closeDuration = 0.25f;

    CanvasGroup group;
    Sequence seq;
    Vector2 contentHome;
    bool homeCached;

    public bool IsOpen { get; private set; }

    CanvasGroup Group
    {
        get
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            return group;
        }
    }

    void CacheHome()
    {
        if (homeCached || content == null) return;
        contentHome = content.anchoredPosition;
        homeCached = true;
    }

    void ResetContent()
    {
        if (content == null) return;
        content.localScale = Vector3.one;
        content.anchoredPosition = contentHome;
    }

    public void Show(bool instant = false, Action onDone = null)
    {
        CacheHome();
        seq?.Kill();
        IsOpen = true;
        gameObject.SetActive(true);
        var g = Group;

        if (instant)
        {
            g.alpha = 1f;
            g.interactable = true;
            g.blocksRaycasts = true;
            ResetContent();
            onDone?.Invoke();
            return;
        }

        g.alpha = 0f;
        g.interactable = false;
        g.blocksRaycasts = true;

        if (content != null)
        {
            if (style == Style.ScalePop) content.localScale = Vector3.one * 0.88f;
            if (style == Style.SlideUp) content.anchoredPosition = contentHome + Vector2.down * 60f;
        }

        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(g.DOFade(1f, openDuration).SetEase(Ease.OutQuad));
        if (content != null)
        {
            if (style == Style.ScalePop)
                seq.Join(content.DOScale(1f, openDuration).SetEase(Ease.OutBack));
            else if (style == Style.SlideUp)
                seq.Join(content.DOAnchorPos(contentHome, openDuration).SetEase(Ease.OutCubic));
        }
        seq.OnComplete(() =>
        {
            g.interactable = true;
            onDone?.Invoke();
        });
    }

    public void Hide(bool instant = false, Action onDone = null)
    {
        CacheHome();
        seq?.Kill();

        if (!IsOpen && !gameObject.activeSelf)
        {
            onDone?.Invoke();
            return;
        }

        IsOpen = false;
        var g = Group;
        g.interactable = false;

        if (instant)
        {
            Finish();
            onDone?.Invoke();
            return;
        }

        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(g.DOFade(0f, closeDuration).SetEase(Ease.InQuad));
        if (content != null)
        {
            if (style == Style.ScalePop)
                seq.Join(content.DOScale(0.94f, closeDuration).SetEase(Ease.InQuad));
            else if (style == Style.SlideUp)
                seq.Join(content.DOAnchorPos(contentHome + Vector2.down * 30f, closeDuration).SetEase(Ease.InQuad));
        }
        seq.OnComplete(() =>
        {
            Finish();
            onDone?.Invoke();
        });
    }

    void Finish()
    {
        var g = Group;
        g.alpha = 0f;
        g.blocksRaycasts = false;
        ResetContent();
        gameObject.SetActive(false);
    }
}
