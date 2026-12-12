using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Play Mode에서: 튜토리얼 건너뛰기 → 공장 경계에서 진입 → 포탈 파괴 → 습격 처치 → 안정화/마왕 약화 수 확인
public static class SiegeLinkTest
{
    static StringBuilder log;
    static void L(string s) { log.AppendLine(s); Debug.Log("[SiegeLinkTest] " + s); }

    static string Urgent()
    {
        var qm = QuestManager.Instance;
        var f = typeof(QuestManager).GetField("urgentShown", BindingFlags.NonPublic | BindingFlags.Instance);
        return (f?.GetValue(qm) as string ?? "(none)").Replace("\n", " | ");
    }

    public static string State()
    {
        log = new StringBuilder();
        var w = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        var t = SurvivalTimeManager.Instance;
        if (w != null) L($"waveObj={w.gameObject.name} active={w.gameObject.activeInHierarchy} enabled={w.enabled} paused={PauseManager.IsPaused} ts={Time.timeScale} prologue? enemies={Enemy.ActiveEnemies.Count}");
        L($"wave phase={w?.Phase} wave={w?.CurrentWave} active={w?.IsWaveActive} timeStarted={t?.HasStarted} night={t?.IsNight} total={t?.TotalRemaining:0} phaseLen={t?.phaseDuration}");
        L("hold=" + QuestManager.HoldingWaves + " quest=" + QuestManager.Instance?.CurrentQuest?.title);
        L("urgent=" + Urgent());
        return log.ToString();
    }

    public static async Task<string> Run(string zone)
    {
        log = new StringBuilder();
        var qm = QuestManager.Instance;
        var siege = PortalSiegeManager.Instance;
        if (qm == null || siege == null) return "missing qm/siege";
        // 프롤로그 등 일시정지 강제 해제 (테스트용)
        var owners = (System.Collections.Generic.HashSet<object>)typeof(PauseManager)
            .GetField("owners", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (var o in new System.Collections.Generic.List<object>(owners)) { L("release pause: " + o); PauseManager.Release(o); }
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.name.Contains("Prologue")) Object.Destroy(c.gameObject);
        if (QuestManager.HoldingWaves) qm.SkipTutorial();
        await Task.Delay(500);

        var player = Object.FindAnyObjectByType<PlayerMovement>();
        var field = typeof(PortalSiegeManager).GetField(zone == "경찰서" ? "police" : zone == "공장" ? "factory" : "lab");
        var area = (PortalSiegeManager.Area)field.GetValue(siege);
        // 경계 바로 바깥 (아래쪽 가운데)
        Vector2 outside = new Vector2(area.bounds.center.x, area.bounds.yMin - 1f);
        player.transform.position = outside;
        player.GetComponent<Rigidbody2D>().position = outside;
        await Task.Delay(300);
        L("near boundary: " + siege.TryGetBoundary(outside, out string z) + " " + z);
        L("prompt next effect: " + qm.NextStabilizeEffect);
        bool entered = siege.Enter(player);
        L("entered=" + entered + " locked=" + siege.IsBoundaryLocked + " questActive=" + qm.IsPortalActive(zone));
        await Task.Delay(800);
        L("urgent=" + Urgent());
        L("tip=" + qm.CurrentPortalTip);

        // 밖으로 나가려 해 보기
        Vector2 inside = player.transform.position;
        Vector2 tryOut = siege.Restrict(inside, new Vector2(area.bounds.center.x, area.bounds.yMin - 5f));
        L($"exit attempt clamped to y={tryOut.y:0.0} (bound yMin={area.bounds.yMin})");

        // 포탈 파괴
        Transform portal = siege.PortalOf(zone);
        var pe = portal.GetComponent<Enemy>();
        var dmg = typeof(Enemy).GetMethod("TakeDamage", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(float) }, null);
        L("portal hp=" + pe.health + " takeDamage=" + (dmg != null));
        for (int i = 0; i < 50 && pe != null && pe.health > 0; i++) { dmg?.Invoke(pe, new object[] { 1000f }); await Task.Delay(50); }
        await Task.Delay(1000);
        L("second=" + siege.IsSecondStage + " remaining=" + siege.RemainingAttackers);
        L("urgent=" + Urgent());

        // 습격 적 처치 (나오는 대로)
        for (int round = 0; round < 120 && siege.IsBoundaryLocked; round++)
        {
            foreach (var e in Enemy.ActiveEnemies.ToArray())
                if (e != null && !e.IsPortal && !e.IsFinalBoss && e.health > 0) dmg?.Invoke(e, new object[] { 99999f });
            await Task.Delay(500);
            if (round == 6) L("mid urgent=" + Urgent());
        }
        await Task.Delay(1200);
        L("locked after=" + siege.IsBoundaryLocked + " captured=" + qm.IsPortalCaptured(zone) +
          " stabilized=" + qm.StabilizedCount + " timeCaptured=" + SurvivalTimeManager.Instance?.CapturedZoneCount);
        L("urgent=" + Urgent());
        return log.ToString();
    }
}
