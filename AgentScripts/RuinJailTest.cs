using UnityEngine;
using UnityEngine.Tilemaps;

public static class RuinJailTest
{
    static Vector2 Push(Vector2 from, Vector2 dir, float seconds)
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var mv = player.GetComponent<PlayerMovement>();
        mv.enabled = false;
        rb.position = from; player.transform.position = from; rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        mv.ResetSafePosition();
        var mode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        int steps = Mathf.RoundToInt(seconds / 0.02f);
        for (int i = 0; i < steps; i++)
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
        var walls = GameObject.Find("BuildingWalls").GetComponent<Tilemap>();
        string log = "";

        // 1) 하얀 무너진 벽: 가로로 3칸 이상 이어진 곳을 찾아 아래에서 위로 밀기
        int tested = 0;
        foreach (var p in walls.cellBounds.allPositionsWithin)
        {
            if (tested >= 3) break;
            bool row = true;
            for (int dx = -1; dx <= 1; dx++)
            {
                var t = walls.GetTile(p + new Vector3Int(dx, 0, 0));
                if (t == null || t.name != "wall_ruin") row = false;
            }
            if (!row || walls.GetTile(p + Vector3Int.down) != null || walls.GetTile(p + Vector3Int.up) != null) continue;
            Vector2 c = walls.GetCellCenterWorld(p);
            Vector2 end = Push(c + Vector2.down * 1.5f, Vector2.up, 2f);
            log += $"ruin wall at {c}: end {end} → {(end.y < c.y ? "막힘" : "통과됨")}\n";
            tested++;
        }

        // 2) 감방 출입구: 창살 줄에서 빈칸을 찾아 아래(복도)에서 위(감방)로 걸어 들어가기
        var map = CityMap.Instance;
        CityMap.Zone jail = null;
        foreach (var z in map.zones) if (z.name == "감옥") jail = z;
        float jy = jail.rect.yMin + 0.5f;
        int found = 0;
        for (float x = jail.rect.xMin + 0.5f; x < jail.rect.xMax; x += 1f)
        {
            var cell = walls.WorldToCell(new Vector3(x, jy, 0));
            if (walls.GetTile(cell) != null) continue;
            Vector2 c = walls.GetCellCenterWorld(cell);
            Vector2 end = Push(c + Vector2.down * 1.5f, Vector2.up, 1.2f);
            log += $"jail opening at {c}: end {end} → {(end.y > c.y + 0.6f ? "들어감" : "막힘")}\n";
            found++;
        }
        // 창살(막혀야 함)
        for (float x = jail.rect.xMin + 0.5f; x < jail.rect.xMax; x += 1f)
        {
            var cell = walls.WorldToCell(new Vector3(x, jy, 0));
            var t = walls.GetTile(cell);
            if (t == null || t.name != "jail_bars") continue;
            Vector2 c = walls.GetCellCenterWorld(cell);
            Vector2 end = Push(c + Vector2.down * 1.5f, Vector2.up, 1.2f);
            log += $"jail bars at {c}: end {end} → {(end.y < c.y ? "막힘" : "통과됨")}\n";
            break;
        }
        log += $"openings={found}\n";

        var player = GameObject.FindWithTag("Player");
        Vector2 start = new Vector2(-15.5f, -21.5f);
        player.GetComponent<Rigidbody2D>().position = start; player.transform.position = start;
        Physics2D.SyncTransforms();
        player.GetComponent<PlayerMovement>().ResetSafePosition();
        return log;
    }
}
