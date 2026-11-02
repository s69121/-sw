using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A non-interactive status tag. It never creates or changes tower health.
public class TowerStunIndicator : MonoBehaviour
{
    private static RectTransform sharedCanvas;
    private TowerTargeting source;
    private SpriteRenderer body;
    private RectTransform panel;
    private CanvasGroup group;
    private Image remaining;
    private TMP_Text label;
    private int lastTenth = -1;

    public static TowerStunIndicator Create(TowerTargeting tower, SpriteRenderer renderer)
    {
        if (sharedCanvas == null)
        {
            GameObject root = new GameObject("Tower Status Indicators", typeof(RectTransform), typeof(Canvas));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25100;
            sharedCanvas = root.GetComponent<RectTransform>();
        }
        GameObject item = new GameObject("Tower Stunned", typeof(RectTransform), typeof(CanvasGroup));
        TowerStunIndicator indicator = item.AddComponent<TowerStunIndicator>();
        indicator.source = tower;
        indicator.body = renderer;
        indicator.panel = item.GetComponent<RectTransform>();
        indicator.panel.SetParent(sharedCanvas, false);
        indicator.panel.anchorMin = indicator.panel.anchorMax = indicator.panel.pivot = new Vector2(0.5f, 0.5f);
        indicator.panel.sizeDelta = new Vector2(68f, 25f);
        indicator.group = item.GetComponent<CanvasGroup>();
        indicator.group.alpha = 0f;
        indicator.group.blocksRaycasts = false;
        indicator.group.interactable = false;
        indicator.Box("Status Background", new Vector2(68f, 25f), Vector2.zero, new Color(0.025f, 0.055f, 0.04f, 0.92f));
        indicator.Box("Timer Track", new Vector2(60f, 3f), new Vector2(0f, -8f), new Color(0.16f, 0.25f, 0.17f));
        indicator.remaining = indicator.Box("Stun Remaining", new Vector2(60f, 3f), new Vector2(-30f, -8f), new Color(0.72f, 0.95f, 0.4f));
        indicator.remaining.rectTransform.pivot = new Vector2(0f, 0.5f);
        RectTransform text = new GameObject("Stun Label", typeof(RectTransform)).GetComponent<RectTransform>();
        text.SetParent(indicator.panel, false);
        text.sizeDelta = new Vector2(64f, 17f);
        text.anchoredPosition = new Vector2(0f, 3f);
        indicator.label = text.gameObject.AddComponent<TextMeshProUGUI>();
        KoreanUIFont.Apply(indicator.label);
        indicator.label.fontSize = 12f;
        indicator.label.alignment = TextAlignmentOptions.Center;
        indicator.label.color = new Color(0.84f, 1f, 0.6f);
        indicator.label.raycastTarget = false;
        return indicator;
    }

    private Image Box(string name, Vector2 size, Vector2 position, Color color)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(panel, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public void Hide() { if (group != null) group.alpha = 0f; }

    private void LateUpdate()
    {
        if (source == null) { Destroy(gameObject); return; }
        if (!source.showStunIndicator || !source.IsStunned || !source.CanReceiveGaze) { Hide(); return; }
        Camera camera = Camera.main;
        if (camera == null) { Hide(); return; }
        Vector3 anchor = body != null ? new Vector3(body.bounds.center.x, body.bounds.max.y, body.bounds.center.z) : source.transform.position;
        Vector3 point = camera.WorldToScreenPoint(anchor);
        Rect view = camera.pixelRect;
        if (point.z <= 0f || point.x < view.xMin || point.x > view.xMax || point.y < view.yMin || point.y > view.yMax)
        { Hide(); return; }
        point.y += 19f;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(sharedCanvas, point, null, out Vector2 local))
            panel.localPosition = new Vector3(Mathf.Round(local.x), Mathf.Round(local.y), 0f);
        group.alpha = 1f;
        remaining.rectTransform.sizeDelta = new Vector2(60f * source.StunFraction, 3f);
        int tenth = Mathf.CeilToInt(source.StunRemaining * 10f);
        if (lastTenth != tenth)
        {
            lastTenth = tenth;
            label.text = "기절 " + (tenth * 0.1f).ToString("0.0");
        }
    }
}
