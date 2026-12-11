using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public static class AccessRemovedTest
{
    public static async Task<string> Run()
    {
        float end = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < end) await Task.Yield();

        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        int locked = all.Count(t => t.name.StartsWith("Locked "));
        bool key = all.Any(t => t.name == "Factory key" || t.name == "Generator indicator");
        bool journal = all.Any(t => t.name.Contains("연구 일지"));
        bool prompt = all.Any(t => t.name == "City access prompt");

        // 공장·연구소 문 칸에 벽 충돌체가 있는지 (있으면 못 들어감)
        var map = CityMap.Instance;
        int wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer);
        string Door(string zone, Vector2 cell)
        {
            Rect r = map.zones.Find(z => z.name == zone).rect;
            return Physics2D.OverlapBox(cell, Vector2.one * 0.5f, 0f, wallMask) == null ? "열림" : "막힘";
        }
        // 공장 정문(아래 셔터) / 연구소 정문(아래 가운데)
        Rect f = map.zones.Find(z => z.name == "공장").rect, l = map.zones.Find(z => z.name == "연구소").rect;
        return $"잠긴문={locked} 열쇠/발전기표시={key} 연구일지={journal} F안내창={prompt} | " +
               $"공장 정문={Door("공장", new Vector2(f.xMin + 11.5f, f.yMin + 0.5f))} 연구소 정문={Door("연구소", new Vector2(l.xMin + 9.5f, l.yMin + 0.5f))}";
    }
}
