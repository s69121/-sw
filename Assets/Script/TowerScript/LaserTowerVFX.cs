using UnityEngine;

// Uses shared, unlit sprite assets; no runtime materials or textures are allocated.
public sealed class LaserTowerVFX : MonoBehaviour
{
    public SpriteRenderer beam;
    public SpriteRenderer core;
    public SpriteRenderer glow;
    public SpriteRenderer muzzle;
    public SpriteRenderer chargeRing;
    public SpriteRenderer endFlash;
    public SpriteRenderer head;

    private float elapsed;
    private float duration;
    private bool firing;
    private float width;
    private float length;
    private Vector2 origin;

    public void Charge(Vector2 start, float range, float beamWidth, float progress)
    {
        firing = false;
        origin = start;
        length = range;
        width = beamWidth;
        progress = Mathf.Clamp01(progress);
        Hide(core); Hide(endFlash);
        // Thin targeting trace, growing energy at the muzzle, and a contracting ring.
        Place(beam, start + (Vector2)transform.up * range * 0.5f, 0.025f, range,
            new Color(0.2f, 0.85f, 1f, 0.12f + progress * 0.25f));
        Place(glow, start, 0.25f + progress * 0.5f, 0.25f + progress * 0.5f,
            new Color(0f, 0.8f, 1f, 0.18f + progress * 0.3f));
        Place(muzzle, start, 0.12f + progress * 0.35f, 0.12f + progress * 0.35f,
            new Color(0.5f, 1f, 1f, 0.35f + progress * 0.65f));
        float ringSize = Mathf.Lerp(0.9f, 0.3f, progress);
        Place(chargeRing, start, ringSize, ringSize, new Color(0.15f, 0.9f, 1f, 0.25f + progress * 0.65f));
        if (head != null) head.color = Color.Lerp(Color.white, new Color(0.65f, 1f, 1f), progress * 0.6f);
    }

    public void Fire(Vector2 start, float range, float beamWidth, float seconds)
    {
        origin = start; length = range; width = beamWidth;
        elapsed = 0f;
        duration = Mathf.Max(0.01f, seconds);
        firing = true;
        Hide(chargeRing);
        DrawPulse();
    }

    public void Tick(float deltaTime)
    {
        if (!firing) return;
        elapsed += Mathf.Max(0f, deltaTime);
        if (elapsed >= duration) { Stop(); return; }
        DrawPulse();
    }

    private void DrawPulse()
    {
        float t = Mathf.Clamp01(elapsed / duration);
        float fade = 1f - t * t;
        float pulse = 0.94f + 0.06f * Mathf.Sin(t * 75f);
        Vector2 center = origin + (Vector2)transform.up * length * 0.5f;
        Place(beam, center, width, length, new Color(0.05f, 0.85f, 1f, fade * 0.95f));
        Place(core, center, width * 0.26f * pulse, length,
            new Color(0.85f, 1f, 1f, fade));
        Place(glow, center, width * 1.8f, length,
            new Color(0f, 0.65f, 1f, fade * 0.3f));
        float flashSize = Mathf.Lerp(width * 1.7f, width * 0.6f, t);
        Place(muzzle, origin, flashSize, flashSize, new Color(0.65f, 1f, 1f, fade));
        Place(endFlash, origin + (Vector2)transform.up * length, width * 0.8f, width * 0.45f,
            new Color(0.25f, 0.95f, 1f, fade * 0.65f));
        if (head != null) head.color = Color.Lerp(Color.white, new Color(0.7f, 1f, 1f), fade * 0.35f);
    }

    private static void Place(SpriteRenderer renderer, Vector2 center, float x, float y, Color color)
    {
        if (renderer == null || renderer.sprite == null) return;
        Bounds bounds = renderer.sprite.bounds;
        Vector3 scale = new Vector3(x / Mathf.Max(0.001f, bounds.size.x), y / Mathf.Max(0.001f, bounds.size.y), 1f);
        renderer.transform.localScale = scale;
        Vector3 localCenter = renderer.transform.parent.InverseTransformPoint(new Vector3(center.x, center.y, renderer.transform.parent.position.z));
        renderer.transform.localPosition = localCenter - Vector3.Scale(bounds.center, scale);
        renderer.color = color;
        renderer.enabled = true;
    }

    private static void Hide(SpriteRenderer renderer) { if (renderer != null) renderer.enabled = false; }

    public void Stop()
    {
        firing = false;
        Hide(beam); Hide(core); Hide(glow); Hide(muzzle); Hide(chargeRing); Hide(endFlash);
        if (head != null) head.color = Color.white;
    }

    private void OnDisable() { Stop(); }
}
