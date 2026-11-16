using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class CrowdPushTest
{
    static int wallMask;

    public static string Run()
    {
        wallMask = LayerMask.GetMask("BuildingWall", "MapBounds");
        string log = "";
        // 공장 서쪽 벽 안쪽 / 공장 남쪽 벽 안쪽(위쪽에서 적이 밀어붙임) / 연구소 서쪽 벽 안쪽
        var cases = new (Vector2 p, Vector2 pushDir, float wallLine, int axis)[]
        {
            (new Vector2(-57.45f, 20.5f), Vector2.left, -58f, 0),
            (new Vector2(-55.5f, 12.55f), Vector2.down, 12f, 1),
            (new Vector2(-42.5f, 12.55f), Vector2.down, 12f, 1),
            (new Vector2(39.55f, 48.5f), Vector2.left, 39f, 0),
        };
        foreach (var c in cases)
            foreach (bool fix in new[] { false, true })
                log += Test(c.p, c.pushDir, c.wallLine, c.axis, fix);
        log += DirectTeleportTest();
        return log;
    }

    static Vector3 Step(Vector3 from, Vector3 to)
    {
        if (Physics2D.OverlapCircle(from, 0.3f, wallMask) != null) return to;
        if (Physics2D.OverlapCircle(to, 0.3f, wallMask) == null) return to;
        var sx = new Vector3(to.x, from.y, to.z);
        if (Physics2D.OverlapCircle(sx, 0.3f, wallMask) == null) return sx;
        var sy = new Vector3(from.x, to.y, to.z);
        if (Physics2D.OverlapCircle(sy, 0.3f, wallMask) == null) return sy;
        return from;
    }

    static string Test(Vector2 p, Vector2 pushDir, float wallLine, int axis, bool withFix)
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var mv = player.GetComponent<PlayerMovement>();
        var keep = typeof(PlayerMovement).GetMethod("KeepInsideWalls", BindingFlags.NonPublic | BindingFlags.Instance);
        mv.enabled = false;
        var oldMode = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        Vector2 startPos = rb.position;

        rb.position = p; player.transform.position = p; rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        mv.ResetSafePosition();

        var enemies = new List<GameObject>();
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        Vector2 back = -pushDir;
        Vector2 side = new Vector2(-pushDir.y, pushDir.x);
        int n = 0;
        for (int row = 1; row <= 3; row++)
            for (int col = -2; col <= 2; col++)
            {
                var e = new GameObject("FakeEnemy" + n++);
                e.layer = enemyLayer;
                var bc = e.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(0.85f, 0.99f);
                e.transform.position = p + back * (0.6f * row) + side * (0.5f * col);
                enemies.Add(e);
            }
        Physics2D.SyncTransforms();

        bool escaped = false;
        for (int s = 0; s < 250; s++)
        {
            Vector3 target = rb.position;
            foreach (var e in enemies)
                e.transform.position = Step(e.transform.position, Vector3.MoveTowards(e.transform.position, target, 2.5f * 0.02f));
            Physics2D.SyncTransforms();
            Physics2D.Simulate(0.02f);
            if (withFix) { keep.Invoke(mv, null); rb.linearVelocity = Vector2.zero; }
            float v = axis == 0 ? rb.position.x : rb.position.y;
            if (v < wallLine - 1f) escaped = true;
        }
        Vector2 end = rb.position;
        foreach (var e in enemies) Object.DestroyImmediate(e);

        rb.position = startPos; player.transform.position = startPos;
        Physics2D.SyncTransforms();
        mv.ResetSafePosition();
        Physics2D.simulationMode = oldMode;
        mv.enabled = true;
        return $"{p} fix={withFix}: end {end} → {(escaped ? "벽 밖으로 튕겨나감" : "안쪽에 머무름")}\n";
    }

    // 물리 반발로 벽 너머로 순간 이동된 상황을 직접 만들어 되돌림 확인
    static string DirectTeleportTest()
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        var mv = player.GetComponent<PlayerMovement>();
        var keep = typeof(PlayerMovement).GetMethod("KeepInsideWalls", BindingFlags.NonPublic | BindingFlags.Instance);
        Vector2 startPos = rb.position;
        mv.enabled = false;
        rb.position = new Vector2(-57.45f, 20.5f); Physics2D.SyncTransforms(); mv.ResetSafePosition();
        rb.position = new Vector2(-59.6f, 20.5f); Physics2D.SyncTransforms(); // 벽 너머
        keep.Invoke(mv, null);
        Vector2 after = rb.position;
        rb.position = startPos; player.transform.position = startPos; Physics2D.SyncTransforms(); mv.ResetSafePosition();
        mv.enabled = true;
        return $"direct push-through: after fix check pos={after} → {(after.x > -58f ? "되돌려짐" : "실패")}\n";
    }
}
