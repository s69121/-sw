using System.Reflection;
using UnityEngine;

public static class StuckDebug
{
    public static string Run()
    {
        var player = GameObject.FindWithTag("Player");
        string log = "";
        var bf = BindingFlags.NonPublic | BindingFlags.Instance;
        var nav = typeof(EnemyNavigator);
        var sbf = BindingFlags.NonPublic | BindingFlags.Static;
        var playerField = nav.GetField("playerField", sbf).GetValue(null);
        var leftField = nav.GetField("leftField", sbf).GetValue(null);
        var rightField = nav.GetField("rightField", sbf).GetValue(null);
        var fieldType = nav.GetNestedType("Field", BindingFlags.NonPublic);
        var distF = fieldType.GetField("dist"); var tgtF = fieldType.GetField("targetCell"); var validF = fieldType.GetField("valid");
        int width = (int)nav.GetField("width", sbf).GetValue(null);
        Vector2 origin = (Vector2)nav.GetField("origin", sbf).GetValue(null);
        bool[] blocked = (bool[])nav.GetField("blocked", sbf).GetValue(null);
        string F(object f) { int t = (int)tgtF.GetValue(f); return $"valid={validF.GetValue(f)} target=({t % width},{t / width}) world=({origin.x + t % width + 0.5f},{origin.y + t / width + 0.5f})"; }
        log += $"origin={origin} player={F(playerField)} left={F(leftField)} right={F(rightField)}\n";

        foreach (var e in Object.FindObjectsByType<Enemy>())
        {
            if (!e.name.StartsWith("NavTest_5")) continue;
            Vector2 p = e.transform.position;
            int side = (int)typeof(Enemy).GetField("flankSide", bf).GetValue(e);
            Vector3 wp = (Vector3)typeof(Enemy).GetField("navWaypoint", bf).GetValue(e);
            int cx = Mathf.FloorToInt(p.x - origin.x), cy = Mathf.FloorToInt(p.y - origin.y);
            int c = cx + cy * width;
            int[] pd = (int[])distF.GetValue(playerField);
            log += $"{e.name} pos={p} cell=({cx},{cy}) blocked={blocked[c]} flankSide={side} waypoint={wp} playerDist={pd[c]}\n";
            foreach (var f in new[] { leftField, rightField })
            {
                int[] d = (int[])distF.GetValue(f);
                log += $"   sideDist={d[c]}\n";
            }
            // 주변 3x3 칸 정보
            for (int oy = 1; oy >= -1; oy--)
            {
                log += "   ";
                for (int ox = -1; ox <= 1; ox++)
                {
                    int n = (cx + ox) + (cy + oy) * width;
                    log += blocked[n] ? "  ## " : $"{pd[n],4} ";
                }
                log += "\n";
            }
        }
        return log;
    }
}
