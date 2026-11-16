using UnityEngine;
using UnityEngine.Tilemaps;

public static class PropTest
{
    static Vector2 Push(Vector2 from, Vector2 dir, float seconds)
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var mv = player.GetComponent<PlayerMovement>();
        mv.enabled = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.position = from; player.transform.position = from; rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        mv.ResetSafePosition();
        var mode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        for (int i = 0; i < Mathf.RoundToInt(seconds / 0.02f); i++)
        {
            rb.MovePosition(rb.position + dir * 3.5f * 0.02f);
            Physics2D.Simulate(0.02f);
        }
        Vector2 end = rb.position;
        Physics2D.simulationMode = mode;
        mv.enabled = true;
        return end;
    }

    public static string Run()
    {
        var decor = GameObject.Find("Decor").GetComponent<Tilemap>();
        var props = GameObject.Find("PropColliders").GetComponent<Tilemap>();
        string log = "";
        int done = 0;
        var tested = new System.Collections.Generic.HashSet<string>();
        foreach (var p in decor.cellBounds.allPositionsWithin)
        {
            var t = decor.GetTile(p);
            if (t == null || tested.Contains(t.name) || props.GetTile(p) == null) continue;
            if (!(t.name.StartsWith("car_") || t.name == "barrel" || t.name == "dead_tree" || t.name == "lamp" || t.name == "lab_bench" || t.name == "container_red")) continue;
            // 아래 칸이 비어 있는 곳에서 위로 밀기
            var below = p + Vector3Int.down;
            if (props.GetTile(below) != null || GameObject.Find("BuildingWalls").GetComponent<Tilemap>().GetTile(below) != null) continue;
            Vector2 c = decor.GetCellCenterWorld(p);
            if (Mathf.Abs(c.x) > 58f || Mathf.Abs(c.y) > 58f) continue;
            Vector2 end = Push(c + Vector2.down * 1.6f, Vector2.up, 1.2f);
            log += $"{t.name} at {c}: end y={end.y:F2} → {(end.y < c.y - 0.4f ? "막힘" : "통과됨")}\n";
            tested.Add(t.name);
            if (++done >= 6) break;
        }
        // 지나갈 수 있어야 하는 바닥 장식
        foreach (var p in decor.cellBounds.allPositionsWithin)
        {
            var t = decor.GetTile(p);
            if (t == null || t.name != "debris") continue;
            Vector2 c = decor.GetCellCenterWorld(p);
            if (Mathf.Abs(c.x) > 58f || Mathf.Abs(c.y) > 58f) continue;
            if (Physics2D.OverlapCircle(c, 0.6f, LayerMask.GetMask("BuildingWall")) != null) continue;
            if (Physics2D.OverlapCircle(c + Vector2.down * 1.6f, 0.6f, LayerMask.GetMask("BuildingWall")) != null) continue;
            if (Physics2D.OverlapCircle(c + Vector2.up * 1.6f, 0.6f, LayerMask.GetMask("BuildingWall")) != null) continue;
            Vector2 end = Push(c + Vector2.down * 1.6f, Vector2.up, 1.2f);
            log += $"debris at {c}: end y={end.y:F2} → {(end.y > c.y + 0.5f ? "지나감" : "막힘")}\n";
            break;
        }
        // 재료가 장애물 위에 스폰됐는지
        int onProp = 0, total = 0;
        foreach (var r in MaterialSpawner.Instance.rules)
            foreach (var g in r.alive)
            {
                if (g == null) continue;
                total++;
                if (props.GetTile(props.WorldToCell(g.transform.position)) != null) onProp++;
            }
        log += $"materials on props: {onProp}/{total}\n";
        var player = GameObject.FindWithTag("Player");
        Vector2 start = new Vector2(-15.5f, -21.5f);
        player.GetComponent<Rigidbody2D>().position = start; player.transform.position = start;
        Physics2D.SyncTransforms(); player.GetComponent<PlayerMovement>().ResetSafePosition();
        return log;
    }
}
