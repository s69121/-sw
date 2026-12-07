using UnityEngine;
using UnityEngine.InputSystem;

public class BladeTower : MonoBehaviour
{
    private TowerStat stats;
    private TowerSound towerSound;
    public float attackRange = 2f;
    public float attackDamage = 10;
    public float attackInterval = 1f;

    private float attackTimer;

    public GameObject rangeCircle;
    private bool showRange = false;

    void Start()
    {
        stats = GetComponent<TowerStat>();

        towerSound = GetComponent<TowerSound>();

        attackDamage = stats.Damage * stats.DamagePlus;
        attackRange = stats.Range * stats.RangePlus;
        attackInterval = stats.Interval / stats.SpeedPlus;
        rangeCircle.SetActive(false);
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

        bool hasAttacked = false;

        foreach (Collider2D col in colliders)
        {
            Enemy enemy = col.GetComponent<Enemy>();

            if (enemy != null && TowerSight.CanSee(transform.position, enemy))   // 벽 너머 적은 제외
            {
                enemy.TakeDamageBlade(attackDamage);

                hasAttacked = true;
            }
        }
        if (hasAttacked)
        {
            if (towerSound == null)
            {
                towerSound = GetComponent<TowerSound>();
            }

            if (towerSound == null)
            {
                towerSound = GetComponentInChildren<TowerSound>();
            }

            if (towerSound == null)
            {
                towerSound = GetComponentInParent<TowerSound>();
            }

            towerSound?.PlayAttackSound();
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
        rangeCircle.SetActive(showRange);
    }

    void UpdateRangeSize()
    {
        SpriteRenderer sr = rangeCircle.GetComponent<SpriteRenderer>();

        if (sr != null && sr.sprite != null)
        {
            float diameter = sr.sprite.bounds.size.x;
            float scale = (attackRange * 2f) / diameter;
            rangeCircle.transform.localScale = new Vector3(scale,scale,1f);
        }
    }
}
