using UnityEngine;

public static class MiniTrackTest
{
    // 이름에 name이 들어간 재료(설계도 제외)를 추적
    public static string Track(string name)
    {
        ItemData item = null;
        foreach (var p in Object.FindObjectsByType<ItemPickup>())
            if (p.itemData != null && p.itemData.itemType != ItemType.Tower && (p.itemData.name.Contains(name) || p.itemData.itemName.Contains(name))) { item = p.itemData; break; }
        if (item == null) return "not found";
        MaterialMapTracker.TrackItem(item);
        return "tracking " + item.itemName;
    }

    public static string Clear() { MaterialMapTracker.ClearTracking(); return "cleared"; }
}
