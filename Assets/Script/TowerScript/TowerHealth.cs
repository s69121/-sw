using UnityEngine;

public class TowerHealth : MonoBehaviour
{
    [Header("체력 설정")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("시간에 따른 체력 감소")]
    public float healthDecayPerSecond = 1f;

    [Header("내구도 체력바")]
    public Transform healthBarFill;

    private bool isDead = false;

    private Vector3 originalFillScale;
    private Vector3 originalFillPosition;

    void Start()
    {
        currentHealth = Mathf.Max(1f, maxHealth);

        if (healthBarFill != null)
        {
            originalFillScale = healthBarFill.localScale;
            originalFillPosition = healthBarFill.localPosition;
        }

        UpdateHealthBar();
    }

    void Update()
    {
        if (isDead)
            return;

        // 시간에 따른 내구도 감소
        TakeDamage(healthDecayPerSecond * Time.deltaTime);
    }

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);

        UpdateHealthBar();

        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

        UpdateHealthBar();
    }

    void UpdateHealthBar()
    {
        if (healthBarFill == null)
            return;

        float ratio = Mathf.Clamp01(currentHealth / maxHealth);

        // X축 크기만 변경
        healthBarFill.localScale = new Vector3(originalFillScale.x * ratio, originalFillScale.y,   originalFillScale.z);

        // 왼쪽 끝을 고정하고 오른쪽으로 줄어들게 설정
        healthBarFill.localPosition = new Vector3(originalFillPosition.x - originalFillScale.x * (1f - ratio) * 0.5f,   originalFillPosition.y,   originalFillPosition.z);
    }

    void Die()
    {
        isDead = true;

        Debug.Log(gameObject.name + " 파괴됨");

        Destroy(gameObject);
    }
}