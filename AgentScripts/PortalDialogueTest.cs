using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// 플레이 모드에서: 연구소에 들어가 거인 → (대사 없어야 함) → 네크로맨서 → 연구소 합동 대사
public static class PortalDialogueTest
{
    static async Task Wait(float sec)
    {
        float end = Time.realtimeSinceStartup + sec;
        while (Time.realtimeSinceStartup < end) await Task.Yield();
    }

    static string Subtitles()
    {
        var inst = typeof(StorySubtitles).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
        if (inst == null) return $"showing={StorySubtitles.IsShowing} (instance 없음)";
        var q = (IEnumerable)typeof(StorySubtitles).GetField("queue", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(inst);
        var next = string.Join(" / ", q.Cast<StoryBook.Line>().Select(l => l.speaker + ": " + l.text));
        return $"showing={StorySubtitles.IsShowing} 대기열=[{next}]";
    }

    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var qm = QuestManager.Instance;
        var player = GameObject.FindWithTag("Player");
        if (qm == null || player == null) return "플레이 모드 아님";

        var owners = (IEnumerable)typeof(PauseManager).GetField("owners", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (var o in owners.Cast<object>().ToList()) PauseManager.Release(o);
        var tb = Object.FindAnyObjectByType<TutorialBoundary>();
        if (tb != null) tb.enabled = false;
        StorySubtitles.Clear();

        Rect lab = CityMap.Instance.zones.Find(z => z.name == "연구소").rect;
        for (int k = 0; k < 30; k++)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = lab.center;
            player.transform.position = lab.center;
            await Task.Yield();
        }
        await Wait(0.5f);
        sb.AppendLine("연구소 포탈 진행 중: " + qm.IsPortalActive("연구소"));

        var portal = qm.Portals.First(p => p.zoneName == "연구소");
        Enemy giantPrefab = portal.bosses[0], necroPrefab = portal.bosses[1];

        var g = Object.Instantiate(giantPrefab.gameObject, (Vector3)lab.center + new Vector3(3, 0, 0), Quaternion.identity);
        g.GetComponent<Enemy>().QuestSourcePrefab = giantPrefab.gameObject;
        await Wait(1.5f);
        sb.AppendLine("거인만 등장: " + Subtitles());

        var n = Object.Instantiate(necroPrefab.gameObject, (Vector3)lab.center + new Vector3(-3, 0, 0), Quaternion.identity);
        n.GetComponent<Enemy>().QuestSourcePrefab = necroPrefab.gameObject;
        await Wait(1.5f);
        sb.AppendLine("둘 다 등장: " + Subtitles());

        Object.Destroy(g);
        Object.Destroy(n);
        return sb.ToString();
    }
}
