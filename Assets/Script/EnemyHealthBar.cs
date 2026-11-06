using UnityEngine;
using UnityEngine.UI;

// Camera-space bars follow the enemy's head.
public class EnemyHealthBar : MonoBehaviour
{
    private static RectTransform sharedCanvas;
    private Enemy source;
    private PlayerHealth playerSource;
    private Vector3 localAnchor;
    private RectTransform panel;
    private Image fill;
    private Image purple;
    private Image healing;
    private CanvasGroup group;
    private Vector2 size;
    private float padding;
    private float hold;
    private float duration;
    private float healStart;
    private float healWidth;
    private float healElapsed;
    private readonly HealthDamageTrail trail = new HealthDamageTrail();

    public static EnemyHealthBar Create(Enemy enemy, Vector3 anchor)
    {
        return Create(enemy, null, anchor, enemy.DisplayName,
            new Vector2(Mathf.Max(12f, enemy.healthBarScreenSize.x), Mathf.Max(3f, enemy.healthBarScreenSize.y)),
            Mathf.Max(0f, enemy.healthBarEdgePadding), enemy.damageTrailHold, enemy.damageTrailDuration,
            enemy.maxHealth > 0f ? enemy.health / enemy.maxHealth : 0f, new Color(0.9f, 0.06f, 0.1f));
    }

    public static EnemyHealthBar Create(PlayerHealth player, Vector3 anchor)
    {
        return Create(null, player, anchor, "Player", new Vector2(56f, 5f), 18f, 0.035f, 0.18f,
            player.CurrentHealth / player.MaxHealth, new Color(0.15f, 0.8f, 0.2f));
    }

    private static EnemyHealthBar Create(Enemy enemy, PlayerHealth player, Vector3 anchor, string label,
        Vector2 barSize, float edgePadding, float trailHold, float trailDuration, float healthRatio, Color healthColor)
    {
        if (sharedCanvas == null)
        {
            GameObject canvasObject = new GameObject("Enemy Health Bars", typeof(RectTransform), typeof(Canvas));
            sharedCanvas = canvasObject.GetComponent<RectTransform>();
        }
        Canvas canvas = sharedCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = canvas.worldCamera != null ? Mathf.Abs(canvas.worldCamera.transform.position.z) : 10f;
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "Monster";
        canvas.sortingOrder = 1000;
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
        // Do not flash at the canvas origin before the first positioning pass.
        bar.group.alpha = 0f;
        bar.group.blocksRaycasts = false;
        bar.Layer("Background", new Color(0.03f, 0.02f, 0.05f, 0.9f), bar.size + new Vector2(4f, 4f), false);
        bar.purple = bar.Layer("Damage Trail", Color.yellow, bar.size, true);
        bar.fill = bar.Layer("Health", healthColor, bar.size, true);
        bar.healing = bar.Layer("Healing", new Color(0.25f, 0.8f, 1f, 0f), bar.size, true);
        bar.trail.Reset(healthRatio);
        bar.Draw();
        return bar;
    }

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

    public void SetVisible(bool value) { group.alpha = value ? 1f : 0f; }

    private void Draw()
    {
        fill.rectTransform.sizeDelta = new Vector2(size.x * trail.Health, size.y);
        purple.rectTransform.sizeDelta = new Vector2(size.x * trail.Trail, size.y);
        healing.rectTransform.anchoredPosition = new Vector2(2f + size.x * healStart, 0f);
        healing.rectTransform.sizeDelta = new Vector2(size.x * healWidth, size.y);
        healing.color = new Color(0.25f, 0.8f, 1f, 0.85f * (1f - Mathf.Clamp01(healElapsed / 0.7f)));
    }

    private void LateUpdate()
    {
        // Keep a lethal hit visible just long enough to finish the purple segment.
        bool hasSource = source != null || playerSource != null;
        if (!hasSource && trail.Health > 0f) { Destroy(gameObject); return; }
        if (!BossEntranceSequence.IsPlaying)
            trail.Step(Time.deltaTime, hold, duration);
        if (healWidth > 0f) healElapsed += Time.deltaTime;
        Draw();
        if (!hasSource)
        {
            if (trail.Trail <= 0.001f) Destroy(gameObject);
            return;
        }
        Camera camera = Camera.main;
        if (camera == null) { group.alpha = 0f; return; }
        Transform target = source != null ? source.transform : playerSource.transform;
        Vector3 desired = camera.WorldToScreenPoint(target.TransformPoint(localAnchor));
        if (desired.z <= 0f) { group.alpha = 0f; return; }
        bool visible = source == null || source.HealthBarVisible;
        SetVisible(visible);
        Rect bounds = Intersect(camera.pixelRect, Screen.safeArea);
        // Generator width/height describe the road, not the visible map rectangle.
        // In TestScene the path starts at x=-13; clamping to cells [0,width] misplaced bars.
        if (bounds.width <= 0f || bounds.height <= 0f) bounds = camera.pixelRect;
        Vector2 inset = (size + new Vector2(4f, 4f)) * 0.5f + Vector2.one * padding;
        // Never pin horizontally: hide the bar until its enemy has entered the viewport.
        bool outsideHorizontalView = desired.x + inset.x < bounds.xMin || desired.x - inset.x > bounds.xMax;
        bool belowViewport = desired.y + inset.y < bounds.yMin;
        group.alpha = outsideHorizontalView || belowViewport || !visible ? 0f : 1f;
        float y = desired.y;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(sharedCanvas, new Vector2(desired.x, y), camera, out Vector2 position))
            panel.localPosition = new Vector3(position.x, position.y, 0f);
    }
    private static Rect Intersect(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
        Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
}
