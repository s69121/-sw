using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class BotInspect2
{
    public static string Run()
    {
        var bot = Object.FindAnyObjectByType<AutoPlayBot>();
        var bf = BindingFlags.NonPublic | BindingFlags.Instance;
        var path = (List<Vector2>)typeof(AutoPlayBot).GetField("path", bf).GetValue(bot);
        string mode = (string)typeof(AutoPlayBot).GetField("mode", bf).GetValue(bot);
        var rb = bot.GetComponent<Rigidbody2D>();
        string s = $"pos={rb.position} vel={rb.linearVelocity} type={rb.bodyType} mode={mode} pathCount={path.Count} first={(path.Count > 0 ? path[0].ToString() : "-")} last={(path.Count > 0 ? path[path.Count - 1].ToString() : "-")} timeScale={Time.timeScale} fixedDt={Time.fixedDeltaTime}\n";
        var mv = bot.GetComponent<PlayerMovement>();
        s += $"PlayerMovement enabled={mv.enabled} constraints={rb.constraints} simulated={rb.simulated}";
        return s;
    }
}
