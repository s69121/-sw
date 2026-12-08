using System.Threading.Tasks;
using UnityEngine;

public static class ThrowTest
{
    public static string Skip()
    {
        foreach (var p in Object.FindObjectsByType<StoryPrologue>()) Object.Destroy(p);
        foreach (var c in Object.FindObjectsByType<Canvas>())
            if (c.isRootCanvas && c.name.ToLower().Contains("prolog")) Object.Destroy(c.gameObject);
        return "ok";
    }

    // dx,dy 諛⑺뼢?쇰줈 ?섍퀬 ms ?ㅼ뿉 ?쒓컙 硫덉땄 (李띿? ??Resume)
    public static async Task<string> FireAndFreeze(float dx, float dy, int ms)
    {
        Time.timeScale = 1f;
        var atk = Object.FindAnyObjectByType<PlayerAttack>();
        var p = atk.transform.position;
        atk.Fire((Vector2)p + new Vector2(dx, dy));
        await Task.Delay(ms);
        Time.timeScale = 0f;
        var anim = atk.GetComponent<PlayerAnimation>();
        var v = anim.ThrowVisual;
        return v != null ? $"pose pos={v.transform.position - p} rot={v.transform.eulerAngles.z:F1} scale={v.transform.localScale}" : "no pose (ended)";
    }

    public static string SlowFire(float dx, float dy)
    {
        Time.timeScale = 0.008f;
        var atk = Object.FindAnyObjectByType<PlayerAttack>();
        atk.Fire((Vector2)atk.transform.position + new Vector2(dx, dy));
        return "fired";
    }

    public static string Pose()
    {
        var atk = Object.FindAnyObjectByType<PlayerAttack>();
        var v = atk.GetComponent<PlayerAnimation>().ThrowVisual;
        return v != null ? $"pose pos={v.transform.position - atk.transform.position} rot={v.transform.eulerAngles.z:F1} scale={v.transform.localScale}" : "no pose";
    }

    public static string Resume() { Time.timeScale = 1f; return "ok"; }
}
