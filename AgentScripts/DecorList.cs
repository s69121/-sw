using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class DecorList
{
    public static string Run()
    {
        string log = "";
        foreach (var tm in Object.FindObjectsByType<Tilemap>())
        {
            var counts = new Dictionary<string, int>();
            var spriteSize = new Dictionary<string, string>();
            foreach (var p in tm.cellBounds.allPositionsWithin)
            {
                var t = tm.GetTile<Tile>(p);
                if (t == null) continue;
                counts.TryGetValue(t.name, out int n); counts[t.name] = n + 1;
                if (t.sprite != null) spriteSize[t.name] = $"{t.sprite.rect.width}x{t.sprite.rect.height} piv={t.sprite.pivot / t.sprite.rect.size}";
            }
            if (tm.name == "Ground") { log += $"[{tm.name}] {counts.Count} kinds (floors)\n"; continue; }
            log += $"[{tm.name}] layer={LayerMask.LayerToName(tm.gameObject.layer)}\n";
            foreach (var kv in counts.OrderBy(k => k.Key))
                log += $"  {kv.Key} x{kv.Value} {spriteSize.GetValueOrDefault(kv.Key)}\n";
        }
        return log;
    }
}
