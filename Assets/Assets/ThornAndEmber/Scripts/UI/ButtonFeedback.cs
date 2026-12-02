using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonFeedback : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    IPointerClickHandler, ISelectHandler, IDeselectHandler
{
    public Image fill;
    public Image frame;
    public Image marker;
    public TMP_Text label;

    public Color fillNormal = UIPalette.InkSoft;
    public Color fillHover = UIPalette.InkLight;
    public Color fillPressed = UIPalette.Ink;
    public Color frameNormal = new Color(0.62f, 0.55f, 0.4f, 1f);
    public Color frameHover = Color.white;
    public Color labelNormal = UIPalette.Cream;
    public Color labelHover = UIPalette.GoldBright;

    public float hoverScale = 1.05f;
    public float pressScale = 0.96f;
    public float duration = 0.15f;

    Button button;
    Tween scaleTween;
    bool hovering;
    bool lastInteractable = true;

    void Awake()
    {
        button = GetComponent<Button>();
        ApplyInstant(false);
    }

    void OnDisable()
    {
        DOTween.Kill(this);
        scaleTween?.Kill();
        hovering = false;
        transform.localScale = Vector3.one;
        ApplyInstant(false);
    }

    void LateUpdate()
    {
        if (button == null) return;
        if (button.interactable != lastInteractable)
        {
            lastInteractable = button.interactable;
            ApplyInstant(false);
        }
    }

    void ApplyInstant(bool hover)
    {
        bool on = button == null || button.interactable;
        float dim = on ? 1f : 0.4f;
        if (fill)  fill.color  = Dim(hover && on ? fillHover : fillNormal, dim);
        if (frame) frame.color = Dim(hover && on ? frameHover : frameNormal, dim);
        if (label) label.color = Dim(hover && on ? labelHover : labelNormal, dim);
        if (marker)
        {
            var c = marker.color; c.a = hover && on ? 1f : 0f; marker.color = c;
        }
    }

    static Color Dim(Color c, float a) { c.a *= a; return c; }

    void Transition(bool on)
    {
        if (button != null && !button.interactable) return;
        hovering = on;

        scaleTween?.Kill();
        scaleTween = transform.DOScale(on ? hoverScale : 1f, duration).SetEase(Ease.OutQuad).SetUpdate(true);

        DOTween.Kill(this);
        if (fill)  fill.DOColor(on ? fillHover : fillNormal, duration).SetUpdate(true).SetId(this);
        if (frame) frame.DOColor(on ? frameHover : frameNormal, duration).SetUpdate(true).SetId(this);
        if (label)
        {
            Color target = on ? labelHover : labelNormal;
            DOTween.To(() => label.color, x => label.color = x, target, duration).SetUpdate(true).SetId(this);
        }
        if (marker) marker.DOFade(on ? 1f : 0f, duration).SetUpdate(true).SetId(this);
    }

    public void OnPointerEnter(PointerEventData e) => Transition(true);
    public void OnPointerExit(PointerEventData e) => Transition(false);
    public void OnSelect(BaseEventData e) => Transition(true);
    public void OnDeselect(BaseEventData e) => Transition(false);

    public void OnPointerDown(PointerEventData e)
    {
        if (button != null && !button.interactable) return;
        scaleTween?.Kill();
        scaleTween = transform.DOScale(pressScale, 0.07f).SetUpdate(true);
        if (fill) fill.DOColor(fillPressed, 0.07f).SetUpdate(true).SetId(this);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (button != null && !button.interactable) return;
        scaleTween?.Kill();
        scaleTween = transform.DOScale(hovering ? hoverScale : 1f, 0.1f).SetUpdate(true);
        if (fill) fill.DOColor(hovering ? fillHover : fillNormal, 0.1f).SetUpdate(true).SetId(this);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (button != null && !button.interactable) return;
        scaleTween?.Kill();
        transform.localScale = Vector3.one * hoverScale;
        scaleTween = transform.DOPunchScale(Vector3.one * 0.08f, 0.25f, 8, 0.5f).SetUpdate(true);
    }
}
