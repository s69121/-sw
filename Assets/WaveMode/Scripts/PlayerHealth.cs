using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;

    private float currentHealth;
    private EnemyHealthBar healthBar;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
        healthBar = EnemyHealthBar.Create(this, Vector3.up * 0.4f);
    }

    public bool TakeDamage(float damage)
    {
        if (damage <= 0f || currentHealth <= 0f) return false;
        currentHealth = Mathf.Max(0f, currentHealth - damage);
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
