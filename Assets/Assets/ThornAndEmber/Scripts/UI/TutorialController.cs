using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class TutorialController : MonoBehaviour
{
    enum Demo { None, Sprint, Hit, Coin }

    [System.Serializable]
    class Step
    {
        public string title;
        [TextArea] public string body;
        public string controls;
        public Demo demo;
        public string demoLabel;
        public string tryLabel;
    }

    public TMP_Text stepCounter;
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public TMP_Text controlsText;

    public RectTransform stepContent;
    public CanvasGroup stepContentGroup;

    public Image progressFill;
    public Image[] dots;

    public GameObject demoPanel;
    public TMP_Text demoLabel;
    public Image demoFill;
    public TMP_Text demoValue;
    public TMP_Text demoDone;
    public Button demoTryButton;
    public TMP_Text demoTryLabel;

    public Button nextButton;
    public TMP_Text nextLabel;
    public Button backButton;
    public Button skipButton;

    public event Action Finished;

    readonly Step[] steps =
    {
        new Step
        {
            title = "YOUR OBJECTIVE",
            body = "Winter comes early to Bohemia. Your village is ash, and the only roof left to you lies in the town of Rathgard.\n\n" +
                   "Gather twenty groschen for the toll at the east gate and reach Rathgard before the first snow. " +
                   "Your current objective is always shown at the top right of the screen.",
            controls = "Track your goal in the OBJECTIVE panel",
            demo = Demo.None
        },
        new Step
        {
            title = "MOVE AND SPRINT",
            body = "Sprinting is quick, but it costs STAMINA. Run dry and you are left out of breath until it recovers.\n\n" +
                   "Hold the sprint key and watch the green stamina bar drain. Let go and it refills after a short pause.",
            controls = "Hold  SPACE  to sprint",
            demo = Demo.Sprint,
            demoLabel = "STAMINA",
            tryLabel = "Sprint"
        },
        new Step
        {
            title = "HEALTH AND HEALING",
            body = "Blows from bandits and wolves wear down your HEALTH. A pale trail on the bar shows what you just lost.\n\n" +
                   "Take a hit to see it happen. In the field, press Q to eat bread and recover health.",
            controls = "F  take a hit (practice)        Q  eat bread",
            demo = Demo.Hit,
            demoLabel = "HEALTH",
            tryLabel = "Take a hit"
        },
        new Step
        {
            title = "FIND COIN",
            body = "Coin lies in pouches and purses along the road. Stand close to anything shiny and interact to take it.\n\n" +
                   "Each pickup raises your GROSCHEN and fills the objective progress bar toward the toll.",
            controls = "Press  E  to interact and pick up coin",
            demo = Demo.Coin,
            demoLabel = "TOLL PROGRESS",
            tryLabel = "Pick up coin"
        },
        new Step
        {
            title = "PAUSE AND RETURN",
            body = "Need a breath? Press ESC at any time to pause, change options, restart your journey or return to the main menu.\n\n" +
                   "You can read this guide again at any time from HOW TO PLAY on the main menu or the pause menu.\n\n" +
                   "Good fortune, Tomas.",
            controls = "Press  ESC  to pause",
            demo = Demo.None
        }
    };

    int index;
    bool busy;
    float demoAmount;
    bool demoCompleted;
    int hits;
    Sequence stepSeq;
    Tween demoTween, progressTween;
    Vector2 contentHome;
    bool cached;

    void Awake()
    {
        Cache();
        nextButton.onClick.AddListener(Next);
        backButton.onClick.AddListener(Previous);
        skipButton.onClick.AddListener(Finish);
        demoTryButton.onClick.AddListener(DoDemoAction);
    }

    void Cache()
    {
        if (cached) return;
        contentHome = stepContent.anchoredPosition;
        cached = true;
    }

    void OnDisable()
    {
        stepSeq?.Kill();
        demoTween?.Kill();
        progressTween?.Kill();
        busy = false;
    }

    public void Begin()
    {
        Cache();
        stepSeq?.Kill();
        busy = false;
        index = 0;
        stepContent.anchoredPosition = contentHome;
        stepContentGroup.alpha = 1f;
        SetupStep(false);
        for (int i = 0; i < dots.Length; i++) StyleDot(i, false);
        progressFill.fillAmount = 0f;
        AnimateProgress();
    }

    void Next()
    {
        if (busy) return;
        if (index >= steps.Length - 1) { Finish(); return; }
        GoTo(index + 1, 1);
    }

    void Previous()
    {
        if (busy || index == 0) return;
        GoTo(index - 1, -1);
    }

    void Finish() => Finished?.Invoke();

    void GoTo(int target, int dir)
    {
        busy = true;
        stepSeq?.Kill();

        stepSeq = DOTween.Sequence().SetUpdate(true);
        stepSeq.Append(stepContent.DOAnchorPos(contentHome + Vector2.left * 90f * dir, 0.22f).SetEase(Ease.InQuad));
        stepSeq.Join(stepContentGroup.DOFade(0f, 0.22f));
        stepSeq.AppendCallback(() =>
        {
            index = target;
            stepContent.anchoredPosition = contentHome + Vector2.right * 90f * dir;
            SetupStep(true);
            AnimateProgress();
        });
        stepSeq.Append(stepContent.DOAnchorPos(contentHome, 0.35f).SetEase(Ease.OutCubic));
        stepSeq.Join(stepContentGroup.DOFade(1f, 0.3f));
        stepSeq.OnComplete(() => busy = false);
    }

    void SetupStep(bool animateDots)
    {
        var s = steps[index];
        titleText.text = s.title;
        bodyText.text = s.body;
        controlsText.text = s.controls;
        stepCounter.text = $"STEP {index + 1} OF {steps.Length}";

        bool last = index == steps.Length - 1;
        nextLabel.text = last ? "Begin Journey" : "Next";
        backButton.interactable = index > 0;

        demoPanel.SetActive(s.demo != Demo.None);
        var br = bodyText.rectTransform;
        br.sizeDelta = new Vector2(s.demo != Demo.None ? 660f : 1180f, br.sizeDelta.y);
        demoCompleted = false;
        hits = 0;
        demoDone.alpha = 0f;
        demoTween?.Kill();

        if (s.demo != Demo.None)
        {
            demoLabel.text = s.demoLabel;
            demoTryLabel.text = s.tryLabel;
            demoAmount = s.demo == Demo.Coin ? 0f : 1f;
            demoFill.color = s.demo == Demo.Sprint ? UIPalette.Moss :
                             s.demo == Demo.Hit ? UIPalette.Oxblood : UIPalette.Gold;
            demoFill.fillAmount = demoAmount;
            UpdateDemoValue();
        }

        for (int i = 0; i < dots.Length; i++) StyleDot(i, animateDots);
    }

    void StyleDot(int i, bool animate)
    {
        bool active = i == index;
        bool done = i < index;
        Color c = active ? UIPalette.GoldBright : done ? UIPalette.Gold : new Color(UIPalette.Muted.r, UIPalette.Muted.g, UIPalette.Muted.b, 0.45f);
        float scale = active ? 1.5f : 1f;
        dots[i].DOKill();
        dots[i].transform.DOKill();
        if (animate)
        {
            dots[i].DOColor(c, 0.3f).SetUpdate(true);
            dots[i].transform.DOScale(scale, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
        }
        else
        {
            dots[i].color = c;
            dots[i].transform.localScale = Vector3.one * scale;
        }
    }

    void AnimateProgress()
    {
        progressTween?.Kill();
        float target = (index + 1) / (float)steps.Length;
        progressTween = progressFill.DOFillAmount(target, 0.5f).SetEase(Ease.OutCubic).SetUpdate(true);
    }


    void Update()
    {
        var d = steps[index].demo;
        if (d == Demo.None || busy) return;

        switch (d)
        {
            case Demo.Sprint:
                if (InputCompat.Held(InputCompat.Act.Sprint))
                {
                    SetDemo(demoAmount - 0.45f * Time.unscaledDeltaTime);
                    CheckDone(demoAmount < 0.45f);
                }
                else if (!demoTween.IsActive())
                {
                    SetDemo(demoAmount + 0.25f * Time.unscaledDeltaTime);
                }
                break;
            case Demo.Hit:
                if (InputCompat.Pressed(InputCompat.Act.Hit)) DoDemoAction();
                break;
            case Demo.Coin:
                if (InputCompat.Pressed(InputCompat.Act.Interact)) DoDemoAction();
                break;
        }
    }

    void DoDemoAction()
    {
        var d = steps[index].demo;
        if (d == Demo.None || busy) return;

        switch (d)
        {
            case Demo.Sprint:
                demoTween?.Kill();
                demoTween = DOTween.To(() => demoAmount, SetDemo, Mathf.Max(0.1f, demoAmount - 0.5f), 0.6f)
                    .SetEase(Ease.Linear).SetUpdate(true);
                CheckDone(demoAmount - 0.5f < 0.45f);
                break;
            case Demo.Hit:
                hits++;
                demoTween?.Kill();
                demoTween = DOTween.To(() => demoAmount, SetDemo, Mathf.Max(0.05f, demoAmount - 0.25f), 0.25f)
                    .SetEase(Ease.OutQuad).SetUpdate(true);
                demoFill.rectTransform.parent.DOKill(true);
                ((RectTransform)demoFill.rectTransform.parent).DOShakeAnchorPos(0.3f, 8f, 20, 90f).SetUpdate(true);
                CheckDone(hits >= 2);
                break;
            case Demo.Coin:
                demoTween?.Kill();
                demoTween = DOTween.To(() => demoAmount, SetDemo, Mathf.Min(1f, demoAmount + 0.34f), 0.35f)
                    .SetEase(Ease.OutCubic).SetUpdate(true);
                CheckDone(demoAmount + 0.34f >= 0.6f);
                break;
        }
    }

    void SetDemo(float v)
    {
        demoAmount = Mathf.Clamp01(v);
        demoFill.fillAmount = demoAmount;
        UpdateDemoValue();
    }

    void UpdateDemoValue() => demoValue.text = Mathf.RoundToInt(demoAmount * 100f) + "%";

    void CheckDone(bool condition)
    {
        if (!condition || demoCompleted) return;
        demoCompleted = true;
        demoDone.text = "Well done!";
        demoDone.rectTransform.DOKill(true);
        demoDone.DOKill();
        demoDone.alpha = 0f;
        demoDone.DOFade(1f, 0.25f).SetUpdate(true);
        demoDone.rectTransform.localScale = Vector3.one * 0.7f;
        demoDone.rectTransform.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetUpdate(true);

        Color original = demoFill.color;
        demoFill.DOColor(UIPalette.GoldBright, 0.15f).SetUpdate(true)
            .OnComplete(() => demoFill.DOColor(original, 0.4f).SetUpdate(true));
    }
}
