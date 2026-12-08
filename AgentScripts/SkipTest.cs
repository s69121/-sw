using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

public static class SkipTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static Dictionary<ItemData, int> before;
    static Dictionary<ItemData, int> expected;

    static Dictionary<ItemData, int> Snapshot()
    {
        var d = new Dictionary<ItemData, int>();
        foreach (var s in InventoryManager.Instance.slots)
            if (s != null && s.item != null) d[s.item] = (d.TryGetValue(s.item, out int c) ? c : 0) + s.count;
        return d;
    }

    // 건너뛰기 전: 인벤토리 기록 + 받아야 할 것 계산 (건너뛸 퀘스트 보상 + 시작 구역 바닥 아이템)
    public static string Before()
    {
        var qm = QuestManager.Instance;
        before = Snapshot();
        expected = new Dictionary<ItemData, int>();
        var quests = (QuestDefinition[])typeof(QuestManager).GetField("quests", F).GetValue(qm);
        int idx = (int)typeof(QuestManager).GetField("questIndex", F).GetValue(qm);
        int gate = System.Array.FindIndex(quests, q => q.type == QuestType.QuickPlaceTower);
        var sb = new StringBuilder($"questIndex={idx} gate={gate} canSkip={qm.CanSkipTutorial} holding={QuestManager.HoldingWaves}\n");
        for (int i = idx; i <= gate; i++)
            foreach (var r in quests[i].rewards)
                if (r?.item != null) { Add(r.item, r.amount); sb.AppendLine($"  quest[{i}] {quests[i].title}: {r.item.name} x{r.amount}"); }
        foreach (var p in Object.FindObjectsByType<ItemPickup>())
            if (p.itemData != null && TutorialBoundary.Area.Contains(p.transform.position)) { Add(p.itemData, p.amount); sb.AppendLine($"  floor: {p.itemData.name} x{p.amount}"); }
        return sb.ToString();
    }

    static void Add(ItemData i, int n) => expected[i] = (expected.TryGetValue(i, out int c) ? c : 0) + n;

    public static string ClearPrologueFlag()
    {
        typeof(StoryPrologue).GetProperty("IsPlaying", BindingFlags.Static | BindingFlags.Public).SetValue(null, false);
        return "ok";
    }

    public static string Skip() { QuestManager.Instance.SkipTutorial(); return "skipped"; }

    // 기록 → 건너뛰기 → 1.5초 기다림(보상 지급) → 비교, 한 번에
    public static async System.Threading.Tasks.Task<string> All()
    {
        string a = Before();
        QuestManager.Instance.SkipTutorial();
        float t = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t < 1.5f) await System.Threading.Tasks.Task.Yield();
        return a + "----\n" + After();
    }

    public static string After()
    {
        var after = Snapshot();
        var sb = new StringBuilder($"quest={QuestManager.Instance.CurrentQuest?.title} holding={QuestManager.HoldingWaves} boundary={TutorialBoundary.Active} canSkip={QuestManager.Instance.CanSkipTutorial}\n");
        bool ok = true;
        foreach (var kv in expected)
        {
            int got = (after.TryGetValue(kv.Key, out int a) ? a : 0) - (before.TryGetValue(kv.Key, out int b) ? b : 0);
            bool match = got == kv.Value;
            ok &= match;
            sb.AppendLine($"  {kv.Key.name}: expected +{kv.Value}, got +{got} {(match ? "OK" : "MISMATCH")}");
        }
        sb.AppendLine(ok ? "ALL OK" : "SOME MISSING");
        var floor = 0;
        foreach (var p in Object.FindObjectsByType<ItemPickup>()) if (new Rect(-6, -6, 12, 12).Contains(p.transform.position)) floor++;
        sb.AppendLine("floor items left in start area: " + floor);
        return sb.ToString();
    }

    public static string Ui()
    {
        var sb = new StringBuilder();
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            if (c.name.Contains("Skip")) sb.AppendLine($"{c.name} active={c.gameObject.activeSelf}");
        sb.AppendLine($"ts={Time.timeScale} paused={PauseManager.IsPaused} prologue={StoryPrologue.IsPlaying} dialogue={Object.FindAnyObjectByType<StoryDialogue>() != null} canSkip={QuestManager.Instance?.CanSkipTutorial}");
        return sb.ToString();
    }
}
