using System.Reflection;
using UnityEngine;

// 던지기 동작을 특정 시점(t초)에 멈춰 놓고 보기 위한 테스트
public static class ThrowPose
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Pose(float dx, float dy, float t)
    {
        Time.timeScale = 0f;
        var anim = Object.FindAnyObjectByType<PlayerAnimation>();
        anim.PlayThrow(new Vector2(dx, dy), 0.06f);
        typeof(PlayerAnimation).GetField("throwTime", F).SetValue(anim, t);
        typeof(PlayerAnimation).GetMethod("UpdateThrow", F).Invoke(anim, null);
        var up = (SpriteRenderer)typeof(PlayerAnimation).GetField("throwVisual", F).GetValue(anim);
        var low = (SpriteRenderer)typeof(PlayerAnimation).GetField("throwLower", F).GetValue(anim);
        return $"t={t} upper={up?.sprite?.name} rot={up?.transform.localEulerAngles.z:0.0} pos={up?.transform.localPosition} lower={(low != null && low.enabled ? low.sprite.name : "off")}";
    }
}
