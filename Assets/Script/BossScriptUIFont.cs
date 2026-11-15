using TMPro;
using UnityEngine;

// 보스 등장 화면에서 영문 필기체 이름을 표시함.
public static class BossScriptUIFont
{
    private static TMP_FontAsset fontAsset;

    public static void Apply(TMP_Text label)
    {
        if (fontAsset == null)
        {
            Font source = Resources.Load<Font>("Fonts/Allura-Regular");
            if (source != null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(source);
                if (fontAsset != null) fontAsset.name = "Boss Script UI";
            }
        }

        if (fontAsset != null) label.font = fontAsset;
    }
}
