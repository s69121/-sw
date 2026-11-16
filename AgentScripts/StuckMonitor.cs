using UnityEngine;

public static class StuckMonitor
{
    public static string Prep()
    {
        Application.runInBackground = true;
        var player = GameObject.FindWithTag("Player");
        var ph = player.GetComponent<PlayerHealth>();
        if (ph != null) ph.enabled = false;
        player.GetComponent<PlayerMovement>().enabled = false;
        return "ok t=" + Time.time;
    }

    public static string ToLab()
    {
        var player = GameObject.FindWithTag("Player");
        Vector2 p = BuildingLayout.CenterOf(BuildingLayout.Get("연구소").cellsByDepth[0]);
        var rb = player.GetComponent<Rigidbody2D>();
        rb.position = p; player.transform.position = p; rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic; // 테스트 중 적에게 밀리지 않게
        Physics2D.SyncTransforms();
        return "player at " + p;
    }

    // 각 적: id 위치 플레이어까지 거리 / 목표 웨이포인트까지 직선이 막혔는지
    public static string Sample()
    {
        var player = GameObject.FindWithTag("Player");
        Vector2 pp = player.transform.position;
        int mask = LayerMask.GetMask("BuildingWall", "MapBounds");
        string s = "";
        foreach (var e in Object.FindObjectsByType<Enemy>())
        {
            Vector2 p = e.transform.position;
            bool los = Physics2D.CircleCast(p, e.wallCheckRadius, (pp - p).normalized, Vector2.Distance(p, pp), mask).collider == null;
            bool inWall = Physics2D.OverlapCircle(p, e.wallCheckRadius, mask) != null;
            s += $"{e.GetHashCode()}|{e.name}|{p.x:F2}|{p.y:F2}|{Vector2.Distance(p, pp):F1}|{e.moveSpeed}|{(los ? 1 : 0)}|{(inWall ? 1 : 0)}\n";
        }
        return s;
    }
}
