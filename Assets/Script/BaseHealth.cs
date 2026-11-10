using TMPro;
using UnityEngine;

public class BaseHealth : MonoBehaviour
{
    public float maxHealth = 100f;

    public float currentHealth;
    public TMP_Text healthText;
    private bool combatEnded;
    public void EndCombat() { combatEnded = true; }
    void Awake()
    {
        currentHealth = maxHealth;
        UpdateHealthText();
    }

    public void TakeDamage(float damage)
    {
        if (combatEnded || BossEntranceSequence.IsPlaying || currentHealth <= 0f || damage <= 0f) return;
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0f);
        UpdateHealthText();

    }

    void UpdateHealthText()
    {
        if (healthText != null)
            healthText.text = "♥ " + currentHealth.ToString("0") + " / " + maxHealth.ToString("0");
    }
}
