using UnityEngine;
using UnityEngine.UI;

// 적과 플레이어의 화면 체력바를 생성하고 갱신함.
public class EnemyHealthBar : MonoBehaviour
{
    // 공유 캔버스와 대상별 체력 표시 상태를 보관함.
    private static RectTransform sharedCanvas;
    private Enemy source;
    private bool portalProgress;
    private PlayerHealth playerSource;
    private Vector3 localAnchor;
    private RectTransform panel;
    private RectTransform background;
    private Image fill;
    private Color normalFillColor;
    private Image purple;
    private Image healing;
    private Image stunTrack;
    private Image stunFill;
    private CanvasGroup group;
    private Vector2 size;
    private float padding;
    private float hold;
    private float duration;
    private float healStart;
    private float healWidth;
    private float healElapsed;
    private float stunDuration;
    private float stunRemaining;
    private float fadeDuration;
    private float fadeElapsed;
    private readonly HealthDamageTrail trail = new HealthDamageTrail();

    // 적 설정값으로 체력바를 생성함.
    public static EnemyHealthBar Create(Enemy enemy, Vector3 anchor)
    {
        return Create(enemy, null, anchor, enemy.DisplayName,
            new Vector2(Mathf.Max(12f, enemy.healthBarScreenSize.x), Mathf.Max(3f, enemy.healthBarScreenSize.y)),
            Mathf.Max(0f, enemy.healthBarEdgePadding), enemy.damageTrailHold, enemy.damageTrailDuration,
            enemy.maxHealth > 0f ? enemy.health / enemy.maxHealth : 0f, new Color(0.9f, 0.06f, 0.1f));
    }

    // 플레이어용 초록 체력바를 생성함.
    public static EnemyHealthBar Create(PlayerHealth player, Vector3 anchor)
    {
        return Create(null, player, anchor, "Player", new Vector2(56f, 5f), 18f, 0.035f, 0.18f,
            player.CurrentHealth / player.MaxHealth, new Color(0.15f, 0.8f, 0.2f));
    }

    // 공유 캔버스와 체력바 그래픽을 생성함.
    private static EnemyHealthBar Create(Enemy enemy, PlayerHealth player, Vector3 anchor, string label,
        Vector2 barSize, float edgePadding, float trailHold, float trailDuration, float healthRatio, Color healthColor)
    {
        if (sharedCanvas == null)
        {
            GameObject canvasObject = new GameObject("Enemy Health Bars", typeof(RectTransform), typeof(Canvas));
            sharedCanvas = canvasObject.GetComponent<RectTransform>();
        }
        Canvas canvas = sharedCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
        canvas.overrideSorting = true;
        // 체력 바 레이어 더 낮춤.
        canvas.sortingLayerName = "Default";
        canvas.sortingOrder = -2;
        GameObject item = new GameObject("Health - " + label, typeof(RectTransform), typeof(CanvasGroup));
        EnemyHealthBar bar = item.AddComponent<EnemyHealthBar>();
        bar.source = enemy;
        bar.playerSource = player;
        bar.localAnchor = anchor;
        bar.size = barSize;
        bar.padding = edgePadding;
        bar.hold = trailHold;
        bar.duration = trailDuration;
        bar.panel = item.GetComponent<RectTransform>();
        bar.panel.SetParent(sharedCanvas, false);
        bar.panel.anchorMin = bar.panel.anchorMax = new Vector2(0.5f, 0.5f);
        bar.panel.pivot = new Vector2(0.5f, 0.5f);
        bar.panel.localScale = Vector3.one;
        bar.panel.localRotation = Quaternion.identity;
        bar.panel.sizeDelta = bar.size + new Vector2(4f, 4f);
        bar.group = item.GetComponent<CanvasGroup>();
        // 첫 위치 계산 전 체력바를 숨김.
        bar.group.alpha = 0f;
        bar.group.blocksRaycasts = false;
        bar.background = bar.Layer("Background", new Color(0.03f, 0.02f, 0.05f, 0.9f), bar.panel.sizeDelta, false).rectTransform;
        bar.purple = bar.Layer("Damage Trail", Color.yellow, bar.size, true);
        bar.fill = bar.Layer("Health", healthColor, bar.size, true);
        bar.normalFillColor = healthColor;
        bar.healing = bar.Layer("Healing", new Color(0.25f, 0.8f, 1f, 0f), bar.size, true);
        if (player != null)
        {
            Vector2 stunSize = new Vector2(bar.size.x, 3f);
            float stunY = bar.size.y * 0.5f + 3.5f;
            bar.stunTrack = bar.Layer("Stun Track", new Color(0.02f, 0.08f, 0.12f, 0.9f), stunSize, true);
            bar.stunFill = bar.Layer("Stun", new Color(0.25f, 0.8f, 1f), stunSize, true);
            bar.stunTrack.rectTransform.anchoredPosition = new Vector2(2f, stunY);
            bar.stunFill.rectTransform.anchoredPosition = new Vector2(2f, stunY);
            bar.stunTrack.gameObject.SetActive(false);
            bar.stunFill.gameObject.SetActive(false);
        }
        bar.trail.Reset(healthRatio);
        bar.Draw();
        return bar;
    }

    // 체력바 한 겹을 생성함.
    private Image Layer(string name, Color color, Vector2 dimensions, bool left)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = new Vector2(left ? 0f : 0.5f, 0.5f);
        rect.pivot = new Vector2(left ? 0f : 0.5f, 0.5f);
        rect.anchoredPosition = left ? new Vector2(2f, 0f) : Vector2.zero;
        rect.sizeDelta = dimensions;
        Image image = rect.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public void BeginPortalProgress(Vector3 anchor)
    {
        portalProgress = true;
        localAnchor = anchor;
        trail.Reset(0f);
        healWidth = 0f;
        fill.color = new Color(0.12f, 0.72f, 1f);
        size = new Vector2(88f, 7f);
        panel.sizeDelta = size + new Vector2(4f, 4f);
        background.sizeDelta = panel.sizeDelta;
        Draw();
    }

    // 체력 변화와 회복 표시를 갱신함.
    public void SetHealth(float ratio)
    {
        float previous = trail.Health;
        trail.Set(ratio);
        if (ratio > previous)
        {
            healStart = previous;
            healWidth = ratio - previous;
            healElapsed = 0f;
        }
        else
        {
            healWidth = 0f;
        }
        Draw();
    }

    // 체력바를 표시하거나 숨김.
    public void SetVisible(bool value) { group.alpha = value ? 1f : 0f; }

    public void FadeOut(float seconds)
    {
        fadeDuration = seconds;
        fadeElapsed = 0f;
    }

    // 남은 기절 시간을 체력바 위에 표시함.
    public void ShowStun(float seconds)
    {
        stunDuration = stunRemaining = seconds;
        stunTrack.gameObject.SetActive(true);
        stunFill.gameObject.SetActive(true);
    }

    // 체력·피해 흔적·회복 표시를 그림.
    private void Draw()
    {
        fill.rectTransform.sizeDelta = new Vector2(size.x * trail.Health, size.y);
        purple.rectTransform.sizeDelta = new Vector2(size.x * trail.Trail, size.y);
        healing.rectTransform.anchoredPosition = new Vector2(2f + size.x * healStart, 0f);
        healing.rectTransform.sizeDelta = new Vector2(size.x * healWidth, size.y);
        healing.color = new Color(0.25f, 0.8f, 1f, 0.85f * (1f - Mathf.Clamp01(healElapsed / 0.7f)));
    }

    // 대상을 따라가며 화면 밖 체력바를 숨김.
    private void LateUpdate()
    {
        // 사망 뒤 피해 흔적이 끝날 때까지 체력바를 유지함.
        bool hasSource = source != null || playerSource != null;
        if (!hasSource && trail.Health > 0f) { Destroy(gameObject); return; }
        if (!BossEntranceSequence.IsPlaying)
            trail.Step(Time.deltaTime, hold, duration);
        if (healWidth > 0f) healElapsed += Time.deltaTime;
        if (stunRemaining > 0f)
        {
            stunRemaining = Mathf.Max(0f, stunRemaining - Time.deltaTime);
            stunFill.rectTransform.sizeDelta = new Vector2(size.x * stunRemaining / stunDuration, 3f);
            if (stunRemaining == 0f)
            {
                stunTrack.gameObject.SetActive(false);
                stunFill.gameObject.SetActive(false);
            }
        }
        Draw();
        if (playerSource != null)
            fill.color = playerSource.IsInvulnerable ? playerSource.InvulnerabilityBarColor : normalFillColor;
        if (!hasSource)
        {
            if (trail.Trail <= 0.001f) Destroy(gameObject);
            return;
        }
        Camera camera = Camera.main;
        Transform target = source != null ? source.transform : playerSource.transform;
        Vector3 desired = camera.WorldToScreenPoint(target.TransformPoint(localAnchor));
        if (desired.z <= 0f) { group.alpha = 0f; return; }
        bool visible = portalProgress || source == null || source.HealthBarVisible;
        Rect bounds = Intersect(camera.pixelRect, Screen.safeArea);
        Vector2 inset = (size + new Vector2(4f, 4f)) * 0.5f + Vector2.one * padding;
        bool outsideHorizontalView = desired.x + inset.x < bounds.xMin || desired.x - inset.x > bounds.xMax;
        bool belowViewport = desired.y + inset.y < bounds.yMin;
        float alpha = outsideHorizontalView || belowViewport || !visible ? 0f : 1f;
        if (fadeDuration > 0f)
        {
            fadeElapsed += Time.deltaTime;
            alpha *= 1f - Mathf.Clamp01(fadeElapsed / fadeDuration);
            if (fadeElapsed >= fadeDuration) { Destroy(gameObject); return; }
        }
        group.alpha = alpha;
        float y = desired.y;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(sharedCanvas, new Vector2(desired.x, y), null, out Vector2 position);
        panel.localPosition = new Vector3(position.x, position.y, 0f);
    }
    // 카메라 영역과 안전 영역이 겹치는 부분을 구함.
    private static Rect Intersect(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
        Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
}
