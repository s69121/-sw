using UnityEngine;

public static class BotInspect
{
    public static string Run()
    {
        string s = "";
        var inv = InventoryManager.Instance;
        if (inv == null) s += "NO InventoryManager\n";
        else foreach (var sl in inv.slots) if (sl != null && sl.item != null) s += $"{sl.item.itemName}x{sl.count} ";
        var player = GameObject.FindWithTag("Player");
        s += $"\nplayer at {player.transform.position}\n";
        int items = Object.FindObjectsByType<ItemPickup>().Length;
        s += $"items on map: {items}\n";
        int nearEnemies = 0;
        foreach (var e in Object.FindObjectsByType<Enemy>()) if (Vector2.Distance(e.transform.position, player.transform.position) < 3f) nearEnemies++;
        s += $"enemies within 3: {nearEnemies}\n";
        // ItemPickup에 itemData 연결 여부
        int noData = 0;
        foreach (var ip in Object.FindObjectsByType<ItemPickup>()) if (ip.itemData == null) noData++;
        s += $"pickups without itemData: {noData}\n";
        var col = player.GetComponent<Collider2D>();
        s += $"player collider {col.GetType().Name} trigger={col.isTrigger}\n";
        return s;
    }
}
