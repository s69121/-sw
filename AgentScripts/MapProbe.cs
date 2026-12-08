using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class MapProbe
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var p = GameObject.FindWithTag("Player");
        sb.AppendLine("player " + (p ? p.transform.position.ToString() : "none"));
        var m = Object.FindAnyObjectByType<CityMap>();
        sb.AppendLine("bounds " + (m ? m.Bounds.ToString() : "none"));
        foreach (var t in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            t.CompressBounds();
            sb.AppendLine("tilemap " + t.name + " parent=" + (t.transform.parent ? t.transform.parent.name : "-") + " cb=" + t.cellBounds + " cell=" + t.layoutGrid.cellSize);
        }
        return sb.ToString();
    }

    public static string Blueprints()
    {
        var g = GameObject.Find("청사진즈");
        var s = "";
        if (g != null) foreach (Transform t in g.transform) s += t.name + " " + t.position + "\n";
        return s;
    }

    public static string Quests()
    {
        var qm = Object.FindAnyObjectByType<QuestManager>();
        var f = typeof(QuestManager).GetField("quests", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        var arr = (System.Array)f.GetValue(qm);
        var s = "";
        foreach (var q in arr) s += UnityEditor.EditorJsonUtility.ToJson(q) + "\n";
        return s;
    }

    public static string Near()
    {
        var s = "";
        foreach (var ip in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
        {
            var p = ip.transform.position;
            if (Mathf.Abs(p.x) <= 20 && Mathf.Abs(p.y) <= 20)
                s += $"{ip.name} {p} item={(ip.itemData ? ip.itemData.name + "/" + ip.itemData.itemName + "/" + ip.itemData.itemType + (ip.itemData.towerPrefab ? " prefab=" + ip.itemData.towerPrefab.name : "") : "null")} x{ip.amount} parent={(ip.transform.parent ? ip.transform.parent.name : "-")}\n";
        }
        return s;
    }

    public static string Pickups()
    {
        var s = "";
        foreach (var ip in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
        {
            var p = ip.transform.position;
            if (Mathf.Abs(p.x) <= 17 && Mathf.Abs(p.y) <= 17) s += ip.name + " " + p + "\n";
        }
        var ms = Object.FindAnyObjectByType<MaterialSpawner>();
        s += "spawner " + (ms ? UnityEditor.EditorJsonUtility.ToJson(ms) : "none");
        return s;
    }

    // 플레이어 주변 길 타일 ASCII
    public static string Ascii(string tilemapName, int r)
    {
        var p = GameObject.FindWithTag("Player").transform.position;
        Tilemap tm = null;
        foreach (var t in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None)) if (t.name == tilemapName) tm = t;
        if (tm == null) return "no tm";
        var c = tm.WorldToCell(p);
        var sb = new StringBuilder("center cell " + c + " world " + p + "\n");
        var names = new System.Collections.Generic.List<string>();
        for (int y = c.y + r; y >= c.y - r; y--)
        {
            sb.Append((y).ToString().PadLeft(4) + " ");
            for (int x = c.x - r; x <= c.x + r; x++)
            {
                if (x == c.x && y == c.y) { sb.Append('@'); continue; }
                var tb = tm.GetTile(new Vector3Int(x, y, 0));
                string n = tb ? tb.name : "";
                if (!names.Contains(n)) names.Add(n);
                sb.Append((char)('A' + names.IndexOf(n)));
            }
            sb.AppendLine();
        }
        sb.AppendLine("x from " + (c.x - r));
        for (int i = 0; i < names.Count; i++) sb.AppendLine((char)('A' + i) + "=" + names[i]);
        return sb.ToString();
    }
}
