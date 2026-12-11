using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// 플레이 모드: 경찰서 진입 → 거인 처치(안정화 1개째) → 긴급 퀘스트 글 / 방송 자막 / M 지도 목록 확인
public static class StabilizeTest
{
    static async Task Wait(float sec)
    {
        float end = Time.realtimeSinceStartup + sec;
        while (Time.realtimeSinceStartup < end) await Task.Yield();
    }

    static string Urgent(QuestManager qm) =>
        (string)typeof(QuestManager).GetField("urgentShown", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(qm) ?? "(없음)";

    static string Subs()
    {
        var inst = typeof(StorySubtitles).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
        if (inst == null) return "(자막 없음)";
        var q = (IEnumerable)typeof(StorySubtitles).GetField("queue", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(inst);
        return string.Join(" / ", q.Cast<StoryBook.Line>().Select(l => l.speaker + ": " + l.text));
    }

    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var qm = QuestManager.Instance;
        var player = GameObject.FindWithTag("Player");
        if (qm == null || player == null) return "플레이 모드 아님";

        var owners = (IEnumerable)typeof(PauseManager).GetField("owners", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (var o in owners.Cast<object>().ToList()) PauseManager.Release(o);
        var pro = GameObject.Find("Prologue");
        if (pro != null) Object.Destroy(pro);
        var tb = Object.FindAnyObjectByType<TutorialBoundary>();
        if (tb != null) tb.enabled = false;
        StorySubtitles.Clear();

        Rect police = CityMap.Instance.zones.Find(z => z.name == "경찰서").rect;
        for (int k = 0; k < 30; k++)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = police.center;
            player.transform.position = police.center;
            await Task.Yield();
        }
        await Wait(0.5f);
        sb.AppendLine("[진입] " + Urgent(qm).Replace("\n", " | "));

        qm.RecordEnemyDefeat(qm.Portals.First(p => p.zoneName == "경찰서").bosses[0]);
        await Wait(1f);
        sb.AppendLine("[안정화] " + Urgent(qm).Replace("\n", " | "));
        sb.AppendLine("[방송 대기열] " + Subs());
        sb.AppendLine($"[상태] 안정화 수={qm.StabilizedCount} 경찰서 순서={qm.StabilizeOrder("경찰서")}");

        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        if (!ui.IsMapOpen) typeof(MapUIManager).GetMethod("ToggleMap", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, null);
        await Wait(1f);
        var list = ui.mapPanel.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Stabilize List");
        sb.AppendLine("[지도 목록] " + (list == null ? "없음" : string.Join(" / ", list.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text))));
        return sb.ToString();
    }
}
