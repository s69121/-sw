using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, InspectorName("최대 체력"), Min(1f)] private float maxHealth = 100f;
    [Header("자연 회복")]
    [Tooltip("초당 회복량 (0 = 회복 없음)")]
    [SerializeField, InspectorName("초당 회복량"), Min(0f)] private float regenPerSecond = 2f;
    [Tooltip("마지막으로 맞은 뒤 이 시간(초)이 지나야 회복 시작")]
    [SerializeField, InspectorName("회복 대기 시간(초)"), Min(0f)] private float regenDelay = 4f;

    [Header("피격 무적")]
    [Tooltip("피해를 받은 후 추가 피해를 받지 않는 시간입니다.")]
    [SerializeField, InspectorName("무적 시간(초)"), Min(0f)] private float invulnerabilityDuration = 0.3f;
    [SerializeField, InspectorName("무적 중 체력바 색상")] private Color invulnerabilityBarColor = new Color(0.35f, 0.8f, 1f);

    private float currentHealth;
    private float lastHitTime = -999f;
    private EnemyHealthBar healthBar;
    private SpriteRenderer playerRenderer;
    private Color originalColor = Color.white;
    private Coroutine hitFlashRoutine;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float RegenPerSecond => regenPerSecond;
    public float RegenDelay => regenDelay;
    public Color InvulnerabilityBarColor => invulnerabilityBarColor;
    public bool IsInvulnerable => currentHealth > 0f && Time.time - lastHitTime < invulnerabilityDuration;

    private void Awake()
    {
        currentHealth = maxHealth;
        playerRenderer = GetComponent<SpriteRenderer>();
        if (playerRenderer != null) originalColor = playerRenderer.color;
        healthBar = EnemyHealthBar.Create(this, Vector3.up * 0.4f);
    }

    private void Update()
    {
        if (regenPerSecond <= 0f || currentHealth <= 0f || currentHealth >= maxHealth) return;
        if (Time.time - lastHitTime < regenDelay) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + regenPerSecond * Time.deltaTime);
        if (healthBar != null) healthBar.SetHealth(currentHealth / maxHealth);
    }

    public bool TakeDamage(float damage)
    {
        if (damage <= 0f || currentHealth <= 0f || IsInvulnerable) return false;
        currentHealth = Mathf.Max(0f, currentHealth - damage);
        lastHitTime = Time.time;

        AudioManager.Instance?.PlayPlayerHit();

        if (healthBar != null) healthBar.SetHealth(currentHealth / maxHealth);
        if (playerRenderer == null) playerRenderer = GetComponent<SpriteRenderer>();
        if (playerRenderer != null)
        {
            if (hitFlashRoutine == null) originalColor = playerRenderer.color;
            if (hitFlashRoutine != null) StopCoroutine(hitFlashRoutine);
            hitFlashRoutine = StartCoroutine(HitFlash());
        }
        if (currentHealth == 0f)
        {
            WaveSystem[] waveSystems = FindObjectsByType<WaveSystem>();
            if (waveSystems.Length > 0) waveSystems[0].GameOver();
        }
        return true;
    }

    public void ShowStun(float seconds) => healthBar.ShowStun(seconds);

    private System.Collections.IEnumerator HitFlash()
    {
        const float duration = 0.08f;
        playerRenderer.color = Color.red;
        yield return new WaitForSeconds(duration);
        if (playerRenderer != null) playerRenderer.color = originalColor;
        hitFlashRoutine = null;
    }
}
