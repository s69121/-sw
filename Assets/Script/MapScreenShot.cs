using UnityEngine;
using System.IO;

public class MapScreenshot : MonoBehaviour
{
    public Camera mapCamera;
    public RenderTexture mapTexture;

    [ContextMenu("Save Map PNG")]
    public void SaveMap()
    {
        if (mapCamera == null || mapTexture == null)
        {
            Debug.LogError("카메라 또는 RenderTexture가 없습니다.");
            return;
        }

        mapCamera.targetTexture = mapTexture;
        mapCamera.Render();

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = mapTexture;

        Texture2D image = new Texture2D(
            mapTexture.width,
            mapTexture.height,
            TextureFormat.RGB24,
            false,
            true
        );

        image.ReadPixels(
            new Rect(0, 0, mapTexture.width, mapTexture.height),
            0, 0
        );

        image.Apply();

        // Linear 색 공간에서 PNG 저장용 감마 변환
        if (QualitySettings.activeColorSpace == ColorSpace.Linear)
        {
            Color[] pixels = image.GetPixels();

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = pixels[i].gamma;
            }

            image.SetPixels(pixels);
            image.Apply();
        }

        byte[] bytes = image.EncodeToPNG();

        string path = Path.Combine(
            Application.dataPath,
            "WorldMap.png"
        );

        File.WriteAllBytes(path, bytes);

        RenderTexture.active = previous;
        DestroyImmediate(image);

        Debug.Log("지도 저장 완료: " + path);
    }
}