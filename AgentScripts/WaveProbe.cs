using System.Reflection;
using System.Text;

var ws = Object.FindFirstObjectByType<WaveSystem>();
if (ws == null) return "WaveSystem 없음";
var sb = new StringBuilder();
var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
foreach (var name in new[] { "w", "midBossDefeated", "phaseEndTime", "waveStartTime" })
{
    var f = typeof(WaveSystem).GetField(name, flags);
    sb.AppendLine($"{name} = {(f != null ? f.GetValue(ws) : "(없음)")}");
}
foreach (var name in new[] { "Phase", "IsCleared", "IsGameOver", "BossSpawnedThisWave", "FinalBossSpawned", "AliveCount", "WaveElapsed", "PhaseRemaining" })
{
    var p = typeof(WaveSystem).GetProperty(name, flags);
    sb.AppendLine($"{name} = {(p != null ? p.GetValue(ws) : "(없음)")}");
}
sb.AppendLine($"Time.time = {Time.time}, timeScale = {Time.timeScale}");
var enemies = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None);
sb.AppendLine($"Enemy 오브젝트 수 = {enemies.Length}");
foreach (var e in enemies)
{
    if (e.IsMidBoss || e.IsFinalBoss || enemies.Length <= 15)
        sb.AppendLine($" - {e.name} hp={e.health} midBoss={e.IsMidBoss} active={e.gameObject.activeInHierarchy} pos={e.transform.position}");
}
return sb.ToString();
