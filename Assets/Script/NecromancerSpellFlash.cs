using UnityEngine;

// Brief magic arc at the staff's strike frame; combat damage remains owned by Enemy.
public class NecromancerSpellFlash : MonoBehaviour
{
    private LineRenderer arc;
    private Material arcMaterial;
    private float elapsed;
    private const float Duration = 0.3f;

    public static void Show(Vector3 origin, Vector3 target, int sortingLayer)
    {
        GameObject effect = new GameObject("Necromancer Spell Strike");
        NecromancerSpellFlash flash = effect.AddComponent<NecromancerSpellFlash>();
        flash.arc = effect.AddComponent<LineRenderer>();
        flash.arcMaterial = new Material(Shader.Find("Sprites/Default"));
        flash.arc.sharedMaterial = flash.arcMaterial;
        flash.arc.useWorldSpace = true;
        flash.arc.positionCount = 4;
        flash.arc.sortingLayerID = sortingLayer;
        flash.arc.sortingOrder = 100;
        // A small upward lash remains visible even when caster and path endpoint overlap.
        if ((target - origin).sqrMagnitude < 0.16f) target = origin + Vector3.up * 0.8f;
        flash.arc.SetPosition(0, origin);
        flash.arc.SetPosition(1, Vector3.Lerp(origin, target, 0.33f) + Vector3.up * 0.2f);
        flash.arc.SetPosition(2, Vector3.Lerp(origin, target, 0.66f) - Vector3.right * 0.1f);
        flash.arc.SetPosition(3, target);
        flash.SetAppearance(1f);
    }

    private void SetAppearance(float alpha)
    {
        arc.startWidth = 0.12f * alpha;
        arc.endWidth = 0.035f * alpha;
        arc.startColor = new Color(0.2f, 1f, 0.45f, alpha);
        arc.endColor = new Color(0.85f, 1f, 0.6f, alpha);
    }

    private void Update()
    {
        if (BossEntranceSequence.IsPlaying) return;
        elapsed += Time.deltaTime;
        if (elapsed >= Duration) { Destroy(gameObject); return; }
        SetAppearance(1f - elapsed / Duration);
    }

    private void OnDestroy()
    {
        if (arcMaterial != null) Destroy(arcMaterial);
    }
}
