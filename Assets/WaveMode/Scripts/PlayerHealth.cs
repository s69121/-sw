using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [Header("자연 회복")]
    [Tooltip("초당 회복량 (0 = 회복 없음)")]
    [SerializeField, Min(0f)] private float regenPerSecond = 2f;
    [Tooltip("마지막으로 맞은 뒤 이 시간(초)이 지나야 회복 시작")]
    [SerializeField, Min(0f)] private float regenDelay = 4f;

    private float currentHealth;
    private float lastHitTime = -999f;
    private EnemyHealthBar healthBar;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float RegenPerSecond => regenPerSecond;
    public float RegenDelay => regenDelay;

    private void Awake()
    {
        currentHealth = maxHealth;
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
        if (damage <= 0f || currentHealth <= 0f) return false;
        currentHealth = Mathf.Max(0f, currentHealth - damage);
        lastHitTime = Time.time;

        AudioManager.Instance?.PlayPlayerHit();

        healthBar.SetHealth(currentHealth / maxHealth);
        if (currentHealth == 0f)
        {
            WaveSystem[] waveSystems = FindObjectsByType<WaveSystem>();
            if (waveSystems.Length > 0) waveSystems[0].GameOver();
        }
        return true;
    }

    public void ShowStun(float seconds) => healthBar.ShowStun(seconds);
}
