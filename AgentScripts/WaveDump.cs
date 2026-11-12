using System.Text;
using UnityEngine;

public static class WaveDump
{
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var ws in Object.FindObjectsByType<WaveSystem>(FindObjectsInactive.Include))
        {
            sb.AppendLine($"{ws.name} enabled={ws.enabled} active={ws.gameObject.activeInHierarchy} duration={ws.waveDurationSeconds} interval={ws.spawnIntervalSeconds} delay={ws.waveDelay} player={(ws.playerTarget != null)}");
            for (int w = 0; w < ws.waves.Length; w++)
            {
                sb.Append($"  wave{w + 1} delay={ws.waves[w].waveDelay}: ");
                foreach (var m in ws.waves[w].monster)
                {
                    var e = m.enemyPrefab != null ? m.enemyPrefab.GetComponent<Enemy>() : null;
                    sb.Append($"{(m.enemyPrefab != null ? m.enemyPrefab.name : "null")}x{m.EnemyCount}");
                    if (e != null) sb.Append($"(hp{e.health} spd{e.moveSpeed} dmg{e.attackDamage})");
                    sb.Append("  ");
                }
                sb.AppendLine();
            }
        }
        var p = Object.FindAnyObjectByType<PlayerHealth>();
        if (p != null) sb.AppendLine("PlayerHealth: " + JsonUtility.ToJson(p));
        return sb.ToString();
    }
}
