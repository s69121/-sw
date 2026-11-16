using UnityEngine;

public static class TowerRuleCheck
{
    public static string Run()
    {
        Physics2D.SyncTransforms();
        string s = "";
        foreach (var p in new[] { new Vector2(-58.5f, 20.5f), new Vector2(-48.5f, 26.5f), new Vector2(-15.5f, -15.5f), new Vector2(-15.5f, -21.5f), new Vector2(70f, 0f) })
            s += $"{p}: {(TowerPlacementRules.CanPlace(p, out string r) ? "설치 가능" : "불가 - " + r)}\n";
        return s;
    }
}
