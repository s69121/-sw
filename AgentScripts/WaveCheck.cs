using UnityEngine;

public static class WaveCheck
{
    public static string Run()
    {
        var w = Object.FindFirstObjectByType<WaveSystem>();
        if (w == null) return "no WaveSystem";
        return $"phase={w.Phase} wave={w.CurrentWave}/{w.TotalWaves} alive={w.AliveCount} remain={w.PhaseRemaining:F1} bossIn={w.FinalBossCountdown:F0}";
    }
}
