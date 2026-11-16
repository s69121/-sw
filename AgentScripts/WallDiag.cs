using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class WallDiag
{
    public static string Run()
    {
        string log = "";
        int wall = LayerMask.NameToLayer("BuildingWall");
        int player = LayerMask.NameToLayer("Player");
        log += $"layers player={player} wall={wall} ignore(player,wall)={(player >= 0 && wall >= 0 ? Physics2D.GetIgnoreLayerCollision(player, wall).ToString() : "?")}\n";

        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            bool isPlayer = go.CompareTag("Player") || go.name.ToLower().Contains("player");
            if (isPlayer && go.transform.parent == null)
            {
                log += $"PLAYER {go.name} layer={LayerMask.LayerToName(go.layer)} tag={go.tag} pos={go.transform.position}\n";
                foreach (var c in go.GetComponentsInChildren<Component>(true))
                {
                    string extra = "";
                    if (c is Collider2D col) extra = $" trigger={col.isTrigger} enabled={col.enabled} layer={LayerMask.LayerToName(c.gameObject.layer)}";
                    if (c is Rigidbody2D rb) extra = $" type={rb.bodyType} simulated={rb.simulated} detect={rb.collisionDetectionMode}";
                    log += $"   {c.gameObject.name}: {c.GetType().Name}{extra}\n";
                }
            }
        }

        foreach (var tc in Object.FindObjectsByType<TilemapCollider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var tm = tc.GetComponent<Tilemap>();
            var comp = tc.GetComponent<CompositeCollider2D>();
            log += $"TILECOL {tc.gameObject.name} active={tc.gameObject.activeInHierarchy} enabled={tc.enabled} layer={LayerMask.LayerToName(tc.gameObject.layer)} trigger={tc.isTrigger} tiles={(tm ? tm.GetUsedTilesCount() : -1)} shapes={tc.shapeCount} composite={(comp ? comp.pathCount.ToString() : "none")} compUsage={tc.compositeOperation}\n";
        }
        int wallCols = 0;
        foreach (var c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (c.gameObject.layer == wall) wallCols++;
        log += $"active colliders on BuildingWall: {wallCols}\n";
        return log;
    }
}
