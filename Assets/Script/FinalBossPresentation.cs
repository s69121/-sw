using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 최종 보스 체력바와 게임 클리어 화면을 표시함.
public class FinalBossPresentation : MonoBehaviour
{
    // 표시 UI와 보스 체력바 상태를 보관함.
    private GameObject overlay;
    private Enemy boss;
    private Image healthFill;
    private Image damageFill;
    private readonly HealthDamageTrail damageTrail = new HealthDamageTrail();
    private TMP_Text healthLabel;

    // 화면 요소용 RectTransform을 생성함.
    private RectTransform Element(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 position)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    // 기존 표시를 지우고 화면 캔버스를 생성함.
    private void CreateCanvas(string name)
    {
        if (overlay != null) Destroy(overlay);
        overlay = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    // 지정한 색과 크기의 이미지를 생성함.
    private Image Panel(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 position, Color color)
    {
        Image image = Element(name, parent, anchor, size, position).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // 한국어 글꼴을 적용한 중앙 정렬 텍스트를 생성함.
    private TMP_Text Label(string text, Transform parent, Vector2 size, Vector2 position, int fontSize)
    {
        TMP_Text label = Element(text, parent, new Vector2(0.5f, 0.5f), size, position)
            .gameObject.AddComponent<TextMeshProUGUI>();
        KoreanUIFont.Apply(label);
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.96f, 0.85f, 0.58f);
        label.raycastTarget = false;
        return label;
    }

    // 최종 보스 이름과 체력바를 표시함.
    public void ShowBoss(Enemy target)
    {
        boss = target;
        CreateCanvas("Demon King Health");
        Image frame = Panel("Boss Frame", overlay.transform, new Vector2(0.5f, 1f),
            new Vector2(850f, 96f), new Vector2(0f, -72f), new Color(0.04f, 0.02f, 0.03f, 0.9f));
        Label("마왕", frame.transform, new Vector2(780f, 32f), new Vector2(0f, 26f), 25);
        Image border = Panel("Gold Border", frame.transform, new Vector2(0.5f, 0.5f),
            new Vector2(800f, 26f), new Vector2(0f, -7f), new Color(0.6f, 0.44f, 0.22f));
        Image track = Panel("Health Track", border.transform, new Vector2(0.5f, 0.5f),
            new Vector2(792f, 18f), Vector2.zero, new Color(0.13f, 0.03f, 0.04f));
        damageFill = Panel("Damage Trail", track.transform, new Vector2(0.5f, 0.5f),
            new Vector2(792f, 18f), Vector2.zero, Color.yellow);
        damageFill.rectTransform.anchorMin = damageFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        damageFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        healthFill = Panel("Health", track.transform, new Vector2(0.5f, 0.5f),
            new Vector2(792f, 18f), Vector2.zero, new Color(0.72f, 0.08f, 0.12f));
        healthFill.rectTransform.anchorMin = healthFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        healthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        healthLabel = Label("", frame.transform, new Vector2(790f, 25f), new Vector2(0f, -32f), 17);
        damageTrail.Reset(boss.maxHealth > 0f ? boss.health / boss.maxHealth : 0f);
        Update();
    }

    // 보스 체력과 피해 흔적을 매 프레임 갱신함.
    private void Update()
    {
        if (boss == null) return;
        float ratio = Mathf.Clamp01(boss.health / boss.maxHealth);
        damageTrail.Set(ratio);
        if (!BossEntranceSequence.IsPlaying) damageTrail.Step(Time.deltaTime, boss.damageTrailHold, boss.damageTrailDuration);
        healthFill.rectTransform.sizeDelta = new Vector2(792f * ratio, 18f);
        damageFill.rectTransform.sizeDelta = new Vector2(792f * damageTrail.Trail, 18f);
        healthLabel.text = boss.health + " / " + boss.maxHealth.ToString("0");
    }

    // 게임 클리어 화면을 표시함.
    public void ShowVictory()
    {
        boss = null;
        CreateCanvas("Game Clear");
        Image shade = Panel("Victory Shade", overlay.transform, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, new Color(0.025f, 0.015f, 0.03f, 0.86f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        Sprite title = Resources.Load<Sprite>("UI/GameClearTitle");
        Image art = Panel("Game Clear Title", overlay.transform, new Vector2(0.5f, 0.5f),
            new Vector2(1060f, 350f), new Vector2(0f, 48f), Color.white);
        art.sprite = title;
        art.preserveAspect = true;
        Label("마왕을 물리쳤습니다!", overlay.transform, new Vector2(1000f, 50f), new Vector2(0f, -140f), 30);
        Label("모든 웨이브를 클리어했습니다", overlay.transform, new Vector2(1000f, 40f), new Vector2(0f, -188f), 21);
        CanvasGroup group = overlay.AddComponent<CanvasGroup>();
        StartCoroutine(Reveal(group));
    }

    // 게임 오버 스프라이트와 안내 문구를 표시함.
    public void ShowGameOver()
    {
        boss = null;
        CreateCanvas("Game Over");
        Image shade = Panel("Game Over Shade", overlay.transform, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, new Color(0.025f, 0.015f, 0.03f, 0.86f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        Sprite title = Resources.Load<Sprite>("UI/GameOverTitle");
        Image art = Panel("Game Over Title", overlay.transform, new Vector2(0.5f, 0.5f),
            new Vector2(1060f, 350f), new Vector2(0f, 48f), Color.white);
        art.sprite = title;
        art.preserveAspect = true;
        CanvasGroup group = overlay.AddComponent<CanvasGroup>();
        StartCoroutine(Reveal(group));
    }

    // 클리어 화면을 서서히 나타냄.
    private IEnumerator Reveal(CanvasGroup group)
    {
        group.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < 0.9f)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.9f));
            yield return null;
        }
        group.alpha = 1f;
    }

    // 표시 UI가 남지 않도록 제거함.
    private void OnDestroy()
    {
        Destroy(overlay);
    }
}
