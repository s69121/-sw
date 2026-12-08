using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Play 모드 확인: 퀘스트를 '지도에서 아이템 확인하기'로 옮기고 지도를 열어 '설계도 신호' 범례 반짝임을 봄
public static class LegendFlashTest
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "not playing";
        if (StoryPrologue.IsPlaying)
        {
            typeof(StoryPrologue).GetProperty("IsPlaying").SetValue(null, false);
            var p = Object.FindAnyObjectByType<StoryPrologue>();
            if (p != null) Object.Destroy(p);
            var c = GameObject.Find("Prologue");
            if (c != null) Object.Destroy(c);
            await Task.Delay(1500);
        }
        StorySubtitles.Clear();

        var qm = QuestManager.Instance;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var quests = (QuestDefinition[])typeof(QuestManager).GetField("quests", flags).GetValue(qm);
        int idx = System.Array.FindIndex(quests, q => q.type == QuestType.OpenMap);
        typeof(QuestManager).GetField("questIndex", flags).SetValue(qm, idx);
        typeof(QuestManager).GetMethod("BeginCurrentQuest", flags).Invoke(qm, null);
        await Task.Delay(300);

        var m = Object.FindAnyObjectByType<MapUIManager>();
        m.OpenMap();
        await Task.Delay(700);
        return $"quest={qm.CurrentQuest?.title} mapOpen={m.IsMapOpen}";
    }
}
