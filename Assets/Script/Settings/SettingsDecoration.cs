
using UnityEngine;

public class SettingsDecoration : MonoBehaviour
{
    private void Awake()
    {
        RectTransform rect =
            GetComponent<RectTransform>();

        ScreenKit.HazardBar(
            transform,
            rect.rect.width,
            new Vector2(0.5f, 1f),
            Vector2.zero,
            new Vector2(0.5f, 1f)
        );
    }
}
