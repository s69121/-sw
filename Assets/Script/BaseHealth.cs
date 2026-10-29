using TMPro;
using UnityEngine;

public class BaseHealth : MonoBehaviour
{
    public float maxHealth = 100f;

    public float currentHealth;
    public TMP_Text healthText;
    void Awake()
    {
        currentHealth = maxHealth;
        UpdateHealthText();
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0f);
        UpdateHealthText();

    }

    void UpdateHealthText()
    {
        if (healthText != null)
            healthText.text = "¢¾ " + currentHealth.ToString("0") + " / " + maxHealth.ToString("0");
    }
}
