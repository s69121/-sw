using TMPro;
using UnityEngine;

public class DamageText : MonoBehaviour
{
    public TMP_Text damageText;
    public float moveSpeed = 1f;
    public float lifeTime = 0.7f;
    void Start()
    {
        Destroy(gameObject, lifeTime);
    }
    void Update()
    {
        transform.position += Vector3.up * moveSpeed * Time.deltaTime;
    }
    public void SetDamage(float damage)
    {
        damageText.text = damage.ToString("0");
    }
}
