using UnityEngine;
using UnityEngine.InputSystem;

public class BladeTower : MonoBehaviour
{
    private TowerStat stats;
    public float attackRange = 2f;
    public float attackDamage = 10;
    public float attackInterval = 1f;

    private float attackTimer;

    public GameObject rangeCircle;
    private bool showRange = false;

    void Start()
    {
        stats = GetComponent<TowerStat>();
        if (stats != null)
        {
            attackDamage = stats.Damage * stats.DamagePlus;
            attackRange = stats.Range * stats.RangePlus;
            attackInterval = stats.Interval / Mathf.Max(0.01f, stats.SpeedPlus);
        }
        if (rangeCircle != null) rangeCircle.SetActive(false);
        UpdateRangeSize();
    }

    void Update()
    {
        attackTimer += Time.deltaTime;

        if (attackTimer >= attackInterval)
        {
            Attack();
            attackTimer = 0f;
        }
    }

    void Attack()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position,attackRange);

        foreach (Collider2D col in colliders)
        {
            Enemy enemy = col.GetComponent<Enemy>();

            if (enemy != null)
            {
                enemy.TakeDamageBlade(attackDamage);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

    void OnMouseDown()
    {
        showRange = !showRange;
        if (rangeCircle != null) rangeCircle.SetActive(showRange);
    }

    void UpdateRangeSize()
    {
        if (rangeCircle == null) return;
        SpriteRenderer sr = rangeCircle.GetComponent<SpriteRenderer>();

        if (sr != null && sr.sprite != null)
        {
            float diameter = sr.sprite.bounds.size.x;
            float scale = (attackRange * 2f) / diameter;
            rangeCircle.transform.localScale = new Vector3(scale,scale,1f);
        }
    }
}
