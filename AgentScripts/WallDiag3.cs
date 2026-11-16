using UnityEngine;
using UnityEngine.Tilemaps;

public static class WallDiag3
{
    public static string Run()
    {
        var go = GameObject.Find("BuildingWalls");
        var tm = go.GetComponent<Tilemap>();
        var tc = go.GetComponent<TilemapCollider2D>();
        var comp = go.GetComponent<CompositeCollider2D>();
        Vector3Int cell = default;
        foreach (var p in tm.cellBounds.allPositionsWithin)
            if (tm.GetTile(p) != null && tm.GetTile(p).name == "wall_factory") { cell = p; break; }
        Vector2 w = tm.GetCellCenterWorld(cell);
        int mask = LayerMask.GetMask("BuildingWall");
        string log = $"cell {cell} world {w} hitBefore={(Physics2D.OverlapPoint(w, mask) ? Physics2D.OverlapPoint(w, mask).name : "none")} tcShapes={tc.shapeCount} compPaths={comp.pathCount} tcEnabled={tc.enabled} compEnabled={comp.enabled} goStatic={go.isStatic}\n";
        tc.ProcessTilemapChanges();
        comp.GenerateGeometry();
        Physics2D.SyncTransforms();
        log += $"after rebuild tcShapes={tc.shapeCount} compPaths={comp.pathCount} hit={(Physics2D.OverlapPoint(w, mask) ? Physics2D.OverlapPoint(w, mask).name : "none")}\n";
        return log;
    }
}
