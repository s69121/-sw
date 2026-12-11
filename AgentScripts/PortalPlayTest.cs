using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class PortalPlayTest
{
    static string Urgent(QuestManager qm) =>
        (string)typeof(QuestManager).GetField("urgentShown", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(qm) ?? "(없음)";

    static async Task Wait(float sec)
    {
        float end = Time.realtimeSinceStartup + sec;
        while (Time.realtimeSinceStartup < end) await Task.Yield();
    }

    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var qm = QuestManager.Instance;
        var player = GameObject.FindWithTag("Player");
        if (qm == null || player == null) return "QuestManager/Player 없음 (플레이 모드인지 확인)";

        string started = null, captured = null;
        QuestManager.PortalQuestStarted += p => started = p.zoneName;
        QuestManager.PortalCaptured += p => captured = p.zoneName;

        await Wait(1f);
        sb.AppendLine("시작 직후: " + Urgent(qm));

        // 경찰서 구역 가운데로 순간이동
        Rect police = CityMap.Instance.zones.Find(z => z.name == "경찰서").rect;
        // 프롤로그 등 멈춤 해제 (테스트용)
        var owners = (System.Collections.IEnumerable)typeof(PauseManager).GetField("owners", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (var o in new System.Collections.Generic.List<object>(System.Linq.Enumerable.Cast<object>(owners))) PauseManager.Release(o);
        var tb = Object.FindAnyObjectByType<TutorialBoundary>();
        if (tb != null) tb.enabled = false;
        for (int k = 0; k < 30; k++)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = police.center;
            player.transform.position = police.center;
            await Task.Yield();
        }
        await Wait(0.5f);
        sb.AppendLine($"paused={PauseManager.IsPaused} timeScale={Time.timeScale} qmEnabled={qm.isActiveAndEnabled} pos={player.transform.position} zone={police}");
        var prog = (System.Array)typeof(QuestManager).GetField("portalProgress", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(qm);
        var tr = typeof(QuestManager).GetField("tracker", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(qm);
        sb.AppendLine($"progress={prog.Length} active={qm.IsPortalActive("경찰서")} captured={qm.IsPortalCaptured("경찰서")} tracker={(tr != null)} frame={Time.frameCount}");
        sb.AppendLine($"경찰서 진입 → 이벤트={started}, 표시: {Urgent(qm)}");
        sb.AppendLine("TIP: " + qm.CurrentPortalTip);

        // 거인 처치 흉내 (프리팹 Enemy를 그대로 전달)
        var portal = qm.Portals[0];
        qm.RecordEnemyDefeat(portal.bosses[0]);
        await Wait(0.5f);
        sb.AppendLine($"거인 처치 → 탈환 이벤트={captured}, 표시: {Urgent(qm)}");
        return sb.ToString();
    }
}
