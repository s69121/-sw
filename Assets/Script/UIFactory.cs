using UnityEngine;
using UnityEngine.UI;

// 코드로 간단한 uGUI 요소(텍스트/버튼)를 만드는 도우미
public static class UIFactory
{
    private static Font cachedFont;

    public static Font DefaultFont
    {
        get
        {
            if (cachedFont == null)
                cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "AppleGothic", "Arial" }, 32);
            if (cachedFont == null)
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cachedFont;
        }
    }

    public static Text CreateText(Transform parent, string name, int fontSize, TextAnchor alignment, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = DefaultFont;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.supportRichText = true;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public static Button CreateButton(Transform parent, string name, Vector2 size, out Text label)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        ((RectTransform)obj.transform).sizeDelta = size;

        Image img = obj.GetComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.25f, 0.9f);
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = img;

        label = CreateText(obj.transform, "Label", 11, TextAnchor.MiddleCenter, Color.white);
        RectTransform rt = label.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return button;
    }
}
