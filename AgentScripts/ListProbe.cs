using System.Text;
using UnityEngine;

public static class ListProbe
{
    // 지도 아이템 목록(MapItemList)이 몇 개 있고 칸이 몇 개인지
    public static string Run()
    {
        var sb = new StringBuilder();
        int lists = 0;
        foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
        {
            if (rt.name != "MapItemList") continue;
            lists++;
            sb.Append($"list#{lists} children={rt.childCount} parent={rt.parent?.name}:");
            foreach (Transform c in rt) sb.Append(" " + c.name.Replace("Item_", ""));
            sb.AppendLine();
        }
        sb.AppendLine("badgeComponents=" + Object.FindObjectsByType<MiniMapItemBadges>(FindObjectsInactive.Include).Length +
                      " mapManagers=" + Object.FindObjectsByType<MapUIManager>(FindObjectsInactive.Include).Length +
                      " pickups=" + Object.FindObjectsByType<ItemPickup>().Length + " t=" + Time.time.ToString("0"));
        return sb.ToString();
    }
}
