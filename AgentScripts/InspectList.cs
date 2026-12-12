using System.Linq;
using System.Text;
using UnityEngine;

public static class InspectList
{
    public static string Run()
    {
        var list = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).FirstOrDefault(r => r.name == "Stabilize List");
        if (list == null) return "없음";
        var sb = new StringBuilder($"list size={list.rect.size} pos={list.anchoredPosition}\n");
        foreach (var t in list.GetComponentsInChildren<TMPro.TMP_Text>(true))
            sb.AppendLine($"'{t.text}' pos={t.rectTransform.anchoredPosition} size={t.rectTransform.rect.size} color={t.color} font={(t.font ? t.font.name : "null")} fontSize={t.fontSize} active={t.isActiveAndEnabled} chars={t.textInfo.characterCount} visibleLines={t.textInfo.lineCount} overflow={t.isTextOverflowing}");
        return sb.ToString();
    }
}
