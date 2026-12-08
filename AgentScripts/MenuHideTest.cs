using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Play 모드 확인: 자막 재생 중 지도/인벤토리를 열면 자막이 숨고, 닫으면 이어지는지
public static class MenuHideTest
{
    public static async Task<string> Setup()
    {
        if (!Application.isPlaying) return "not playing";
        if (StoryPrologue.IsPlaying)
        {
            typeof(StoryPrologue).GetProperty("IsPlaying").SetValue(null, false);
            var p = Object.FindAnyObjectByType<StoryPrologue>();
            if (p != null) Object.Destroy(p);
            var c = GameObject.Find("Prologue");
            if (c != null) Object.Destroy(c);
            await Task.Delay(500);
        }
        StorySubtitles.Play(new StoryBook.Scene(new StoryBook.Line
        {
            speaker = "긴급 재난 방송",
            text = "시민 여러분, 지금 즉시 가까운 대피소로 이동해 주십시오.",
            seconds = 30f
        }), true);
        await Task.Delay(1500);
        return $"subtitleVisible={StorySubtitles.IsVisibleOnScreen}";
    }

    public static string Map(bool open)
    {
        var m = Object.FindAnyObjectByType<MapUIManager>();
        if (open) m.OpenMap(); else m.CloseMap();
        return $"mapOpen={m.IsMapOpen}";
    }

    public static string Inventory(bool open)
    {
        var inv = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        var mi = typeof(InventoryUI).GetMethod("SetOpen", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        mi.Invoke(inv, new object[] { open });
        return $"invOpen={inv.IsInventoryOpen}";
    }

    public static string State() => $"busy={StorySubtitles.IsShowing} visible={StorySubtitles.IsVisibleOnScreen} paused={PauseManager.IsPaused}";
}
