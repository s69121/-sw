using UnityEngine;
using UnityEngine.Tilemaps;

public static class WallDiag4
{
    public static string Run()
    {
        var go = GameObject.Find("BuildingWalls");
        var tm = go.GetComponent<Tilemap>();
        var tc = go.GetComponent<TilemapCollider2D>();
        var grid = go.GetComponentInParent<Grid>();
        string log = $"grid cell={grid.cellSize} layout={grid.cellLayout} scale={go.transform.lossyScale} tmOrient={tm.orientation}\n";
        var p = new Vector3Int(9, 9, 0);
        log += $"tile flags={tm.GetTileFlags(p)} matrix={tm.GetTransformMatrix(p)}\n";

        tc.compositeOperation = Collider2D.CompositeOperation.None;
        tc.ProcessTilemapChanges();
        Physics2D.SyncTransforms();
        log += $"no-composite shapes={tc.shapeCount}\n";

        // 새 테스트 오브젝트에 같은 타일을 깔아보기
        var test = new GameObject("WallTest");
        test.transform.SetParent(grid.transform, false);
        var tm2 = test.AddComponent<Tilemap>();
        tm2.SetTile(new Vector3Int(0, 0, 0), tm.GetTile(p));
        var tc2 = test.AddComponent<TilemapCollider2D>();
        tc2.ProcessTilemapChanges();
        log += $"fresh tilemap shapes={tc2.shapeCount}\n";
        Object.Destroy(test);
        return log;
    }
}
