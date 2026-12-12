using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class WaypointTest
{
    static async Task Wait(float sec)
    {
        float end = Time.realtimeSinceStartup + sec;
        while (Time.realtimeSinceStartup < end) await Task.Yield();
    }

    static async Task Teleport(GameObject player, Vector2 p)
    {
        for (int k = 0; k < 20; k++)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = p;
            player.transform.position = p;
            await Task.Yield();
        }
    }

    public static async Task<string> Run(int phase)
    {
        var sb = new StringBuilder();
        var player = GameObject.FindWithTag("Player");
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        var toggle = typeof(MapUIManager).GetMethod("ToggleMap", BindingFlags.NonPublic | BindingFlags.Instance);

        if (phase == 1)
        {
            var owners = (IEnumerable)typeof(PauseManager).GetField("owners", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            foreach (var o in owners.Cast<object>().ToList()) PauseManager.Release(o);
            var pro = GameObject.Find("Prologue");
            if (pro != null) Object.Destroy(pro);
            var tb = Object.FindAnyObjectByType<TutorialBoundary>();
            if (tb != null) tb.enabled = false;
            StorySubtitles.Clear();
            await Teleport(player, Vector2.zero);

            if (!ui.IsMapOpen) toggle.Invoke(ui, null);
            await Wait(0.5f);
            var wp = ui.GetComponent<MapWaypoint>();

            // 클릭 좌표 변환 확인: 연구소 가운데 → 지도 UI → 화면 → 다시 월드
            Rect lab = CityMap.Instance.zones.Find(z => z.name == "연구소").rect;
            var panel = (RectTransform)ui.mapPanel.transform;
            Vector2 local = ui.WorldToMapUI(lab.center) + panel.rect.center;
            Vector3 worldUI = panel.TransformPoint(local);
            Canvas canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, worldUI);
            var tryMouse = typeof(MapWaypoint).GetMethod("TryMouseOnMap", BindingFlags.NonPublic | BindingFlags.Instance);
            object[] args = { screen, null };
            bool ok = (bool)tryMouse.Invoke(wp, args);
            Vector2 back = (Vector2)args[1];
            sb.AppendLine($"연구소 가운데 {lab.center} → 화면 {screen} → 클릭 좌표 {back} (지도 위={ok})");

            // 지도 밖(왼쪽 아이템 목록 쪽) 클릭은 무시되는지
            object[] args2 = { new Vector2(150f, 360f), null };
            sb.AppendLine("왼쪽 아이템 목록 클릭 → 지도 위=" + (bool)tryMouse.Invoke(wp, args2));

            wp.Set(back);
            await Wait(0.3f);
            var pin = ui.mapPanel.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Waypoint Pin");
            sb.AppendLine($"지도 핀 표시={pin != null && pin.gameObject.activeInHierarchy}");
            return sb.ToString();
        }

        if (phase == 2)
        {
            if (ui.IsMapOpen) toggle.Invoke(ui, null);
            await Wait(0.5f);
            var all = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
            var arrow = all.FirstOrDefault(r => r.name == "Waypoint Direction Arrow");
            var mini = all.FirstOrDefault(r => r.name == "Waypoint Mini Pin");
            sb.AppendLine($"지도 닫음 → 화살표={arrow != null && arrow.gameObject.activeInHierarchy} 각도={(arrow != null ? arrow.localEulerAngles.z : -1):0} (연구소는 오른쪽 위 ≈ 45도), 미니맵 핀={mini != null && mini.gameObject.activeInHierarchy} 위치={(mini != null ? mini.anchoredPosition : Vector2.zero)}");
            return sb.ToString();
        }

        // phase 3: 핀 근처 도착 → 자동 지움
        await Teleport(player, MapWaypoint.Point + new Vector2(1f, 0f));
        await Wait(0.5f);
        var arrow2 = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include).FirstOrDefault(r => r.name == "Waypoint Direction Arrow");
        sb.AppendLine($"핀 1칸 옆 도착 → 핀 남음={MapWaypoint.HasWaypoint} 화살표={arrow2 != null && arrow2.gameObject.activeInHierarchy}");
        return sb.ToString();
    }
}
