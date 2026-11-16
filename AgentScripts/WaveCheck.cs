using UnityEngine;

public static class WaveCheck
{
    public static string Run()
    {
        var w = Object.FindAnyObjectByType<WaveSystem>();
        var cam = Camera.main;
        string vig = cam == null ? "no camera" : (cam.GetComponent<PlayerVignette>() != null && cam.GetComponent<PlayerVignette>().enabled ? "vignette ON" : "vignette OFF");
        if (w == null) return "no WaveSystem, " + vig;
        return $"phase={w.Phase} wave={w.CurrentWave}/{w.TotalWaves} alive={w.AliveCount} clearOnEnd={w.clearEnemiesOnWaveEnd} {vig}";
    }
}
