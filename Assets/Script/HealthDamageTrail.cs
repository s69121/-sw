using UnityEngine;

// The front fill changes immediately; only the lost portion remains as a short yellow trail.
public class HealthDamageTrail
{
    public float Health { get; private set; } = 1f;
    public float Trail { get; private set; } = 1f;
    private float start = 1f;
    private float elapsed;

    public void Reset(float ratio)
    {
        Health = Trail = start = Mathf.Clamp01(ratio);
        elapsed = 0f;
    }

    public void Set(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);
        if (Mathf.Approximately(ratio, Health)) return;
        if (ratio < Health)
        {
            start = Mathf.Max(Trail, Health);
            Trail = start;
            elapsed = 0f;
        }
        else
        {
            Trail = Mathf.Max(Trail, ratio);
            start = Trail;
            elapsed = 0f;
        }
        Health = ratio;
    }

    public void Step(float delta, float hold, float duration)
    {
        elapsed += delta;
        float t = Mathf.Clamp01((elapsed - Mathf.Max(0f, hold)) / Mathf.Max(0.01f, duration));
        Trail = Mathf.Max(Health, Mathf.Lerp(start, Health, Mathf.SmoothStep(0f, 1f, t)));
    }
}
