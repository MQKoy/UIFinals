using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class HUDController : MonoBehaviour
{
    public Image healthFill;
    public Image healthGhost;
    public TMP_Text healthValue;

    public Image staminaFill;
    public TMP_Text staminaValue;

    public TMP_Text coinText;
    public RectTransform coinIcon;

    public TMP_Text objectiveTitle;
    public TMP_Text objectiveDetail;
    public Image objectiveFill;
    public TMP_Text objectiveCount;

    public TMP_Text clockText;
    public TMP_Text locationText;

    public CanvasGroup dialogueGroup;
    public TMP_Text dialogueSpeaker;
    public TMP_Text dialogueLine;

    public RectTransform toast;
    public CanvasGroup toastGroup;
    public TMP_Text toastText;

    public TMP_Text breadCountText;
    public RectTransform breadSlot;

    public CanvasGroup interactPrompt;
    public TMP_Text interactText;

    const float MaxHealth = 100f;
    const float MaxStamina = 100f;
    const int CoinGoal = 20;

    float health = MaxHealth;
    float stamina = MaxStamina;
    float staminaCooldown;
    int coins;
    int bread = 3;
    float clock = 6f * 60f + 45f;
    bool exhausted;

    Tween healthTween, ghostTween, staminaTween, objectiveTween;
    Tween typeTween;
    Sequence toastSeq;
    Vector2 toastHome;
    bool toastCached;
    bool running;

    public bool Running => running;


    void Awake()
    {
        CacheToast();
    }

    void CacheToast()
    {
        if (toastCached || toast == null) return;
        toastHome = toast.anchoredPosition;
        toastCached = true;
    }

    void OnDisable()
    {
        running = false;
        healthTween?.Kill();
        ghostTween?.Kill();
        staminaTween?.Kill();
        objectiveTween?.Kill();
        typeTween?.Kill();
        toastSeq?.Kill();
    }

    public void ResetState()
    {
        CacheToast();
        health = MaxHealth;
        stamina = MaxStamina;
        staminaCooldown = 0f;
        exhausted = false;
        coins = 0;
        bread = 3;
        clock = 6f * 60f + 45f;

        healthTween?.Kill(); ghostTween?.Kill(); staminaTween?.Kill(); objectiveTween?.Kill();
        typeTween?.Kill(); toastSeq?.Kill();

        healthFill.fillAmount = 1f;
        healthGhost.fillAmount = 1f;
        staminaFill.fillAmount = 1f;
        objectiveFill.fillAmount = 0f;

        toastGroup.alpha = 0f;
        toast.anchoredPosition = toastHome;
        dialogueGroup.alpha = 0f;
        interactPrompt.alpha = 1f;

        objectiveTitle.text = "Reach Rathgard";
        objectiveDetail.text = "Gather 20 groschen for the toll at the east gate.";
        locationText.text = "Sasau Woods";
        RefreshTexts();
    }

    public void Begin()
    {
        running = true;
        ShowDialogue("Hans Capon", "Mind the road, lad. Pick up whatever coin you find with [E] and keep your wits about you.");
        Notify("Objective updated: Reach Rathgard");
    }

    public void Halt() => running = false;
    public void Resume() => running = true;


    void Update()
    {
        if (!running) return;

        clock += Time.deltaTime * 4f;
        if (clock >= 24f * 60f) clock -= 24f * 60f;
        int h = (int)(clock / 60f), m = (int)(clock % 60f);
        clockText.text = $"{h:00}:{m:00}  {(h >= 6 && h < 20 ? "Day" : "Night")}";

        bool sprinting = InputCompat.Held(InputCompat.Act.Sprint) && !exhausted;
        if (sprinting)
        {
            stamina = Mathf.Max(0f, stamina - 28f * Time.deltaTime);
            staminaCooldown = 0.8f;
            if (stamina <= 0f)
            {
                exhausted = true;
                Notify("You are out of breath!");
            }
        }
        else
        {
            staminaCooldown -= Time.deltaTime;
            if (staminaCooldown <= 0f)
            {
                stamina = Mathf.Min(MaxStamina, stamina + 18f * Time.deltaTime);
                if (exhausted && stamina >= 30f) exhausted = false;
            }
        }
        staminaFill.fillAmount = stamina / MaxStamina;
        staminaFill.color = exhausted ? UIPalette.Oxblood : UIPalette.Moss;
        staminaValue.text = Mathf.CeilToInt(stamina).ToString();

        if (InputCompat.Pressed(InputCompat.Act.Hit)) TakeHit(18f);
        if (InputCompat.Pressed(InputCompat.Act.Interact)) PickUpCoins();
        if (InputCompat.Pressed(InputCompat.Act.Heal)) EatBread();
    }


    public void TakeHit(float amount)
    {
        health = Mathf.Max(0f, health - amount);
        AnimateHealth();

        if (healthFill.transform.parent is RectTransform bar)
        {
            bar.DOKill(true);
            bar.DOShakeAnchorPos(0.3f, 10f, 20, 90f).SetUpdate(true);
        }

        if (health <= 0f)
        {
            Notify("You collapse... and wake up in a haystack.");
            health = MaxHealth * 0.5f;
            DOVirtual.DelayedCall(0.8f, AnimateHealth).SetUpdate(true);
        }
    }

    public void PickUpCoins()
    {
        int gained = Random.Range(2, 5);
        coins += gained;
        coinText.text = coins.ToString();
        coinIcon.DOKill(true);
        coinIcon.DOPunchScale(Vector3.one * 0.35f, 0.35f, 8, 0.6f).SetUpdate(true);
        coinText.rectTransform.DOKill(true);
        coinText.rectTransform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6, 0.5f).SetUpdate(true);

        Notify($"+{gained} Groschen");
        UpdateObjective();

        if (coins >= CoinGoal)
        {
            objectiveTitle.text = "Toll gathered";
            objectiveDetail.text = "Walk to the east gate of Rathgard.";
            ShowDialogue("Gate Warden", "Twenty groschen, aye. In you go, and wipe your boots.");
        }
    }

    public void EatBread()
    {
        if (bread <= 0)
        {
            Notify("No bread left.");
            return;
        }
        bread--;
        health = Mathf.Min(MaxHealth, health + 30f);
        AnimateHealth();
        breadCountText.text = bread.ToString();
        breadSlot.DOKill(true);
        breadSlot.DOPunchScale(Vector3.one * 0.2f, 0.3f, 6, 0.5f).SetUpdate(true);
        Notify("You eat some bread. +30 Health");
    }


    void AnimateHealth()
    {
        float target = health / MaxHealth;
        healthTween?.Kill();
        ghostTween?.Kill();
        healthTween = healthFill.DOFillAmount(target, 0.25f).SetEase(Ease.OutQuad).SetUpdate(true);
        ghostTween = healthGhost.DOFillAmount(target, 0.5f).SetDelay(0.45f).SetEase(Ease.InOutQuad).SetUpdate(true);
        healthValue.text = Mathf.CeilToInt(health).ToString();
    }

    void UpdateObjective()
    {
        float target = Mathf.Clamp01(coins / (float)CoinGoal);
        objectiveTween?.Kill();
        objectiveTween = objectiveFill.DOFillAmount(target, 0.5f).SetEase(Ease.OutCubic).SetUpdate(true);
        objectiveCount.text = $"{Mathf.Min(coins, CoinGoal)} / {CoinGoal}";
    }

    void RefreshTexts()
    {
        healthValue.text = Mathf.CeilToInt(health).ToString();
        staminaValue.text = Mathf.CeilToInt(stamina).ToString();
        coinText.text = coins.ToString();
        breadCountText.text = bread.ToString();
        objectiveCount.text = $"0 / {CoinGoal}";
        clockText.text = "06:45  Day";
    }

    public void Notify(string message)
    {
        CacheToast();
        toastSeq?.Kill();
        toastText.text = message;
        toastGroup.alpha = 0f;
        toast.anchoredPosition = toastHome + Vector2.left * 120f;

        toastSeq = DOTween.Sequence().SetUpdate(true);
        toastSeq.Append(toast.DOAnchorPos(toastHome, 0.4f).SetEase(Ease.OutBack));
        toastSeq.Join(toastGroup.DOFade(1f, 0.3f));
        toastSeq.AppendInterval(2.2f);
        toastSeq.Append(toastGroup.DOFade(0f, 0.4f));
        toastSeq.Join(toast.DOAnchorPos(toastHome + Vector2.left * 60f, 0.4f).SetEase(Ease.InQuad));
    }

    public void ShowDialogue(string speaker, string line)
    {
        typeTween?.Kill();
        dialogueSpeaker.text = speaker;
        dialogueLine.text = line;
        dialogueLine.maxVisibleCharacters = 0;
        dialogueGroup.DOKill();
        dialogueGroup.alpha = 0f;
        dialogueGroup.DOFade(1f, 0.35f).SetUpdate(true);

        dialogueLine.ForceMeshUpdate();
        int total = dialogueLine.textInfo.characterCount;
        int shown = 0;
        typeTween = DOTween.To(() => shown, x =>
            {
                shown = x;
                dialogueLine.maxVisibleCharacters = x;
            }, total, total / 40f)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                dialogueGroup.DOFade(0f, 0.6f).SetDelay(4f).SetUpdate(true);
            });
    }
}
