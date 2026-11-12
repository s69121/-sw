using UnityEngine;

public static class RecipeDump
{
    public static string Run()
    {
        var c = Object.FindAnyObjectByType<Crafting>(FindObjectsInactive.Include);
        if (c == null || c.recipes == null) return "no crafting";
        string s = "";
        foreach (var r in c.recipes)
        {
            if (r == null) continue;
            s += UnityEditor.EditorJsonUtility.ToJson(r) + "\n";
        }
        var ws = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        s += $"\nWaveSystem: playerTarget={(ws.playerTarget ? ws.playerTarget.name : "null")} baseHealth={(ws.baseHealth ? ws.baseHealth.name : "null")} duration={ws.waveDurationSeconds} interval={ws.spawnIntervalSeconds} delay={ws.waveDelay}\n";
        for (int i = 0; i < ws.waves.Length; i++)
        {
            s += $"W{i + 1} delay={ws.waves[i].waveDelay}: ";
            foreach (var m in ws.waves[i].monster) s += $"{(m.enemyPrefab ? m.enemyPrefab.name : "null")}x{m.EnemyCount} ";
            s += "\n";
        }
        return s;
    }
}
