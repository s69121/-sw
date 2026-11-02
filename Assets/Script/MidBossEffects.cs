using UnityEngine;

// Small square motes and a ground halo, kept independent of the body sprite and hit flash.
public class MidBossEffects : MonoBehaviour
{
    [Header("Entrance")]
    public bool showEntrance = true;
    public string entranceTitle = "중간 보스";
    public string entranceSubtitle = "강력한 적이 나타났습니다";
    [Min(0.3f)] public float entranceDuration = 3f;
    public Color effectColor = new Color(1f, 0.25f, 0.08f, 1f);
    [Header("Persistent pixel aura")]
    public bool showAura = true;
    public Sprite pixelSprite;
    [Range(6, 48)] public int ringParticles = 20;
    [Range(0, 32)] public int risingParticles = 10;
    [Min(0.01f)] public float auraRadius = 0.45f;
    [Min(0.01f)] public float auraHeight = 0.9f;
    [Min(0.001f)] public float pixelSize = 0.02f;
    [Min(0.01f)] public float orbitSpeed = 0.7f;
    private GameObject aura;
    private SpriteRenderer[] particles;
    private int ringCount;
    private float clock;
    private Enemy enemy;

    private void OnEnable()
    {
        if (aura != null) aura.SetActive(showAura);
    }

    private void OnDisable()
    {
        if (aura != null) aura.SetActive(false);
    }

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        if (!showAura || pixelSprite == null || body == null) return;
        ringCount = Mathf.Clamp(ringParticles, 6, 48);
        particles = new SpriteRenderer[ringCount + Mathf.Clamp(risingParticles, 0, 32)];
        aura = new GameObject("Mid Boss Pixel Aura");
        aura.transform.SetParent(transform, false);
        for (int i = 0; i < particles.Length; i++)
        {
            GameObject dot = new GameObject("Aura Pixel " + i);
            dot.transform.SetParent(aura.transform, false);
            SpriteRenderer renderer = dot.AddComponent<SpriteRenderer>();
            renderer.sprite = pixelSprite;
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + (i < ringCount ? -1 : 1);
            float size = Mathf.Max(0.001f, pixelSize) / Mathf.Max(0.001f, pixelSprite.bounds.size.x);
            dot.transform.localScale = Vector3.one * size;
            particles[i] = renderer;
        }
        aura.SetActive(showAura);
    }

    private void Update()
    {
        if (aura == null) return;
        bool visible = showAura && (enemy == null || (!enemy.CombatEnded && enemy.health > 0));
        if (aura.activeSelf != visible) aura.SetActive(visible);
        if (!visible) return;
        clock += BossEntranceSequence.IsPlaying ? Time.unscaledDeltaTime : Time.deltaTime;
        float pulse = 1f + Mathf.Sin(clock * 3f) * 0.06f;
        for (int i = 0; i < particles.Length; i++)
        {
            Color color = effectColor;
            Vector3 position;
            if (i < ringCount)
            {
                float angle = i * Mathf.PI * 2f / ringCount + clock * orbitSpeed;
                position = new Vector3(Mathf.Cos(angle) * auraRadius * pulse,
                    Mathf.Sin(angle) * auraRadius * 0.3f * pulse + 0.025f, 0f);
                color.a *= 0.45f + 0.25f * Mathf.Sin(angle + clock * 2f);
            }
            else
            {
                float phase = Mathf.Repeat(clock * 0.45f + i * 0.618034f, 1f);
                float angle = i * 2.4f + clock * orbitSpeed;
                position = new Vector3(Mathf.Cos(angle) * auraRadius * (1f - phase * 0.4f),
                    phase * auraHeight, 0f);
                color.a *= Mathf.Sin(phase * Mathf.PI) * 0.8f;
            }
            // Snap to an 80 PPU grid to keep the effect crisp alongside pixel sprites.
            position.x = Mathf.Round(position.x * 80f) / 80f;
            position.y = Mathf.Round(position.y * 80f) / 80f;
            particles[i].transform.localPosition = position;
            particles[i].color = color;
        }
    }
}
