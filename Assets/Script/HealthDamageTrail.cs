using UnityEngine;

// 체력은 즉시 바꾸고 피해 흔적은 잠시 남김.
public class HealthDamageTrail
{
    // 현재 체력 비율과 남아 있는 피해 흔적을 저장함.
    public float Health { get; private set; } = 1f;
    public float Trail { get; private set; } = 1f;
    private float start = 1f;
    private float elapsed;

    // 체력과 피해 흔적을 같은 비율로 초기화함.
    public void Reset(float ratio)
    {
        Health = Trail = start = Mathf.Clamp01(ratio);
        elapsed = 0f;
    }

    // 체력 변화에 맞춰 피해 흔적의 시작점을 갱신함.
    public void Set(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);
        if (Mathf.Approximately(ratio, Health)) return;
        if (ratio < Health)
        {
            start = Mathf.Max(Trail, Health);
            Trail = start;
        }
        else
        {
            Trail = Mathf.Max(Trail, ratio);
            start = Trail;
        }
        Health = ratio;
        elapsed = 0f;
    }

    // 유지 시간이 지난 뒤 피해 흔적을 현재 체력까지 줄임.
    public void Step(float delta, float hold, float duration)
    {
        elapsed += delta;
        float t = Mathf.Clamp01((elapsed - Mathf.Max(0f, hold)) / Mathf.Max(0.01f, duration));
        Trail = Mathf.Max(Health, Mathf.Lerp(start, Health, Mathf.SmoothStep(0f, 1f, t)));
    }
}
