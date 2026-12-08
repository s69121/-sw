using System.Text;
using UnityEngine;
using UnityEngine.UI;

public static class MarkerProbe
{
    // 지도가 열린 상태에서 플레이어 위치 근처에 있는 노란 계열 Image 찾기
    public static string Run()
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        var sb = new StringBuilder("mapOpen=" + ui.IsMapOpen + " markerColor=" + ui.markerColor + "\n");
        foreach (var img in Object.FindObjectsByType<Image>())
        {
            Color c = img.color;
            if (c.r > 0.9f && c.g > 0.7f && c.g < 0.95f && c.b < 0.4f)
                sb.AppendLine(Path(img.transform) + " color=" + c + " size=" + img.rectTransform.rect.size + " comps=" + Comps(img.transform.root));
        }
        return sb.ToString();
    }
    static string Comps(Transform t) { var s = ""; foreach (var c in t.GetComponents<MonoBehaviour>()) s += c.GetType().Name + ","; return s; }
    static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
}
