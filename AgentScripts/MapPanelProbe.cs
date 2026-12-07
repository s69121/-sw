using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class MapPanelProbe
{
    // 지도 패널 아래 계층 (이름, 위치, 크기, 글자/그림 정보)
    public static string Dump(int maxDepth)
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        var sb = new StringBuilder();
        Walk(ui.mapPanel.transform, 0, maxDepth, sb);
        return sb.ToString();
    }

    // 글자에 text가 들어간 TMP/Text를 씬 전체에서 찾아 경로 출력
    public static string FindText(string text)
    {
        var sb = new StringBuilder();
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            if (t.text.Contains(text)) sb.AppendLine("TMP " + Path(t.transform) + $" font={(t.font ? t.font.name : "-")} size={t.fontSize} color={ColorUtility.ToHtmlStringRGBA(t.color)}");
        foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
            if (t.text.Contains(text)) sb.AppendLine("Text " + Path(t.transform) + $" font={(t.font ? t.font.name : "-")} size={t.fontSize}");
        foreach (var i in Object.FindObjectsByType<Image>(FindObjectsInactive.Include))
            if (i.sprite != null && i.sprite.name.Contains(text)) sb.AppendLine("Img " + Path(i.transform) + " sprite=" + i.sprite.name);
        return sb.Length == 0 ? "none" : sb.ToString();
    }

    public static string DumpPath(string path, int maxDepth)
    {
        var go = GameObject.Find(path);
        if (go == null) return "not found";
        var sb = new StringBuilder();
        Walk(go.transform, 0, maxDepth, sb);
        return sb.ToString();
    }

    static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

    static void Walk(Transform t, int depth, int maxDepth, StringBuilder sb)
    {
        var rt = t as RectTransform;
        string info = "";
        var tmp = t.GetComponent<TMP_Text>();
        if (tmp) info += $" TMP['{tmp.text.Replace("\n", "/")}' font={(tmp.font ? tmp.font.name : "-")} size={tmp.fontSize} color={ColorUtility.ToHtmlStringRGBA(tmp.color)} style={tmp.fontStyle} align={tmp.alignment}]";
        var txt = t.GetComponent<Text>();
        if (txt) info += $" Text['{txt.text}' font={(txt.font ? txt.font.name : "-")} size={txt.fontSize}]";
        var img = t.GetComponent<Image>();
        if (img) info += $" Img[{(img.sprite ? img.sprite.name : "-")} color={ColorUtility.ToHtmlStringRGBA(img.color)}]";
        if (rt) info += $" pos={rt.anchoredPosition} size={rt.sizeDelta} aMin={rt.anchorMin} aMax={rt.anchorMax} piv={rt.pivot}";
        sb.AppendLine(new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + info);
        if (depth >= maxDepth) return;
        foreach (Transform c in t) Walk(c, depth + 1, maxDepth, sb);
    }
}

