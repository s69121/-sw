using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Scene-owned UI. Victory does not change the global time scale.
public class FinalBossPresentation : MonoBehaviour
{
    private GameObject overlay;
    private Enemy boss;
    private Image healthFill;
    private Image damageFill;
    private readonly HealthDamageTrail damageTrail = new HealthDamageTrail();
    private TMP_Text healthLabel;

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

    private Image Panel(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 position, Color color)
    {
        Image image = Element(name, parent, anchor, size, position).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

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

    public void ShowBoss(Enemy target)
    {
        boss = target;
        CreateCanvas("Demon King Health");
        Image frame = Panel("Boss Frame", overlay.transform, new Vector2(0.5f, 1f),
            new Vector2(850f, 96f), new Vector2(0f, -72f), new Color(0.04f, 0.02f, 0.03f, 0.9f));
        Label("최종 보스 · 마왕", frame.transform, new Vector2(780f, 32f), new Vector2(0f, 26f), 25);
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

    private void Update()
    {
        if (boss == null || healthFill == null) return;
        float ratio = boss.maxHealth > 0f ? Mathf.Clamp01(boss.health / boss.maxHealth) : 0f;
        damageTrail.Set(ratio);
        if (!BossEntranceSequence.IsPlaying) damageTrail.Step(Time.deltaTime, boss.damageTrailHold, boss.damageTrailDuration);
        healthFill.rectTransform.sizeDelta = new Vector2(792f * ratio, 18f);
        damageFill.rectTransform.sizeDelta = new Vector2(792f * damageTrail.Trail, 18f);
        healthLabel.text = boss.health + " / " + boss.maxHealth.ToString("0");
    }

    public void ShowVictory(bool showScreen)
    {
        boss = null;
        if (!showScreen)
        {
            if (overlay != null) Destroy(overlay);
            return;
        }
        CreateCanvas("Game Clear");
        Image shade = Panel("Victory Shade", overlay.transform, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero, new Color(0.025f, 0.015f, 0.03f, 0.86f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        Sprite title = Resources.Load<Sprite>("UI/GameClearTitle");
        if (title != null)
        {
            Image art = Panel("Game Clear Title", overlay.transform, new Vector2(0.5f, 0.5f),
                new Vector2(1060f, 350f), new Vector2(0f, 48f), Color.white);
            art.sprite = title;
            art.preserveAspect = true;
        }
        else Label("GAME CLEAR", overlay.transform, new Vector2(1000f, 200f), new Vector2(0f, 48f), 88);
        Label("마왕을 물리쳤습니다!", overlay.transform, new Vector2(1000f, 50f), new Vector2(0f, -140f), 30);
        Label("모든 웨이브를 클리어했습니다", overlay.transform, new Vector2(1000f, 40f), new Vector2(0f, -188f), 21);
        CanvasGroup group = overlay.AddComponent<CanvasGroup>();
        StartCoroutine(Reveal(group));
    }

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

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay);
    }
}
