using System.Text;
using UnityEngine;

public static class MapPanelDump
{
    public static string Run()
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        if (ui == null || ui.mapPanel == null) return "no map";
        var sb = new StringBuilder();
        var canvas = ui.mapPanel.GetComponentInParent<Canvas>(true).rootCanvas;
        var cr = (RectTransform)canvas.transform;
        sb.AppendLine("canvas " + cr.rect + " scale " + cr.localScale);
        Dump(ui.mapPanel.transform, 0, sb);
        return sb.ToString();
    }

    static void Dump(Transform t, int depth, StringBuilder sb)
    {
        if (depth > 3) return;
        var rt = t as RectTransform;
        var tmp = t.GetComponent<TMPro.TMP_Text>();
        string world = "";
        if (rt != null)
        {
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            world = $" world[{c[0].x:0},{c[0].y:0} - {c[2].x:0},{c[2].y:0}]";
        }
        sb.AppendLine(new string(' ', depth * 2) + t.name + (rt != null ? $" pos{rt.anchoredPosition} size{rt.sizeDelta} amin{rt.anchorMin} amax{rt.anchorMax}" : "") + world + (tmp ? " text=" + tmp.text : ""));
        foreach (Transform ch in t) Dump(ch, depth + 1, sb);
    }
}
