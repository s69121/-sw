using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public static class WalkAimTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;

    // 오른쪽으로 걷는 입력을 계속 넣으면서 왼쪽으로 한 번 쏨 → 보는 방향/프레임 변화 기록
    public static async Task<string> Run()
    {
        var atk = Object.FindAnyObjectByType<PlayerAttack>();
        var mv = atk.GetComponent<PlayerMovement>();
        var anim = atk.GetComponent<PlayerAnimation>();
        var fMove = typeof(PlayerMovement).GetField("moveInput", F);
        var fFacing = typeof(PlayerAnimation).GetField("facingDirection", F);
        var fFrame = typeof(PlayerAnimation).GetField("frameIndex", F);
        var sr = atk.GetComponent<SpriteRenderer>();
        var sb = new StringBuilder();
        float start = Time.time;
        bool fired = false;
        string last = "";
        while (Time.time - start < 1.4f)
        {
            fMove.SetValue(mv, new Vector2(1f, 0f));
            if (!fired && Time.time - start > 0.3f) { atk.Fire((Vector2)atk.transform.position + Vector2.left * 3f); fired = true; sb.AppendLine($"-- fire left at {Time.time - start:F2}"); }
            await Task.Yield();
            string now = $"{fFacing.GetValue(anim)} f{fFrame.GetValue(anim)} pose={(anim.ThrowVisual != null)} rootOn={sr.enabled}";
            if (now != last) { sb.AppendLine($"{Time.time - start:F2} {now} sprite={(sr.enabled ? sr.sprite.name : "pose")}"); last = now; }
        }
        fMove.SetValue(mv, Vector2.zero);
        return sb.ToString();
    }
}
