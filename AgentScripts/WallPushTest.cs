using UnityEngine;

public static class WallPushTest
{
    // 플레이어를 각 건물 바깥에 두고 안쪽으로 4초간 밀어서 벽에 막히는지 확인
    public static string Run()
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var mv = player.GetComponent<PlayerMovement>();
        mv.enabled = false;
        var map = CityMap.Instance;
        var oldMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        Vector2 startPos = rb.position;
        string log = "";

        foreach (string zoneName in new[] { "공장", "연구소", "공원", "경찰서" })
        {
            CityMap.Zone zone = null;
            foreach (var z in map.zones) if (z.name == zoneName) zone = z;
            if (zone == null) { log += zoneName + ": no zone\n"; continue; }

            // 왼쪽/아래쪽 두 방향에서 시도 (출입문을 피할 수 있도록 중심 살짝 비켜서)
            var tests = new (Vector2 from, Vector2 dir)[]
            {
                (new Vector2(zone.rect.xMin - 2f, zone.rect.center.y + 1.5f), Vector2.right),
                (new Vector2(zone.rect.center.x + 3.5f, zone.rect.yMax + 2f), Vector2.down),
            };
            foreach (var (from, dir) in tests)
            {
                rb.position = from; rb.linearVelocity = Vector2.zero;
                Physics2D.SyncTransforms();
                for (int i = 0; i < 200; i++)
                {
                    rb.MovePosition(rb.position + dir * 3.5f * 0.02f);
                    Physics2D.Simulate(0.02f);
                }
                Vector2 end = rb.position;
                bool inside = zone.rect.Contains(end);
                log += $"{zoneName} from {from} dir {dir} → end {end} {(inside ? "INSIDE (뚫림/문)" : "blocked")}\n";
            }
        }
        rb.position = startPos;
        Physics2D.simulationMode = oldMode;
        mv.enabled = true;
        return log;
    }
}
