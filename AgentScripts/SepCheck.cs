using UnityEngine;

public static class SepCheck
{
    public static string Run()
    {
        string s = "";
        // 타워 설치 규칙
        s += $"tower on wall (bunker wall -24.5,15.5): {TowerPlacementRules.CanPlace(new Vector2(-23.5f, 15.5f), out string r1)} {r1}\n";
        s += $"tower on prop (fountain -15.5,-15.5): {TowerPlacementRules.CanPlace(new Vector2(-15.5f, -15.5f), out string r2)} {r2}\n";
        s += $"tower on open ground (-15.5,-21.5): {TowerPlacementRules.CanPlace(new Vector2(-15.5f, -21.5f), out string r3)} {r3}\n";
        // 적 간격
        var list = Object.FindObjectsByType<Enemy>();
        float minD = float.MaxValue; int overlapping = 0;
        for (int i = 0; i < list.Length; i++)
            for (int j = i + 1; j < list.Length; j++)
            {
                float d = Vector2.Distance(list[i].transform.position, list[j].transform.position);
                minD = Mathf.Min(minD, d);
                if (d < 0.3f) overlapping++;
            }
        s += $"enemies={list.Length} minPairDist={minD:F2} pairs closer than 0.3={overlapping}\n";
        foreach (var e in list) s += $"({e.transform.position.x:F1},{e.transform.position.y:F1}) ";
        return s;
    }
}
