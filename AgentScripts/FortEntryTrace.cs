using UnityEngine;

// 거점 안 플레이어에게 오는 적들이 어디로 들어오는지: 각 적의 현재 위치가 거점 구역 안인지 + 입구 근처 통과 여부
public static class FortEntryTrace
{
    public static string Run()
    {
        var map = CityMap.Instance;
        string s = "";
        foreach (var e in Object.FindObjectsByType<Enemy>())
        {
            if (!e.name.StartsWith("NavTest_")) continue;
            Vector2 p = e.transform.position;
            var z = map.GetZone(p);
            s += $"{e.name}:{(z != null ? z.name : "-")}({p.x:F1},{p.y:F1}) ";
        }
        return s;
    }
}
