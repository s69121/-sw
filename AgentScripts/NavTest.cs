using UnityEditor;
using UnityEngine;

public static class NavTest
{
    static void Teleport(Vector2 p)
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        rb.position = p; player.transform.position = p; rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        player.GetComponent<PlayerMovement>().ResetSafePosition();
    }

    static Vector2 PlayerSpot(int scenario)
    {
        switch (scenario)
        {
            case 0: return BuildingLayout.CenterOf(BuildingLayout.Get("연구소").cellsByDepth[0]);
            case 1: return BuildingLayout.CenterOf(BuildingLayout.Get("공장").cellsByDepth[0]);
            case 2: return BuildingLayout.CenterOf(BuildingLayout.Get("경찰서").cellsByDepth[0]);
            case 5: return new Vector2(-14.5f, 19.5f);  // 벙커 안쪽 (모래주머니 뒤)
            case 6: return new Vector2(15.5f, -16.5f);  // 관문 요새 마당
            case 7: return new Vector2(47.5f, 15.5f);   // 병목 골목 마당
            case 3: return new Vector2(-55.5f, 58f);   // 폐허 방 안쪽 (왼쪽 위 폐허 구역)
            default: return new Vector2(-40.5f, 44.5f); // 폐허 방 안쪽
        }
    }

    // 벽 하나 사이에 두고 반대편에 적 배치 (실제 속도)
    public static string WallSplit(int scenario)
    {
        Application.runInBackground = true;
        foreach (var ws in Object.FindObjectsByType<WaveSystem>()) ws.enabled = false;
        foreach (var e in Object.FindObjectsByType<Enemy>()) Object.Destroy(e.gameObject);
        var player = GameObject.FindWithTag("Player");
        player.GetComponent<PlayerMovement>().enabled = false;
        var ph = player.GetComponent<PlayerHealth>(); if (ph != null) ph.enabled = false;
        player.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;

        Vector2 spot, enemyBase, along;
        switch (scenario)
        {
            case 0: spot = new Vector2(-57.4f, 20.5f); enemyBase = new Vector2(-61f, 20.5f); along = Vector2.up; break;     // 공장 서쪽 벽
            case 1: spot = new Vector2(39.6f, 48.5f); enemyBase = new Vector2(36f, 48.5f); along = Vector2.up; break;      // 연구소 서쪽 벽
            case 2: spot = new Vector2(16f, 58.5f); enemyBase = new Vector2(16f, 62f); along = Vector2.right; break;      // 공원 북쪽(문 근처)
            default: spot = new Vector2(-48.5f, 26.4f); enemyBase = new Vector2(-48.5f, 29.5f); along = Vector2.right; break; // 공장 북쪽 벽
        }
        Teleport(spot);
        var prefabs = new[] {
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Goblin.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Enemy/Zombie1.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Skeleton.prefab"),
        };
        int n = 0;
        for (int i = -3; i <= 3; i++)
        {
            var go = Object.Instantiate(prefabs[n % prefabs.Length], enemyBase + along * (i * 1.2f), Quaternion.identity);
            go.name = $"NavTest_{n}_{go.GetComponent<Enemy>().moveSpeed}";
            var en = go.GetComponent<Enemy>();
            en.SetChaseTarget(player.transform);
            en.attackDamage = 0f;
            n++;
        }
        return $"wall split {scenario}: player {spot}, enemies {n}";
    }

    public static string Setup(int scenario)
    {
        Application.runInBackground = true;
        foreach (var ws in Object.FindObjectsByType<WaveSystem>()) ws.enabled = false;
        foreach (var e in Object.FindObjectsByType<Enemy>()) Object.Destroy(e.gameObject);

        var player = GameObject.FindWithTag("Player");
        player.GetComponent<PlayerMovement>().enabled = false;
        var ph = player.GetComponent<PlayerHealth>();
        if (ph != null) ph.enabled = false;

        Vector2 spot = PlayerSpot(scenario);
        Teleport(spot);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Enemy/Zombie1.prefab");
        int mask = LayerMask.GetMask("BuildingWall", "MapBounds");
        string log = $"scenario {scenario} player at {spot}\n";
        int n = 0;
        for (int i = 0; i < 12; i++)
        {
            float ang = i * 30f * Mathf.Deg2Rad;
            for (float r = 22f; r >= 8f; r -= 2f)
            {
                Vector2 p = spot + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                if (!CityMap.Instance.Contains(p) || Physics2D.OverlapCircle(p, 0.5f, mask) != null) continue;
                var go = Object.Instantiate(prefab, p, Quaternion.identity);
                go.name = $"NavTest_{i}";
                var en = go.GetComponent<Enemy>();
                en.SetChaseTarget(player.transform);
                en.attackDamage = 0f;
                en.moveSpeed = 3f;
                n++;
                break;
            }
        }
        return log + $"spawned {n}";
    }

    public static string Check()
    {
        var player = GameObject.FindWithTag("Player");
        Vector2 pp = player.transform.position;
        string log = $"t={Time.time:F1} player {pp}\n";
        int reached = 0, total = 0;
        foreach (var e in Object.FindObjectsByType<Enemy>())
        {
            if (!e.name.StartsWith("NavTest_")) continue;
            total++;
            float d = Vector2.Distance(e.transform.position, pp);
            if (d < 1.5f) reached++;
            else log += $"  {e.name} at {(Vector2)e.transform.position} dist {d:F1}\n";
        }
        return log + $"reached {reached}/{total}";
    }
}
