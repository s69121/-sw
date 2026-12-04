using System;
using UnityEditor;
using UnityEngine;

// Apply the art direction at import time so existing atlas rectangles and sprite references still resolve.
public sealed class ProjectSpritePalette : AssetPostprocessor
{
    private enum Style { None, Interface, City, Tower, Actor }

    public override uint GetVersion() => 1;

    private void OnPostprocessTexture(Texture2D texture)
    {
        Style style = GetStyle(assetPath);
        if (style == Style.None) return;

        Color32[] pixels = texture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Grade(pixels[i], style);

        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: true);
    }

    private static Style GetStyle(string path)
    {
        if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            path == "Assets/Resources/UI/IndustrialDusk.png")
            return Style.None;

        if (path.StartsWith("Assets/Object/UI/") || path.StartsWith("Assets/Object/Map/") ||
            path.StartsWith("Assets/Resources/UI/") || path == "Assets/Map/아웃라인.png" ||
            path == "Assets/Object/흰 배경의 픽셀 아트 모루 아이콘.png")
            return Style.Interface;

        if (path.StartsWith("Assets/Map/") || path.StartsWith("Assets/TileMap/") || path == "Assets/WorldMap.png")
            return Style.City;

        if (path.StartsWith("Assets/Art/") || path.StartsWith("Assets/Object/타워/") ||
            path == "Assets/기본타워.png" || path == "Assets/근거리 타워.png" || path == "Assets/레이저 타워 (2).png")
            return Style.Tower;

        if (path.StartsWith("Assets/WaveMode/Resources/PlayerFrames/") || path.StartsWith("Assets/Object/Player/") ||
            (path.StartsWith("Assets/Enemies/") && path.Contains("/Sprites/")))
            return Style.Actor;

        return Style.None;
    }

    private static Color32 Grade(Color32 pixel, Style style)
    {
        Color source = pixel;
        float luminance = 0.2126f * source.r + 0.7152f * source.g + 0.0722f * source.b;
        float peak = Mathf.Max(source.r, Mathf.Max(source.g, source.b));
        float chroma = peak - Mathf.Min(source.r, Mathf.Min(source.g, source.b));
        Color result;

        if (style == Style.Interface)
        {
            // Bright neutral lettering stays legible; colored traces and halos become amber.
            float accent = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(chroma * 3.3f));
            Color warmNeutral = new Color(1.02f, 0.95f, 0.86f) * luminance;
            float signal = Mathf.Lerp(luminance, peak, 0.58f);
            Color amber = new Color(1.12f * signal, signal * (0.37f + signal * 0.22f), signal * 0.12f);
            result = Color.Lerp(warmNeutral, amber, accent);
        }
        else
        {
            float tone = style == Style.City ? Mathf.Lerp(luminance, luminance * luminance, 0.12f) : luminance;
            Color slate = new Color(tone * 0.91f, tone * 0.98f, tone * 1.06f);
            float identity = style == Style.City ? 0.50f : 0.78f;
            if (style == Style.Tower)
            {
                slate = Color.Lerp(slate, new Color(tone * 1.07f, tone * 0.98f, tone * 0.88f), tone);
                identity = Mathf.Lerp(0.42f, 0.95f, Mathf.Clamp01(chroma * 2.5f));
            }
            result = Color.Lerp(slate, source, identity);
        }

        result.a = source.a;
        return result;
    }
}
