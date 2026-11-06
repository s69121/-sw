using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 광산 버튼에 마우스를 올리면 현재 레벨 기준 재료별 등장 확률을 툴팁으로 표시 (TMC-007)
public class MineTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public CreateGear mine;
    [Tooltip("버튼 왼쪽 아래 모서리 기준 오프셋")]
    public Vector2 offset = new Vector2(-8f, 0f);

    // 모든 광산 버튼이 하나의 툴팁 패널을 공유
    private static RectTransform panel;
    private static Text text;
    private bool hovering;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (mine == null) return;
        hovering = true;
        mine.OnMineStateChanged += Refresh;
        Show();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Hide();
    }

    private void OnDisable()
    {
        Hide();
    }

    private void Hide()
    {
        if (!hovering) return;
        hovering = false;
        if (mine != null) mine.OnMineStateChanged -= Refresh;
        if (panel != null) panel.gameObject.SetActive(false);
    }

    private void Refresh()
    {
        if (hovering && text != null) text.text = mine.GetTooltipText();
    }

    private void Show()
    {
        if (!EnsurePanel()) return;

        text.text = mine.GetTooltipText();
        panel.gameObject.SetActive(true);
        panel.SetAsLastSibling();

        // 버튼 왼쪽 아래 모서리에 툴팁 오른쪽 아래를 맞춤 (버튼이 화면 오른쪽 아래에 있으므로 왼쪽 위로 펼쳐짐)
        Vector3[] corners = new Vector3[4];
        ((RectTransform)transform).GetWorldCorners(corners);
        float scale = panel.lossyScale.x;
        panel.position = corners[0] + new Vector3(offset.x * scale, offset.y * scale, 0f);
    }

    private bool EnsurePanel()
    {
        if (panel != null) return true;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return false;
        canvas = canvas.rootCanvas;

        GameObject go = new GameObject("MineTooltip", typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(canvas.transform, false);
        panel = (RectTransform)go.transform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(1f, 0f);

        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.85f);
        bg.raycastTarget = false; // 툴팁이 마우스 이벤트를 가로채지 않도록

        VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 8, 8);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = go.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        text = UIFactory.CreateText(panel, "Text", 14, TextAnchor.UpperLeft, Color.white);
        text.lineSpacing = 1.1f;

        go.SetActive(false);
        return true;
    }
}
