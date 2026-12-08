using System.Threading.Tasks;
using UnityEngine;

// Play 모드 확인: 프롤로그를 끝내고 M 지도를 열어 '스폰 아이템' 목록 강조를 봄
public static class MapHighlightTest
{
    public static async Task<string> Open()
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
        var m = Object.FindAnyObjectByType<MapUIManager>();
        m.OpenMap();
        await Task.Delay(1200);
        var q = QuestManager.Instance?.CurrentQuest;
        return $"mapOpen={m.IsMapOpen} quest={q?.title} paused={PauseManager.IsPaused}";
    }

    public static string Close()
    {
        var m = Object.FindAnyObjectByType<MapUIManager>();
        m.CloseMap();
        return "closed";
    }
}
