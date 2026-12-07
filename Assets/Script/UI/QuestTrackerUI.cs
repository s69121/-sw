using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class QuestTrackerUI
{
    private const float Width = 268f;
    private const float Padding = 14f;
    private const float ArrowDistance = 76f;
    private const float ArrowScreenPadding = 24f;
    private readonly RectTransform panel;
    private readonly RectTransform canvasRect;
    private readonly RectTransform locationArrow;
    private readonly TextMeshProUGUI heading;
    private readonly TextMeshProUGUI objectives;

    // 보스 웨이브에만 퀘스트창 바로 아래에 뜨는 긴급 퀘스트 칸
    private readonly RectTransform urgentPanel;
    private readonly TextMeshProUGUI urgentHeading;
    private readonly TextMeshProUGUI urgentObjectives;

    // 현상금 칸 (항상 표시, 긴급 퀘스트 칸이 있으면 그 아래)
    private readonly RectTransform bountyPanel;
    private readonly TextMeshProUGUI bountyHeading;
    private readonly TextMeshProUGUI bountyObjectives;
    private const float PanelGap = 8f;

    // 새 퀘스트가 뜰 때 퀘스트창을 잠깐 번쩍이게 하는 효과 (눈에 띄게)
    private const float FlashDuration = 1.6f;
    private readonly Image flashOverlay;
    private readonly Outline flashOutline;
    private float flashTime = -1f;
    private Color flashColor;

    public bool Exists => panel != null;
    public RectTransform Panel => panel;   // TutorialHighlight가 첫 퀘스트 때 퀘스트창을 짚을 때 사용

    public void Flash(Color color)
    {
        flashColor = color;
        flashTime = 0f;
    }

    // QuestManager.LateUpdate에서 매 프레임 호출 (일시정지 중에도 움직이도록 unscaled 시간 사용)
    public void Tick(float unscaledDeltaTime)
    {
        if (panel == null || flashTime < 0f) return;
        flashTime += unscaledDeltaTime;
        float t = Mathf.Clamp01(flashTime / FlashDuration);
        // 3번 깜빡이며 점점 사라짐
        float blink = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * (1f - t);
        flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0.35f * blink);
        flashOutline.effectColor = new Color(flashColor.r, flashColor.g, flashColor.b, blink);
        // 처음에 살짝 커졌다가 원래 크기로
        float pop = 1f + 0.06f * Mathf.Clamp01(1f - flashTime / 0.25f);
        panel.localScale = new Vector3(pop, pop, 1f);
        if (t >= 1f)
        {
            flashTime = -1f;
            flashOverlay.color = Color.clear;
            flashOutline.effectColor = Color.clear;
            panel.localScale = Vector3.one;
        }
    }

    public QuestTrackerUI(RectTransform minimapPanel)
    {
        var root = new GameObject("Quest Tracker", typeof(RectTransform), typeof(Image));
        panel = (RectTransform)root.transform;
        panel.SetParent(minimapPanel, false);
        panel.anchorMin = panel.anchorMax = new Vector2(1f, 0f);
        panel.pivot = Vector2.one;
        panel.anchoredPosition = new Vector2(0f, -12f);
        panel.sizeDelta = new Vector2(Width, 80f);

        var background = root.GetComponent<Image>();
        background.color = new Color(0.02f, 0.06f, 0.14f, 0.9f);
        background.raycastTarget = false;

        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        accent.rectTransform.SetParent(panel, false);
        accent.rectTransform.anchorMin = new Vector2(0f, 1f);
        accent.rectTransform.anchorMax = Vector2.one;
        accent.rectTransform.pivot = new Vector2(0.5f, 1f);
        accent.rectTransform.anchoredPosition = Vector2.zero;
        accent.rectTransform.sizeDelta = new Vector2(0f, 2f);
        accent.color = new Color(0.3f, 0.9f, 1f, 0.8f);
        accent.raycastTarget = false;

        // 번쩍임 효과: 테두리(Outline) + 반투명 덮개. 평소에는 투명
        flashOutline = root.AddComponent<Outline>();
        flashOutline.effectDistance = new Vector2(3f, -3f);
        flashOutline.effectColor = Color.clear;
        flashOverlay = new GameObject("Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        flashOverlay.rectTransform.SetParent(panel, false);
        flashOverlay.rectTransform.anchorMin = Vector2.zero;
        flashOverlay.rectTransform.anchorMax = Vector2.one;
        flashOverlay.rectTransform.offsetMin = flashOverlay.rectTransform.offsetMax = Vector2.zero;
        flashOverlay.color = Color.clear;
        flashOverlay.raycastTarget = false;

        heading =CreateText(panel, "Quest title", 21f, new Color(0.56f, 0.93f, 1f));
        objectives = CreateText(panel, "Objectives", 18f, new Color(0.9f, 0.94f, 1f));
        objectives.richText = true;   // 보상 줄 색 (<color>)

        var urgentRoot = new GameObject("Urgent Quest", typeof(RectTransform), typeof(Image));
        urgentPanel = (RectTransform)urgentRoot.transform;
        urgentPanel.SetParent(panel, false);
        urgentPanel.anchorMin = urgentPanel.anchorMax = Vector2.zero;
        urgentPanel.pivot = new Vector2(0f, 1f);
        urgentPanel.anchoredPosition = new Vector2(0f, -8f);
        urgentPanel.sizeDelta = new Vector2(Width, 70f);
        var urgentBackground = urgentRoot.GetComponent<Image>();
        urgentBackground.color = new Color(0.18f, 0.03f, 0.02f, 0.92f);
        urgentBackground.raycastTarget = false;
        var urgentAccent = new GameObject("Accent", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        urgentAccent.rectTransform.SetParent(urgentPanel, false);
        urgentAccent.rectTransform.anchorMin = new Vector2(0f, 1f);
        urgentAccent.rectTransform.anchorMax = Vector2.one;
        urgentAccent.rectTransform.pivot = new Vector2(0.5f, 1f);
        urgentAccent.rectTransform.anchoredPosition = Vector2.zero;
        urgentAccent.rectTransform.sizeDelta = new Vector2(0f, 2f);
        urgentAccent.color = new Color(1f, 0.35f, 0.2f, 0.9f);
        urgentAccent.raycastTarget = false;
        urgentHeading = CreateText(urgentPanel, "Urgent title", 20f, new Color(1f, 0.55f, 0.35f));
        urgentObjectives = CreateText(urgentPanel, "Urgent objectives", 18f, new Color(1f, 0.93f, 0.88f));
        urgentRoot.SetActive(false);

        bountyPanel = CreateSubPanel("Bounty", new Color(0.12f, 0.10f, 0.02f, 0.9f), new Color(1f, 0.8f, 0.25f, 0.9f));
        bountyHeading = CreateText(bountyPanel, "Bounty title", 19f, new Color(1f, 0.82f, 0.35f));
        bountyObjectives = CreateText(bountyPanel, "Bounty objectives", 17f, new Color(1f, 0.96f, 0.86f));
        bountyPanel.gameObject.SetActive(false);

        canvasRect = (RectTransform)minimapPanel.parent;
        locationArrow = (RectTransform)new GameObject("Quest Direction Arrow", typeof(RectTransform)).transform;
        locationArrow.SetParent(canvasRect, false);
        AddArrowStroke(7f, -45f);
        AddArrowStroke(-7f, 45f);
        locationArrow.gameObject.SetActive(false);
    }

    public void Show(string title, string description)
    {
        float headingHeight = SetText(heading, title, Padding);
        float objectivesTop = Padding + headingHeight + 6f;
        float objectivesHeight = SetText(objectives, description, objectivesTop);
        panel.sizeDelta = new Vector2(Width, objectivesTop + objectivesHeight + Padding);
    }

    // title이 null이면 긴급 퀘스트 칸을 숨김
    public void ShowUrgent(string title, string description)
    {
        if (urgentPanel == null) return;
        bool visible = title != null;
        if (urgentPanel.gameObject.activeSelf != visible) urgentPanel.gameObject.SetActive(visible);
        if (!visible) { LayoutBounty(); return; }
        float headingHeight = SetText(urgentHeading, title, Padding);
        float objectivesTop = Padding + headingHeight + 6f;
        float objectivesHeight = SetText(urgentObjectives, description, objectivesTop);
        urgentPanel.sizeDelta = new Vector2(Width, objectivesTop + objectivesHeight + Padding);
        LayoutBounty();
    }

    // title이 null이면 현상금 칸을 숨김
    public void ShowBounty(string title, string description)
    {
        if (bountyPanel == null) return;
        bool visible = title != null;
        if (bountyPanel.gameObject.activeSelf != visible) bountyPanel.gameObject.SetActive(visible);
        if (!visible) return;
        float headingHeight = SetText(bountyHeading, title, Padding);
        float objectivesTop = Padding + headingHeight + 6f;
        float objectivesHeight = SetText(bountyObjectives, description, objectivesTop);
        bountyPanel.sizeDelta = new Vector2(Width, objectivesTop + objectivesHeight + Padding);
        LayoutBounty();
    }

    // 긴급 퀘스트 칸이 보이면 그 아래, 아니면 퀘스트창 바로 아래
    private void LayoutBounty()
    {
        if (bountyPanel == null) return;
        float y = -PanelGap;
        if (urgentPanel != null && urgentPanel.gameObject.activeSelf) y -= urgentPanel.sizeDelta.y + PanelGap;
        bountyPanel.anchoredPosition = new Vector2(0f, y);
    }

    private RectTransform CreateSubPanel(string name, Color background, Color accentColor)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)root.transform;
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(0f, -PanelGap);
        rect.sizeDelta = new Vector2(Width, 60f);
        var bg = root.GetComponent<Image>();
        bg.color = background;
        bg.raycastTarget = false;
        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        accent.rectTransform.SetParent(rect, false);
        accent.rectTransform.anchorMin = new Vector2(0f, 1f);
        accent.rectTransform.anchorMax = Vector2.one;
        accent.rectTransform.pivot = new Vector2(0.5f, 1f);
        accent.rectTransform.anchoredPosition = Vector2.zero;
        accent.rectTransform.sizeDelta = new Vector2(0f, 2f);
        accent.color = accentColor;
        accent.raycastTarget = false;
        return rect;
    }

    public void SetVisible(bool visible)
    {
        if (panel != null) panel.gameObject.SetActive(visible);
        if (!visible && locationArrow != null) locationArrow.gameObject.SetActive(false);
    }

    public void Destroy()
    {
        if (panel != null) Object.Destroy(panel.gameObject);
        if (locationArrow != null) Object.Destroy(locationArrow.gameObject);
    }

    public void UpdateLocationArrow(Transform player, Transform target)
    {
        Camera camera = player != null && target != null ? Camera.main : null;
        if (camera == null)
        {
            locationArrow.gameObject.SetActive(false);
            return;
        }

        Vector3 playerScreen = camera.WorldToScreenPoint(player.position);
        Vector3 targetPosition = target.position;
        targetPosition.z = player.position.z;
        Vector3 targetScreen = camera.WorldToScreenPoint(targetPosition);
        Vector2 direction = (Vector2)(targetScreen - playerScreen);
        if (playerScreen.z <= 0f || direction.sqrMagnitude < 0.01f ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, playerScreen, null, out Vector2 playerLocal))
        {
            locationArrow.gameObject.SetActive(false);
            return;
        }

        Vector2 position = playerLocal + direction.normalized * ArrowDistance;
        Rect bounds = canvasRect.rect;
        position.x = Mathf.Clamp(position.x, bounds.xMin + ArrowScreenPadding, bounds.xMax - ArrowScreenPadding);
        position.y = Mathf.Clamp(position.y, bounds.yMin + ArrowScreenPadding, bounds.yMax - ArrowScreenPadding);
        locationArrow.localPosition = position;
        locationArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        locationArrow.gameObject.SetActive(true);
    }

    private void AddArrowStroke(float y, float angle)
    {
        var stroke = new GameObject("Arrow Stroke", typeof(RectTransform), typeof(Image), typeof(Outline));
        var image = stroke.GetComponent<Image>();
        image.rectTransform.SetParent(locationArrow, false);
        image.rectTransform.sizeDelta = new Vector2(23f, 5f);
        image.rectTransform.anchoredPosition = new Vector2(1f, y);
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        image.color = new Color(0.4f, 0.95f, 1f);
        image.raycastTarget = false;
        var outline = stroke.GetComponent<Outline>();
        outline.effectColor = new Color(0.02f, 0.06f, 0.14f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private static TextMeshProUGUI CreateText(RectTransform parent, string name, float size, Color color)
    {
        var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0f, 1f);
        label.rectTransform.pivot = new Vector2(0f, 1f);
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
        label.richText = false;
        KoreanUIFont.Apply(label);
        return label;
    }

    private static float SetText(TextMeshProUGUI label, string text, float top)
    {
        float width = Width - 2f * Padding;
        label.text = text;
        float height = Mathf.Ceil(label.GetPreferredValues(text, width, 0f).y);
        label.rectTransform.anchoredPosition = new Vector2(Padding, -top);
        label.rectTransform.sizeDelta = new Vector2(width, height);
        return height;
    }
}
