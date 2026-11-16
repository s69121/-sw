using System.Reflection;
using UnityEngine;

public static class TrackTest
{
    static void Place(Vector2 p)
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.position = p; player.transform.position = p; rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        player.GetComponent<PlayerMovement>().ResetSafePosition();
    }

    public static string Prep(int corner)
    {
        Application.runInBackground = true;
        var player = GameObject.FindWithTag("Player");
        player.GetComponent<PlayerMovement>().enabled = false;
        var ph = player.GetComponent<PlayerHealth>(); if (ph != null) ph.enabled = false;
        Vector2 p = corner == 1 ? new Vector2(-63.5f, -63.5f) : new Vector2(-15.5f, -21.5f);
        Place(p);
        return "player at " + p + " t=" + Time.time;
    }

    // 플레이어를 경로를 따라 이동시킴 (호출할 때마다 다음 지점으로 조금씩)
    static readonly Vector2[] Route =
    {
        new Vector2(-15.5f, -21.5f), new Vector2(-15.5f, 1.5f), new Vector2(1.5f, 1.5f), new Vector2(33f, 1.5f),
        new Vector2(33f, 33f), new Vector2(1.5f, 33f), new Vector2(-33f, 33f), new Vector2(-33f, 1.5f), new Vector2(-15.5f, 1.5f)
    };

    public static string Walk(int step) // step: 0.. 진행도 (1 = 0.5칸)
    {
        float total = 0f;
        for (int i = 0; i < Route.Length - 1; i++) total += Vector2.Distance(Route[i], Route[i + 1]);
        float s = (step * 0.5f) % total;
        for (int i = 0; i < Route.Length - 1; i++)
        {
            float d = Vector2.Distance(Route[i], Route[i + 1]);
            if (s <= d) { Place(Vector2.Lerp(Route[i], Route[i + 1], s / d)); break; }
            s -= d;
        }
        return "ok";
    }

    public static string Sample()
    {
        var player = GameObject.FindWithTag("Player");
        Vector2 pp = player.transform.position;
        var map = CityMap.Instance;
        int mask = LayerMask.GetMask("BuildingWall", "MapBounds");

        // 내비게이터 플레이어 흐름장 거리
        var nav = typeof(EnemyNavigator);
        var sbf = BindingFlags.NonPublic | BindingFlags.Static;
        var pf = nav.GetField("playerField", sbf).GetValue(null);
        int[] dist = pf != null ? (int[])pf.GetType().GetField("dist").GetValue(pf) : null;
        int width = (int)nav.GetField("width", sbf).GetValue(null);
        int height = (int)nav.GetField("height", sbf).GetValue(null);
        Vector2 origin = (Vector2)nav.GetField("origin", sbf).GetValue(null);

        string s = $"T|{Time.time:F1}|{pp.x:F1}|{pp.y:F1}\n";
        foreach (var e in Object.FindObjectsByType<Enemy>())
        {
            Vector2 p = e.transform.position;
            bool inMap = map.Contains(p);
            int cx = Mathf.FloorToInt(p.x - origin.x), cy = Mathf.FloorToInt(p.y - origin.y);
            int pd = (dist != null && cx >= 0 && cy >= 0 && cx < width && cy < height) ? dist[cx + cy * width] : -9;
            bool los = Physics2D.Linecast(p, pp, mask).collider == null;
            s += $"{e.GetHashCode()}|{e.name}|{p.x:F2}|{p.y:F2}|{Vector2.Distance(p, pp):F1}|{pd}|{(inMap ? 1 : 0)}|{(los ? 1 : 0)}|{e.moveSpeed}\n";
        }
        return s;
    }
}
