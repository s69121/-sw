using UnityEngine;

// 화면 아래 가운데 상자(TIP·자막)가 오른쪽 아래 빠른 제작 칸과 겹치지 않게 자리를 맞춤.
//   - 빠른 제작 칸이 안 보이거나 안 겹치면: 원래대로 가운데
//   - 겹치면: 먼저 왼쪽으로 비켜 섬 → 그래도 화면 왼쪽 끝에 닿으면 폭을 줄임
// 상자는 아래 가운데 기준(anchor x 0.5)이고, 캔버스 바로 아래에 있어야 함.
public static class QuickCraftSpace
{
    private const float Gap = 16f;           // 빠른 제작 칸과의 간격
    private const float ScreenMargin = 16f;  // 화면 왼쪽 끝과의 간격
    private const float MinWidth = 360f;

    public static void Fit(RectTransform box, float baseWidth)
    {
        if (box == null) return;
        float targetX = 0f, targetWidth = baseWidth;

        var canvasRect = box.parent as RectTransform;
        RectTransform hud = TowerQuickCraftHUD.VisibleRect;
        if (canvasRect != null && hud != null && hud.parent != null)
        {
            // 빠른 제작 칸의 왼쪽 아래·왼쪽 위 (강조 깜빡임으로 커졌다 작아지는 크기는 빼고 계산)
            Rect r = hud.rect;
            Vector3 local = hud.localPosition;
            Vector2 hudMin = canvasRect.InverseTransformPoint(hud.parent.TransformPoint(local + new Vector3(r.xMin, r.yMin)));

            Rect c = canvasRect.rect;
            float boxTop = c.yMin + box.anchoredPosition.y + box.sizeDelta.y;
            if (hudMin.y < boxTop)
            {
                float limit = hudMin.x - Gap;
                float left = c.xMin + ScreenMargin;
                if (baseWidth * 0.5f > limit)
                {
                    targetX = limit - baseWidth * 0.5f;
                    if (targetX - baseWidth * 0.5f < left)
                    {
                        targetWidth = Mathf.Max(MinWidth, limit - left);
                        targetX = left + targetWidth * 0.5f;
                    }
                }
            }
        }

        // 빠른 제작 칸이 나타나고 사라질 때 부드럽게 움직임
        float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f);
        Vector2 pos = box.anchoredPosition;
        Vector2 size = box.sizeDelta;
        pos.x = Mathf.Abs(pos.x - targetX) < 0.5f ? targetX : Mathf.Lerp(pos.x, targetX, k);
        size.x = Mathf.Abs(size.x - targetWidth) < 0.5f ? targetWidth : Mathf.Lerp(size.x, targetWidth, k);
        box.anchoredPosition = pos;
        box.sizeDelta = size;
    }
}
