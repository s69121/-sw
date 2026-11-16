using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class WallDiag2
{
    public static string Run()
    {
        var go = GameObject.Find("BuildingWalls");
        if (go == null) return "no BuildingWalls";
        var tm = go.GetComponent<Tilemap>();
        var tc = go.GetComponent<TilemapCollider2D>();
        var comp = go.GetComponent<CompositeCollider2D>();
        var rb = go.GetComponent<Rigidbody2D>();
        string log = $"parent={(go.transform.parent ? go.transform.parent.name : "-")} rb={(rb ? rb.bodyType.ToString() : "none")} comp={(comp ? comp.geometryType + " paths=" + comp.pathCount : "none")}\n";
        log += $"tc.useDelaunay={tc.useDelaunayMesh} maxTileShapes={tc.maximumTileChangeCount} extrusion={tc.extrusionFactor}\n";
        var counts = new Dictionary<string, int>();
        var types = new Dictionary<string, string>();
        foreach (var p in tm.cellBounds.allPositionsWithin)
        {
            var t = tm.GetTile(p);
            if (t == null) continue;
            counts.TryGetValue(t.name, out int n); counts[t.name] = n + 1;
            var td = new TileData(); t.GetTileData(p, tm, ref td);
            types[t.name] = $"{t.GetType().Name} collider={td.colliderType} cellFlag={tm.GetColliderType(p)} sprite={(td.sprite ? td.sprite.name + " physShapes=" + td.sprite.GetPhysicsShapeCount() : "null")}";
        }
        foreach (var kv in counts) log += $"{kv.Key} x{kv.Value}: {types[kv.Key]}\n";
        return log;
    }
}
