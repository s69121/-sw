using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;

public class SniperTowe : MonoBehaviour
{
    private TowerStat stats;
    private TowerSound towerSound;

    public float attackRange = 8f;
    public float attackDamage = 30f;
    public float attackInterval = 2f;
    public float rotateSpeed = 360f;

    public GameObject bulletEffectPrefab;
    public float bulletSize = 0.1f;
    public Transform firePoint;
    public GameObject rangeCircle;
    private bool showRange = false;

    private Enemy target;
    public float attackTimer;

    private void Start()
    {
        stats = GetComponent<TowerStat>();
        towerSound = GetComponent<TowerSound>();
        rangeCircle.SetActive(false);
        attackTimer = 0f;
    }
    void Update()
    {
        attackDamage = stats.Damage * stats.DamagePlus;
        attackRange = stats.Range * stats.RangePlus;
        attackInterval = stats.Interval / stats.SpeedPlus;
        UpdateRangeSize();
        FindTarget();
        attackTimer += Time.deltaTime;
        if (target == null) return;

        Vector2 direction = target.transform.position - transform.position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        Quaternion targetRotation = Quaternion.Euler(0, 0, angle);
        transform.rotation = Quaternion.RotateTowards( transform.rotation,  targetRotation,  rotateSpeed * Time.deltaTime);

        if (attackTimer >= attackInterval)
        {
            Attack();
            attackTimer = 0f;
        }
    }

    void FindTarget()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, attackRange);

        target = null;
        float closestDistance = Mathf.Infinity;

        foreach (Collider2D col in enemies)
        {
            Enemy enemy = col.GetComponent<Enemy>();

            if (enemy != null)
            {
                float distance = Vector2.Distance(transform.position, enemy.transform.position);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    target = enemy;
                }
            }
        }
    }

    void Attack()
    {
        if (target == null) return;
        Vector2 start = firePoint.position;
        Vector2 end = target.transform.position;
        Vector2 direction = end - start;
        float distance = direction.magnitude;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        GameObject effect = Instantiate(bulletEffectPrefab);
        effect.transform.position = (start + end) / 2f;
        effect.transform.rotation = Quaternion.Euler(0, 0, angle);
        effect.transform.localScale = new Vector3(distance, bulletSize, 1f);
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

        if (target != null)
            target.TakeDamage(attackDamage);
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
            rangeCircle.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

}
