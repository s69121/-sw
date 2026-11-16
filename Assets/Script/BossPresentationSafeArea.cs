using UnityEngine;

// 보스 표시 UI를 화면 안전 영역 안에 배치함.
public class BossPresentationSafeArea : MonoBehaviour
{
    private Rect lastSafeArea;
    private Vector2Int lastScreen;

    // 부모 안에 안전 영역용 RectTransform을 생성함.
    public static RectTransform Create(Transform parent)
    {
        RectTransform area = new GameObject("Safe Presentation Area", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(parent, false);
        area.gameObject.AddComponent<BossPresentationSafeArea>().Refresh();
        return area;
    }

    // 화면 크기나 안전 영역이 달라지면 위치를 다시 계산함.
    private void LateUpdate()
    {
        if (lastSafeArea != Screen.safeArea || lastScreen.x != Screen.width || lastScreen.y != Screen.height) Refresh();
    }

    // 안전 영역을 정규화해 앵커에 반영함.
    private void Refresh()
    {
        RectTransform rect = GetComponent<RectTransform>();
        lastScreen = new Vector2Int(Screen.width, Screen.height);
        lastSafeArea = Screen.safeArea;
        Vector2 screenSize = new Vector2(lastScreen.x, lastScreen.y);
        rect.anchorMin = lastSafeArea.min / screenSize;
        rect.anchorMax = lastSafeArea.max / screenSize;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
