using UnityEngine;
using UnityEngine.UI;

// 런타임 UI 생성 도우미 (레거시 Text는 OS 폰트로 한글 폴백이 되어 별도 한글 폰트 없이도 표시됨)
public static class UIFactory
{
    private static Font font;
    public static Font DefaultFont
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Text CreateText(Transform parent, string name, int fontSize, TextAnchor align, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        go.transform.SetParent(parent, false);

        Text t = go.AddComponent<Text>();
        t.font = DefaultFont;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    public static Button CreateButton(Transform parent, string name, Vector2 size, out Text label)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        ((RectTransform)go.transform).sizeDelta = size;

        Image img = go.AddComponent<Image>();
        img.color = new Color(0.15f, 0.15f, 0.22f, 0.9f);

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        label = CreateText(go.transform, "Label", 10, TextAnchor.MiddleCenter, Color.white);
        Stretch(label.rectTransform);
        return btn;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
