using System.Reflection;
using UnityEngine;

public static class VisualTest
{
    public static string Setup()
    {
        typeof(StoryPrologue).GetProperty("IsPlaying", BindingFlags.Static | BindingFlags.Public).SetValue(null, false);
        foreach (var p in Object.FindObjectsByType<StoryPrologue>()) Object.Destroy(p);
        foreach (var c in Object.FindObjectsByType<Canvas>())
            if (c.isRootCanvas && c.name.ToLower().Contains("prolog")) Object.Destroy(c.gameObject);
        Time.timeScale = 1f;
        return "ok";
    }

    // 가장 가까운 연습 고블린 쪽으로 아주 느리게 던짐
    public static string SlowThrowAtGoblin(float timeScale)
    {
        var atk = Object.FindAnyObjectByType<PlayerAttack>();
        Enemy best = null; float bd = float.MaxValue;
        foreach (var e in Enemy.ActiveEnemies)
        {
            float d = Vector2.Distance(e.transform.position, atk.transform.position);
            if (d < bd) { bd = d; best = e; }
        }
        Time.timeScale = timeScale;
        Vector2 target = best != null ? (Vector2)best.transform.position : (Vector2)atk.transform.position + Vector2.right * 3f;
        atk.Fire(target);
        return "fired at " + target;
    }

    public static string FireAt(float x, float y, float timeScale)
    {
        Time.timeScale = timeScale;
        Object.FindAnyObjectByType<PlayerAttack>().Fire(new Vector2(x, y));
        return "fired";
    }

    public static string Freeze() { Time.timeScale = 0f; return "frozen"; }
    public static string Resume() { Time.timeScale = 1f; return "resumed"; }
}
