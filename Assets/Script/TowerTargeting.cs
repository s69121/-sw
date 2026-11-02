using UnityEngine;
using System.Collections;
using Unity.VisualScripting.Antlr3.Runtime.Misc;
public class TowerTargeting : MonoBehaviour
{
    private TowerStat stats;

    public LayerMask enemyLayer;
    private float attackSpeed = 2f;
    private float damage = 10f;
    private float attackRange;

    public GameObject rangeCircle;
    private bool showRange = false;

    public Sprite[] towerSprites;
    public Sprite[] shootSprites;

    private SpriteRenderer spriteRenderer;
    private Transform target;
    private float attackTimer;
    private int directionIndex;
    void Start()
    {
        stats = GetComponent<TowerStat>();
        damage = stats.Damage * stats.DamagePlus;
        attackRange = stats.Range * stats.RangePlus;
        attackSpeed = stats.Interval / stats.SpeedPlus;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        rangeCircle.SetActive(false);
        

    }

    void Update()
    {
        UpdateRangeSize();
        damage = stats.Damage * stats.DamagePlus;
        attackRange = stats.Range * stats.RangePlus;
        attackSpeed = stats.Interval / stats.SpeedPlus;
        attackTimer += Time.deltaTime;

        if (attackTimer >= attackSpeed)
        {
           attackTimer = 0f;
    
          FindTarget();

          if (target != null)
          {
             Attack();
             Invoke(nameof(ChangeDirection), 0.1f);
         }
        }
    }
    void Attack()
    {
        Enemy enemy = target.GetComponent<Enemy>();

        spriteRenderer.sprite = shootSprites[directionIndex];
        /*if (directionIndex == 3 || directionIndex == 4 || directionIndex == 7) spriteRenderer.flipX = true;
        else
        {
            spriteRenderer.flipX = false;
            spriteRenderer.flipY = false;
        }*/
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }
    }
    void FindTarget()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll( transform.position, attackRange, enemyLayer );

        float closestDistance = Mathf.Infinity;
        Transform closestEnemy = null;

        foreach (Collider2D enemy in enemies)
        {
            float distance = Vector2.Distance(transform.position,enemy.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestEnemy = enemy.transform;
            }
        }

        target = closestEnemy;
    }

    void ChangeDirection()
    {
        Vector2 direction = target.position - transform.position;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        if (angle < 0)
            angle += 360f;

        directionIndex = Mathf.RoundToInt(angle / 45f) % 8;

        spriteRenderer.sprite = towerSprites[directionIndex];
    }

    void OnDrawGizmosSelected()
    {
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
            scale *= 1f;
            rangeCircle.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
