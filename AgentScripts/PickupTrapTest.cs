using UnityEngine;

public static class PickupTrapTest
{
    static void Teleport(Vector2 p)
    {
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        rb.position = p; player.transform.position = p; rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        player.GetComponent<PlayerMovement>().ResetSafePosition();
    }

    static int CountSkeletons()
    {
        int n = 0;
        foreach (var e in Object.FindObjectsByType<Enemy>())
            if (e.name.StartsWith("Skeleton")) n++;
        return n;
    }

    // 연구소 재료 위로 이동
    public static string GrabLab()
    {
        Application.runInBackground = true;
        var sp = MaterialSpawner.Instance;
        foreach (var r in sp.rules)
        {
            if (r.zoneName != "연구소") continue;
            r.alive.RemoveAll(g => g == null);
            if (r.alive.Count == 0) continue;
            Vector2 p = r.alive[0].transform.position;
            Teleport(p);
            return $"skeletons before={CountSkeletons()} grab {r.label} at {p}";
        }
        return "no lab item";
    }

    // 공통 재료(건물 밖) 위로 이동 → 발동하면 안 됨
    public static string GrabCommonOutside()
    {
        var sp = MaterialSpawner.Instance;
        foreach (var r in sp.rules)
        {
            if (!string.IsNullOrEmpty(r.zoneName)) continue;
            r.alive.RemoveAll(g => g == null);
            foreach (var g in r.alive)
            {
                bool inside = false;
                foreach (var z in new[] { "공장", "공원", "경찰서", "연구소" })
                    if (BuildingLayout.IsInside(BuildingLayout.Get(z), g.transform.position)) inside = true;
                if (inside) continue;
                Vector2 p = g.transform.position;
                Teleport(p);
                return $"skeletons before={CountSkeletons()} grab {r.label} at {p}";
            }
        }
        return "no common item";
    }

    public static string Status()
    {
        string s = $"t={Time.time:F1} skeletons={CountSkeletons()}: ";
        foreach (var e in Object.FindObjectsByType<Enemy>())
            if (e.name.StartsWith("Skeleton")) s += e.transform.position + " ";
        return s;
    }
}
