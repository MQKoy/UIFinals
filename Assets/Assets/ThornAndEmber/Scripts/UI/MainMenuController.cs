using DG.Tweening;
using UnityEngine;


public class MainMenuController : MonoBehaviour
{
    public RectTransform background;
    public RectTransform titleRect;
    public CanvasGroup title;
    public RectTransform divider;
    public float dividerWidth = 720f;
    public CanvasGroup subtitle;
    public CanvasGroup[] buttons;
    public CanvasGroup footer;

    Sequence seq;
    Tween bgTween;
    Vector2 titleHome;
    bool cached;

    void Awake() => Cache();

    void Cache()
    {
        if (cached) return;
        titleHome = titleRect.anchoredPosition;
        cached = true;
    }

    void OnDisable()
    {
        seq?.Kill();
        bgTween?.Kill();
    }

    public void PlayEntrance()
    {
        Cache();
        seq?.Kill();
        bgTween?.Kill();

        title.alpha = 0f;
        titleRect.anchoredPosition = titleHome + Vector2.up * 80f;
        divider.sizeDelta = new Vector2(0f, divider.sizeDelta.y);
        subtitle.alpha = 0f;
        footer.alpha = 0f;
        foreach (var b in buttons)
        {
            b.alpha = 0f;
            b.transform.localScale = Vector3.one * 0.85f;
            b.interactable = false;
        }

        seq = DOTween.Sequence().SetUpdate(true);
        seq.Append(title.DOFade(1f, 0.9f));
        seq.Join(titleRect.DOAnchorPos(titleHome, 0.9f).SetEase(Ease.OutCubic));
        seq.Insert(0.45f, divider.DOSizeDelta(new Vector2(dividerWidth, divider.sizeDelta.y), 0.8f).SetEase(Ease.OutQuart));
        seq.Insert(0.7f, subtitle.DOFade(1f, 0.6f));

        for (int i = 0; i < buttons.Length; i++)
        {
            var b = buttons[i];
            float t = 0.85f + i * 0.1f;
            seq.Insert(t, b.DOFade(1f, 0.35f));
            seq.Insert(t, b.transform.DOScale(1f, 0.45f).SetEase(Ease.OutBack));
        }
        seq.Insert(0.85f + buttons.Length * 0.1f, footer.DOFade(1f, 0.6f));
        seq.OnComplete(() =>
        {
            foreach (var b in buttons) b.interactable = true;
        });

        background.localScale = Vector3.one;
        bgTween = background.DOScale(1.06f, 18f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);
    }
}
