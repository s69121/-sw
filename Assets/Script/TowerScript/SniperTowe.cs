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
            Attack();
    }

    void FindTarget()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, attackRange);

        var candidates = TowerTargeting.Candidates;
        candidates.Clear();
        foreach (Collider2D col in enemies)
        {
            Enemy enemy = col.GetComponent<Enemy>();
            if (enemy != null && TowerSight.CanSee(transform.position, enemy))   // 벽 너머 적은 제외
                candidates.Add(enemy);
        }
        // 둔화탄으로 지시된 적 먼저, 없으면 가장 가까운 적
        target = TowerTargeting.Pick(target, candidates, transform.position);
    }

    void Attack()
    {
        if (target == null) return;
        Vector2 start = firePoint != null ? firePoint.position : transform.position;
        Vector2 end = target.transform.position;
        if (!TowerSight.CanSee(transform.position, start) || !TowerSight.CanSee(start, end)) return;
        attackTimer = 0f;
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
        stats.ToggleSelection(rangeCircle.SetActive);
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
