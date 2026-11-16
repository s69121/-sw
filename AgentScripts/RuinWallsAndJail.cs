using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class RuinWallsAndJail
{
    const string ScenePath = "Assets/Scenes/TestScene 1.unity";

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        Scene active = SceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (active.isDirty) return "ABORT: unsaved changes in " + active.path;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Scene scene = SceneManager.GetActiveScene();

        Tilemap decor = GameObject.Find("Decor")?.GetComponent<Tilemap>();
        Tilemap walls = GameObject.Find("BuildingWalls")?.GetComponent<Tilemap>();
        if (decor == null || walls == null) return "ABORT: tilemaps not found";

        int moved = 0, skipped = 0, jailRemoved = 0;
        Tile ruinTile = null;
        foreach (var p in decor.cellBounds.allPositionsWithin)
        {
            var t = decor.GetTile(p);
            if (t == null || t.name != "wall_ruin") continue;
            ruinTile = t as Tile;
            if (walls.GetTile(p) != null) { skipped++; continue; }
            walls.SetTile(p, t);
            decor.SetTile(p, null);
            moved++;
        }
        if (ruinTile != null)
        {
            ruinTile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(ruinTile);
            AssetDatabase.SaveAssetIfDirty(ruinTile);
        }

        foreach (var p in walls.cellBounds.allPositionsWithin)
        {
            var t = walls.GetTile(p);
            if (t != null && t.name == "jail_door") { walls.SetTile(p, null); jailRemoved++; }
        }

        // 바뀐 타일의 충돌체 플래그를 다시 적용
        walls.RefreshAllTiles();
        var tc = walls.GetComponent<TilemapCollider2D>();
        tc.ProcessTilemapChanges();

        EditorUtility.SetDirty(decor);
        EditorUtility.SetDirty(walls);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"ruin moved={moved} skipped={skipped} ruinAsset={(ruinTile ? AssetDatabase.GetAssetPath(ruinTile) : "none")} jailDoorsRemoved={jailRemoved} wallShapes={tc.shapeCount}";
    }
}
