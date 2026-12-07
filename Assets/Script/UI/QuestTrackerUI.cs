using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class QuestTrackerUI
{
    private const float DefaultWidth = 268f;
    private readonly float Width;   // 미니맵 너비에 맞춤 (못 읽으면 DefaultWidth)
    private const float Padding = 14f;

    // 웨이브 타이머·미니맵과 같은 주황색 홀로그램 테마 (어두운 갈색 바탕 + 얇은 테두리 + 모서리 꺾쇠)
    private static readonly Color QuestPanel = new Color(0.12f, 0.045f, 0.018f, 0.88f);
    private static readonly Color QuestFrame = new Color(1f, 0.38f, 0.08f, 0.62f);
    private static readonly Color QuestCorner = new Color(1f, 0.52f, 0.12f, 1f);
    private static readonly Color QuestTitle = new Color(1f, 0.62f, 0.2f);
    private static readonly Color BodyText = new Color(1f, 0.9f, 0.76f);
    private static readonly Color UrgentPanel = new Color(0.16f, 0.03f, 0.02f, 0.92f);
    private static readonly Color UrgentFrame = new Color(1f, 0.24f, 0.1f, 0.7f);
    private static readonly Color UrgentCorner = new Color(1f, 0.3f, 0.12f, 1f);
    private static readonly Color BountyFrame = new Color(1f, 0.7f, 0.2f, 0.55f);
    private static readonly Color BountyCorner = new Color(1f, 0.8f, 0.3f, 1f);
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
        // 미니맵과 왼쪽·오른쪽 끝이 딱 맞게 같은 너비 사용
        float mapWidth = minimapPanel.rect.width;
        Width = mapWidth >= 180f && mapWidth <= 420f ? mapWidth : DefaultWidth;

        var root = new GameObject("Quest Tracker", typeof(RectTransform), typeof(Image));
        panel = (RectTransform)root.transform;
        panel.SetParent(minimapPanel, false);
        panel.anchorMin = panel.anchorMax = new Vector2(1f, 0f);
        panel.pivot = Vector2.one;
        panel.anchoredPosition = new Vector2(0f, -12f);
        panel.sizeDelta = new Vector2(Width, 80f);

        var background = root.GetComponent<Image>();
        background.color = QuestPanel;
        background.raycastTarget = false;
        AddFrame(panel, QuestFrame, QuestCorner);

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

        // 종류는 제목 색으로 구분: 퀘스트 주황 / 긴급 빨강 / 현상금 금색
        heading = CreateText(panel, "Quest title", 21f, QuestTitle);
        heading.fontStyle = FontStyles.Bold;
        objectives = CreateText(panel, "Objectives", 19f, BodyText);
        objectives.richText = true;   // 보상 줄 색 (<color>)

        urgentPanel = CreateSubPanel("Urgent Quest", UrgentPanel, UrgentFrame, UrgentCorner);
        urgentHeading = CreateText(urgentPanel, "Urgent title", 20f, new Color(1f, 0.45f, 0.3f));
        urgentHeading.fontStyle = FontStyles.Bold;
        urgentObjectives = CreateText(urgentPanel, "Urgent objectives", 19f, new Color(1f, 0.93f, 0.88f));
        urgentObjectives.richText = true;
        urgentPanel.gameObject.SetActive(false);

        bountyPanel = CreateSubPanel("Bounty", QuestPanel, BountyFrame, BountyCorner);
        bountyHeading = CreateText(bountyPanel, "Bounty title", 20f, new Color(1f, 0.82f, 0.35f));
        bountyHeading.fontStyle = FontStyles.Bold;
        bountyObjectives = CreateText(bountyPanel, "Bounty objectives", 18f, BodyText);
        bountyObjectives.richText = true;   // 희귀 보상 '희귀' 글자 색 (<color>)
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

    private RectTransform CreateSubPanel(string name, Color background, Color frameColor, Color cornerColor)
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
        AddFrame(rect, frameColor, cornerColor);
        return rect;
    }

    // 웨이브 타이머와 같은 틀: 얇은 테두리 + 네 모서리 꺾쇠 (칸 크기가 바뀌어도 따라감)
    private static void AddFrame(RectTransform parent, Color frameColor, Color cornerColor)
    {
        const float edge = 1.5f, arm = 16f, thick = 3f;
        AddBar(parent, "Frame Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, edge), frameColor);
        AddBar(parent, "Frame Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, edge), frameColor);
        AddBar(parent, "Frame Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(edge, 0f), frameColor);
        AddBar(parent, "Frame Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(edge, 0f), frameColor);
        for (int cx = 0; cx <= 1; cx++)
            for (int cy = 0; cy <= 1; cy++)
            {
                var corner = new Vector2(cx, cy);
                AddBar(parent, "Corner", corner, corner, new Vector2(arm, thick), cornerColor);
                AddBar(parent, "Corner", corner, corner, new Vector2(thick, arm), cornerColor);
            }
    }

    private static void AddBar(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 size, Color color)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform rt = img.rectTransform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot = new Vector2(aMin.x == aMax.x ? aMin.x : 0.5f, aMin.y == aMax.y ? aMin.y : 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        img.color = color;
        img.raycastTarget = false;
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
        label.fontStyle = FontStyles.Bold;   // 웨이브 타이머 글자와 같게 굵게 (작은 글씨도 또렷하게)
        KoreanUIFont.Apply(label);
        return label;
    }

    // 보상 줄("보상: 톱니 2, 녹슨 부품 2" / "+ 톱니 2, …")에서 '재료 이름 + 개수'가 줄바꿈으로 갈라지지 않게
    // 한 항목을 <nobr>로 묶음. 줄바꿈은 쉼표 뒤에서만 일어남
    private static string KeepRewardItemsTogether(string text, bool richText)
    {
        if (!richText || string.IsNullOrEmpty(text) || text.IndexOf(", ", System.StringComparison.Ordinal) < 0) return text;
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string plain = System.Text.RegularExpressions.Regex.Replace(lines[i], "<[^>]*>", "").TrimStart();
            if (!plain.StartsWith("보상") && !plain.StartsWith("+ ")) continue;
            string[] items = lines[i].Split(new[] { ", " }, System.StringSplitOptions.None);
            for (int k = 0; k < items.Length; k++)
            {
                string item = items[k];
                int colon = k == 0 ? item.IndexOf(": ", System.StringComparison.Ordinal) : -1;
                string head = colon >= 0 ? item.Substring(0, colon + 2) : "";   // "보상: " 뒤에서는 줄바꿈 허용
                // 한글은 글자 사이에서도 줄바꿈되므로 공백만 바꿔서는 안 됨 → <nobr>로 항목 전체를 묶음 (richText 켜진 칸만 해당)
                items[k] = head + "<nobr>" + item.Substring(head.Length) + "</nobr>";
            }
            lines[i] = string.Join(", ", items);
        }
        return string.Join("\n", lines);
    }

    private float SetText(TextMeshProUGUI label, string text, float top)
    {
        float width = Width - 2f * Padding;
        text = KeepRewardItemsTogether(text, label.richText);
        label.text = text;
        float height = Mathf.Ceil(label.GetPreferredValues(text, width, 0f).y);
        label.rectTransform.anchoredPosition = new Vector2(Padding, -top);
        label.rectTransform.sizeDelta = new Vector2(width, height);
        return height;
    }
}
