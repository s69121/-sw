using UnityEngine;

public static class TrapTest
{
    static void Teleport(Vector2 p)
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        rb.position = p; player.transform.position = p; rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        player.GetComponent<PlayerMovement>().ResetSafePosition();
    }

    public static string Analyze()
    {
        Application.runInBackground = true;
        string log = "";
        foreach (string z in new[] { "공장", "공원", "경찰서", "연구소" })
        {
            var b = BuildingLayout.Get(z);
            if (b == null) { log += z + ": null\n"; continue; }
            log += $"{z}: interior={b.interior.Count} maxDepth={b.maxDepth} entrances={b.entrances.Count}\n";
            foreach (var e in b.entrances)
                log += $"   door center={e.center} size={e.size} out={e.outward} cells={e.cells.Count}\n";
        }
        var sp = MaterialSpawner.Instance;
        foreach (var r in sp.rules)
        {
            if (string.IsNullOrEmpty(r.zoneName)) continue;
            var b = BuildingLayout.Get(r.zoneName);
            string ds = "";
            foreach (var g in r.alive)
                if (g != null)
                {
                    var c = BuildingLayout.CellOf(g.transform.position);
                    ds += (b.depth.TryGetValue(c, out int d) ? d.ToString() : "x") + " ";
                }
            log += $"{r.label} depth: {ds}/ max {b.maxDepth}\n";
        }
        return log;
    }

    // 연구소 정문(아래) 바깥 → 안으로
    public static string EnterLab()
    {
        var b = BuildingLayout.Get("연구소");
        BuildingLayout.Entrance front = null;
        foreach (var e in b.entrances) if (e.outward.y < -0.5f) front = e;
        Teleport(front.center + front.outward * 2f);
        return "outside at " + (front.center + front.outward * 2f);
    }

    public static string StepInLab()
    {
        var b = BuildingLayout.Get("연구소");
        BuildingLayout.Entrance front = null;
        foreach (var e in b.entrances) if (e.outward.y < -0.5f) front = e;
        Vector2 p = front.center - front.outward * 4f;
        Teleport(p);
        return $"inside at {p} isInside={BuildingLayout.IsInside(b, p)}";
    }

    public static string Status()
    {
        var m = BuildingTrapManager.Instance;
        var g = m.Giant;
        var blocker = GameObject.Find("GiantDoorBlocker");
        var player = GameObject.FindWithTag("Player");
        return $"t={Time.time:F1} building={m.CurrentBuilding} giant={(g ? g.transform.position.ToString() + " guarding=" + g.IsGuarding + " at=" + g.AtGuardPoint + " speed=" + g.moveSpeed : "none")} blocker={(blocker ? blocker.transform.position + " " + blocker.GetComponent<BoxCollider2D>().size : "none")} player={player.transform.position}";
    }

    // 플레이어를 출입구 쪽으로 3초간 밀어봄 (물리 수동 시뮬레이션)
    public static string PushOut(int which) // 0 = 정문(막힘 예상), 1 = 비상구
    {
        var b = BuildingLayout.Get("연구소");
        BuildingLayout.Entrance target = null;
        foreach (var e in b.entrances)
            if (which == 0 ? e.outward.y < -0.5f : e.outward.x > 0.5f) target = e;
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var mv = player.GetComponent<PlayerMovement>();
        Teleport(target.center - target.outward * 1.5f);
        mv.enabled = false;
        var mode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        for (int i = 0; i < 150; i++)
        {
            rb.MovePosition(rb.position + target.outward * 3.5f * 0.02f);
            Physics2D.Simulate(0.02f);
        }
        Vector2 end = rb.position;
        Physics2D.simulationMode = mode;
        mv.enabled = true;
        bool escaped = !BuildingLayout.IsInside(b, end) && Vector2.Dot(end - target.center, target.outward) > 0.8f;
        Teleport(target.center - target.outward * 3f);
        return $"push {(which == 0 ? "정문" : "비상구")}: end={end} → {(escaped ? "빠져나감" : "막힘")}";
    }
}
