using TMPro;
using UnityEngine;

// Bundled font data is included in builds; no dependency on fonts installed on the player's PC.
public static class KoreanUIFont
{
    private static TMP_FontAsset fontAsset;

    public static void Apply(TMP_Text label)
    {
        if (fontAsset == null)
        {
            Font source = Resources.Load<Font>("Fonts/NotoSansKR-SemiBold");
            if (source != null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(source);
                if (fontAsset != null) fontAsset.name = "Boss Korean UI";
            }
        }
        if (fontAsset != null) label.font = fontAsset;
    }
}
