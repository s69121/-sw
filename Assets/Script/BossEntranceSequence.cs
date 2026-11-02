using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Owns a short, scoped pause. All UI timing uses real time so the sequence can finish at timeScale 0.
public class BossEntranceSequence : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }
    private bool ownsPause;
    private float previousTimeScale;
    private GameObject overlay;
    private static BossEntranceSequence pauseOwner;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsPlaying = false;
        pauseOwner = null;
    }

    public bool Prepare()
    {
        if (ownsPause) return true;
        if (IsPlaying) return false;
        previousTimeScale = Time.timeScale;
        ownsPause = true;
        pauseOwner = this;
        IsPlaying = true;
        Time.timeScale = 0f;
        return true;
    }

    public IEnumerator Play(Enemy boss, MidBossEffects settings)
    {
        if (boss == null || settings == null) { Cancel(); yield break; }
        if (!Prepare()) yield break;
        try
        {
            overlay = new GameObject("Mid Boss Entrance", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            Image shade = Image("Shade", overlay.transform, new Vector2(1280, 720), Vector2.zero, new Color(0.015f, 0.01f, 0.025f, 0.78f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            RectTransform safeArea = BossPresentationSafeArea.Create(overlay.transform);
            Image panel = Image("Boss Card", safeArea, new Vector2(1160, 390), Vector2.zero, new Color(0.035f, 0.025f, 0.045f, 0.96f));
            Color accent = settings.effectColor;
            Image("Upper Rule", panel.transform, new Vector2(1160, 4), new Vector2(0, 193), accent);
            Image("Lower Rule", panel.transform, new Vector2(1160, 4), new Vector2(0, -193), accent);
            Image portrait = Image("Boss Portrait", panel.transform, new Vector2(390, 360), new Vector2(-330, 0), Color.white);
            portrait.sprite = boss.PresentationSprite;
            portrait.preserveAspect = true;
            portrait.enabled = portrait.sprite != null;
            Label(boss.IsFinalBoss ? "최종 보스 등장" : "중간 보스 등장", panel.transform, new Vector2(650, 42), new Vector2(180, 110), 25, accent);
            Label(string.IsNullOrWhiteSpace(settings.entranceTitle) ? boss.DisplayName : settings.entranceTitle, panel.transform, new Vector2(700, 105), new Vector2(180, 30), 61, new Color(1f, 0.91f, 0.7f));
            Label(settings.entranceSubtitle, panel.transform, new Vector2(700, 65), new Vector2(180, -60), 23, Color.white);
            Label("잠시 후 전투가 재개됩니다", panel.transform, new Vector2(700, 40), new Vector2(180, -132), 17, new Color(0.7f, 0.7f, 0.74f));
            Image progress = Image("Entrance Countdown", panel.transform, new Vector2(616, 3), new Vector2(-128, -162), accent);
            progress.rectTransform.pivot = new Vector2(0f, 0.5f);
            CanvasGroup group = overlay.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            group.alpha = 0f;
            float elapsed = 0f;
            float duration = Mathf.Max(0.3f, settings.entranceDuration);
            float transition = Mathf.Min(0.45f, duration * 0.25f);
            while (ownsPause && elapsed < duration && boss != null)
            {
                float fit = Mathf.Min(1f, Mathf.Max(0.1f, (safeArea.rect.width - 40f) / 1160f),
                    Mathf.Max(0.1f, (safeArea.rect.height - 40f) / 390f));
                panel.rectTransform.localScale = Vector3.one * fit;
                float fade = Mathf.Min(elapsed / transition, (duration - elapsed) / transition);
                group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fade));
                float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / (transition * 1.5f)));
                panel.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(90f, 0f, settle), 0f);
                portrait.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, settle);
                progress.rectTransform.sizeDelta = new Vector2(616f * Mathf.Clamp01(1f - elapsed / duration), 3f);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        finally { Cancel(); }
    }

    private Image Image(string name, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void Label(string text, Transform parent, Vector2 size, Vector2 position, int fontSize, Color color)
    {
        RectTransform rect = new GameObject(text, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        KoreanUIFont.Apply(label);
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.enableAutoSizing = true;
        label.fontSizeMin = 15;
        label.fontSizeMax = fontSize;
        label.raycastTarget = false;
    }

    public void Cancel()
    {
        if (overlay != null) Destroy(overlay);
        overlay = null;
        if (!ownsPause) return;
        ownsPause = false;
        // A cancelled older sequence must not release another sequence's pause.
        if (pauseOwner == this)
        {
            Time.timeScale = previousTimeScale;
            pauseOwner = null;
            IsPlaying = false;
        }
    }

    private void OnDisable() { Cancel(); }
    private void OnDestroy() { Cancel(); }
}
