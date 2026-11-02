using UnityEngine;

// Keeps boss cards inside the usable screen without shrinking their full-screen backdrop.
public class BossPresentationSafeArea : MonoBehaviour
{
    private RectTransform rect;
    private Rect lastSafeArea;
    private Vector2Int lastScreen;

    public static RectTransform Create(Transform parent)
    {
        RectTransform area = new GameObject("Safe Presentation Area", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(parent, false);
        area.gameObject.AddComponent<BossPresentationSafeArea>().Refresh();
        return area;
    }

    private void LateUpdate()
    {
        if (lastSafeArea != Screen.safeArea || lastScreen.x != Screen.width || lastScreen.y != Screen.height) Refresh();
    }

    private void Refresh()
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        lastScreen = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
        lastSafeArea = Screen.safeArea;
        Rect safe = lastSafeArea.width > 0f && lastSafeArea.height > 0f ? lastSafeArea : new Rect(0f, 0f, lastScreen.x, lastScreen.y);
        rect.anchorMin = new Vector2(safe.xMin / lastScreen.x, safe.yMin / lastScreen.y);
        rect.anchorMax = new Vector2(safe.xMax / lastScreen.x, safe.yMax / lastScreen.y);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
