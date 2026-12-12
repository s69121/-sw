using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// 플레이 모드에서 M 지도를 열어 위험도 해골 확인
public static class MapDangerTest
{
    static async Task Wait(float sec)
    {
        float end = Time.realtimeSinceStartup + sec;
        while (Time.realtimeSinceStartup < end) await Task.Yield();
    }

    public static async Task<string> Run()
    {
        var owners = (IEnumerable)typeof(PauseManager).GetField("owners", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (var o in owners.Cast<object>().ToList()) PauseManager.Release(o);
        StorySubtitles.Clear();
        // 화면을 덮는 프롤로그 캔버스 치우기 (테스트용)
        var pro = GameObject.Find("Prologue");
        if (pro != null) Object.Destroy(pro);
        foreach (var sp in Object.FindObjectsByType<StoryPrologue>(FindObjectsSortMode.None)) sp.StopAllCoroutines();
        await Wait(0.5f);

        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        if (ui == null) return "MapUIManager 없음";
        if (!ui.IsMapOpen) typeof(MapUIManager).GetMethod("ToggleMap", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, null);
        await Wait(1f);

        var badges = ui.mapPanel.GetComponentsInChildren<RectTransform>(true).Where(r => r.name == "Danger Badge").ToList();
        return $"mapOpen={ui.IsMapOpen} badges={badges.Count}: " +
               string.Join(", ", badges.Select(b => $"{b.childCount}해골@{b.anchoredPosition} active={b.gameObject.activeInHierarchy}"));
    }
}
