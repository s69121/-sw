using UnityEngine;

public static class CheckMaterialSpawn
{
    public static string Run()
    {
        var sp = MaterialSpawner.Instance;
        if (sp == null) return "no instance (not in play mode?)";
        var map = CityMap.Instance;
        string log = $"interval={sp.spawnInterval} count={sp.spawnCount}\n";
        foreach (var r in sp.rules)
        {
            r.alive.RemoveAll(g => g == null);
            string where = "";
            foreach (var g in r.alive)
            {
                var z = map != null ? map.GetZone(g.transform.position) : null;
                where += (z != null ? z.name : "-") + " ";
            }
            log += $"{r.label}: {r.alive.Count} [{where}] timer={r.timer:F1}\n";
        }
        return log;
    }
}
