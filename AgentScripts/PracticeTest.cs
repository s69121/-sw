using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class PracticeTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    // 표적 지시 퀘스트로 건너뛰고 플레이어 옆에 구리 타워를 하나 세움
    public static string Jump()
    {
        var qm = QuestManager.Instance;
        if (qm == null) return "no qm";
        var quests = (QuestDefinition[])typeof(QuestManager).GetField("quests", F).GetValue(qm);
        int idx = System.Array.FindIndex(quests, q => q.type == QuestType.SlowShotEnemy);
        typeof(QuestManager).GetField("questIndex", F).SetValue(qm, idx);
        typeof(QuestManager).GetMethod("BeginCurrentQuest", F).Invoke(qm, null);

        var player = GameObject.FindWithTag("Player").transform;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Tower/CopperTower.prefab");
        Object.Instantiate(prefab, player.position + new Vector3(2f, 1f, 0f), Quaternion.identity);
        return $"quest={qm.CurrentQuest.title} holding={QuestManager.HoldingWaves} timeScale={Time.timeScale} boundary={TutorialBoundary.Active}";
    }

    public static string State()
    {
        var s = $"quest={QuestManager.Instance.CurrentQuest?.title} t={Time.time:F1}\n";
        foreach (var e in Enemy.ActiveEnemies)
            s += $"{e.name} {e.transform.position} hp={e.health}/{e.maxHealth} dummy={TutorialTargetPractice.IsDummy(e)}\n";
        foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include))
            s += $"[all] {e.name} active={e.isActiveAndEnabled} {e.transform.position} hp={e.health} col={(e.GetComponent<Collider2D>() ? e.GetComponent<Collider2D>().enabled.ToString() : "none")}\n";
        foreach (var t in Object.FindObjectsByType<SniperTowe>())
        {
            var tg = typeof(SniperTowe).GetField("target", F).GetValue(t) as Enemy;
            s += $"tower {t.transform.position} target={(tg ? tg.name + tg.transform.position : "null")} timer={t.attackTimer} range={t.attackRange}\n";
        }
        var bp = typeof(QuestManager).GetField("bountyPoints", F).GetValue(QuestManager.Instance);
        return s + "bounty=" + bp;
    }

    public static string SkipPrologue()
    {
        foreach (var p in Object.FindObjectsByType<StoryPrologue>()) Object.Destroy(p);
        return "ok";
    }

    public static string Reload() { UnityEngine.SceneManagement.SceneManager.LoadScene("Alpha"); return "reloading"; }

    public static string AfterReload() =>
        $"quest={QuestManager.Instance?.CurrentQuest?.title} holding={QuestManager.HoldingWaves} boundary={TutorialBoundary.Active}";

    public static string TimeScale() => "ts=" + Time.timeScale;

    public static string KillPrologueCanvas()
    {
        string s = "";
        foreach (var c in Object.FindObjectsByType<Canvas>())
            if (c.isRootCanvas && c.name.ToLower().Contains("prolog")) { s += c.name + ";"; Object.Destroy(c.gameObject); }
        foreach (var c in Object.FindObjectsByType<Canvas>()) if (c.isRootCanvas) s += "\n" + c.name;
        return s;
    }

    // 연습 고블린 3마리에게 둔화탄 맞힌 것으로 처리
    public static string HitAll()
    {
        int n = 0;
        foreach (var e in Enemy.ActiveEnemies.ToArray())
            if (TutorialTargetPractice.IsDummy(e)) { QuestManager.Instance.RecordSlowShot(e); n++; }
        return "hit " + n + " now quest=" + QuestManager.Instance.CurrentQuest?.title;
    }
}
