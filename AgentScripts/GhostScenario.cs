using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class GhostScenario
{
    public static string Setup(int count)
    {
        Application.runInBackground = true;
        foreach (var ws in Object.FindObjectsByType<WaveSystem>()) ws.enabled = false;
        foreach (var e in Object.FindObjectsByType<Enemy>()) Object.Destroy(e.gameObject);
        var bot = Object.FindAnyObjectByType<AutoPlayBot>();
        // 거점에 철 타워 3개
        var iron = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Tower/IronTower.prefab");
        var slots = (Vector2[])typeof(AutoPlayBot).GetField("towerSlots").GetValue(bot);
        var myTowers = (System.Collections.Generic.List<GameObject>)typeof(AutoPlayBot).GetField("myTowers", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bot);
        for (int i = 0; i < 3; i++) myTowers.Add(Object.Instantiate(iron, slots[i * 2], Quaternion.identity));
        var ghost = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Ghost.prefab");
        var player = GameObject.FindWithTag("Player");
        for (int i = 0; i < count; i++)
        {
            var g = Object.Instantiate(ghost, (Vector2)player.transform.position + new Vector2(8f + i, 3f), Quaternion.identity);
            g.name = "TestGhost" + i;
            g.GetComponent<Enemy>().SetChaseTarget(player.transform);
        }
        return "ok";
    }

    public static string Status()
    {
        var player = GameObject.FindWithTag("Player");
        string s = $"t={Time.time:F0} hp={player.GetComponent<PlayerHealth>().CurrentHealth:F0} ";
        foreach (var e in Object.FindObjectsByType<Enemy>())
            s += $"{e.name} hp={e.health:F0} d={Vector2.Distance(e.transform.position, player.transform.position):F1} vis={e.IsTargetable} | ";
        var bot = Object.FindAnyObjectByType<AutoPlayBot>();
        s += "mode=" + typeof(AutoPlayBot).GetField("mode", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bot);
        return s;
    }
}
