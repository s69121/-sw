using System.Text;
using UnityEditor;
using UnityEngine;

// 읽기 전용: 웨이브별 일반 적 생성 수, 적 1마리당 평균 점수, 웨이브 전체 점수 계산 (씬 수정 없음)
public static class BountyMath
{
    public static string Run()
    {
        var ws = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        var qm = Object.FindAnyObjectByType<QuestManager>(FindObjectsInactive.Include);
        var qso = new SerializedObject(qm);
        float hpp = qso.FindProperty("bountyHealthPerPoint").floatValue;
        int basePts = qso.FindProperty("bountyBasePoints").intValue;
        int step = qso.FindProperty("bountyPointsStep").intValue;
        int upFrom = qso.FindProperty("bountyUpgradeStartAt").intValue;
        int rareStart = qso.FindProperty("bountyRareStartAt").intValue;
        int rareEvery = qso.FindProperty("bountyRareEvery").intValue;
        var wso = new SerializedObject(ws);
        float first = wso.FindProperty("firstWaveDelay") != null ? wso.FindProperty("firstWaveDelay").floatValue : -1f;
        int maxLiving = wso.FindProperty("maxLivingEnemies").intValue;

        var sb = new StringBuilder();
        sb.AppendLine($"hpPerPoint={hpp} base={basePts} step={step} upgradeAt={upFrom} rareStart={rareStart} rareEvery={rareEvery} firstDelay={first} maxLiving={maxLiving}");
        float total = first;
        for (int i = 0; i < ws.waves.Length; i++)
        {
            var w = ws.waves[i];
            float wsum = 0f, avg = 0f;
            var kinds = new StringBuilder();
            string boss = "";
            foreach (var m in w.monster)
            {
                var e = m?.enemyPrefab != null ? m.enemyPrefab.GetComponent<Enemy>() : null;
                if (m == null || !m.enabled || e == null) continue;
                int pts = Mathf.Max(1, Mathf.CeilToInt(e.maxHealth * w.healthMultiplier / Mathf.Max(1f, hpp)));
                if (e.IsMidBoss || e.IsFinalBoss) { boss += $" BOSS {e.name} hp{e.maxHealth} ={pts}pt"; continue; }
                if (m.spawnWeight <= 0f) continue;
                wsum += m.spawnWeight; avg += m.spawnWeight * pts;
                kinds.Append($" {e.name}(hp{e.maxHealth}, {pts}pt, w{m.spawnWeight})");
            }
            avg = wsum > 0f ? avg / wsum : 0f;
            float spawns = w.maxDuration / Mathf.Max(0.1f, w.spawnInterval);
            sb.AppendLine($"W{i + 1} dur={w.maxDuration} interval={w.spawnInterval} delay={w.waveDelay} hpMul={w.healthMultiplier} spawns~{spawns:0} avgPt={avg:0.0} totalPt~{spawns * avg:0}{boss}");
            sb.AppendLine("    " + kinds);
            total += ws.PlannedWaveLength(i);
        }
        sb.AppendLine($"timeline total (to final boss) = {total:0}s = {total / 60f:0.0}min");
        return sb.ToString();
    }
}
