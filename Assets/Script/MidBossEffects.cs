using UnityEngine;

// 중간 보스의 등장 연출과 픽셀 오라를 관리함.
public class MidBossEffects : MonoBehaviour
{
    [Header("등장 연출")]
    [InspectorName("등장 연출 표시")] public bool showEntrance = true;
    [InspectorName("등장 연출 시간(초)"), Min(0.3f)] public float entranceDuration = 3f;
    [InspectorName("효과 색상")] public Color effectColor = new Color(1f, 0.25f, 0.08f, 1f);

    [Header("지속 픽셀 오라")]
    [InspectorName("오라 표시")] public bool showAura = true;
    [InspectorName("픽셀 스프라이트")] public Sprite pixelSprite;
    [InspectorName("궤도 픽셀 수"), Range(6, 48)] public int ringParticles = 20;
    [InspectorName("상승 픽셀 수"), Range(0, 32)] public int risingParticles = 10;
    [InspectorName("오라 반지름"), Min(0.01f)] public float auraRadius = 0.45f;
    [InspectorName("오라 높이"), Min(0.01f)] public float auraHeight = 0.9f;
    [InspectorName("픽셀 크기"), Min(0.001f)] public float pixelSize = 0.02f;
    [InspectorName("회전 속도"), Min(0.01f)] public float orbitSpeed = 0.7f;

    private GameObject aura;
    private SpriteRenderer[] particles;
    private int ringCount;
    private float clock;
    private Enemy enemy;

    // 보스 스프라이트를 기준으로 오라 픽셀을 한 번 생성함.
    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        if (!showAura || pixelSprite == null || body == null) return;

        ringCount = Mathf.Clamp(ringParticles, 6, 48);
        particles = new SpriteRenderer[ringCount + Mathf.Clamp(risingParticles, 0, 32)];
        aura = new GameObject("Mid Boss Pixel Aura");
        aura.transform.SetParent(transform, false);

        float scale = pixelSize / pixelSprite.bounds.size.x;
        for (int i = 0; i < particles.Length; i++)
        {
            GameObject dot = new GameObject("Aura Pixel " + i);
            dot.transform.SetParent(aura.transform, false);
            SpriteRenderer renderer = dot.AddComponent<SpriteRenderer>();
            renderer.sprite = pixelSprite;
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + (i < ringCount ? -1 : 1);
            dot.transform.localScale = Vector3.one * scale;
            particles[i] = renderer;
        }
    }

    // 보스 상태에 맞춰 오라를 숨기거나 움직이고 픽셀 격자에 맞춤.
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

            position.x = Mathf.Round(position.x * 80f) / 80f;
            position.y = Mathf.Round(position.y * 80f) / 80f;
            particles[i].transform.localPosition = position;
            particles[i].color = color;
        }
    }
}
