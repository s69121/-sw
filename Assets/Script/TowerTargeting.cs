using UnityEngine;
using System.Collections;
public class TowerTargeting : MonoBehaviour
{
    public float attackRange = 3f;
    public LayerMask enemyLayer;
    public float attackSpeed = 2f;
    public int damage = 10;
    [Tooltip("물리 공격은 적의 물리 면역을 적용하고, 마법 공격은 물리 면역을 무시합니다.")]
    public EnemyDamageType damageType = EnemyDamageType.Physical;


    public Sprite[] towerSprites;
    public Sprite[] shootSprites;

    private SpriteRenderer spriteRenderer;
    private Transform target;
    private float attackTimer;
    private int directionIndex;
    void Start()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>(); 
        StartCoroutine(AttackRoutine());
     
    }

    /*void Update()
    {
        FindTarget();

        if (target != null)
        {
            
            ChangeDirection();
        }
    }*/
    IEnumerator AttackRoutine()
    {
        while (true)
        {
            FindTarget();

            if (target != null)
            {
                Attack();

                yield return new WaitForSeconds(0.1f);

                if (target != null)
                {
                    ChangeDirection();
                }
            }

            yield return new WaitForSeconds(1f / attackSpeed);
        }
    }
    void Attack()
    {
        Enemy enemy = target.GetComponent<Enemy>();

        spriteRenderer.sprite = shootSprites[directionIndex];
        if (directionIndex == 3 || directionIndex == 4 || directionIndex == 7) spriteRenderer.flipX = true;
        else
        {
            spriteRenderer.flipX = false;
            spriteRenderer.flipY = false;
        }
        if (enemy != null)
        {
            enemy.TakeDamage(damage, damageType);
        }
    }
    void FindTarget()
    {
        Collider2D[] enemies = Physics2D.OverlapCircleAll(
            transform.position,
            attackRange,
            enemyLayer
        );

        float closestDistance = Mathf.Infinity;
        Transform closestEnemy = null;

        foreach (Collider2D enemy in enemies)
        {
            float distance = Vector2.Distance(
                transform.position,
                enemy.transform.position
            );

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
        if (directionIndex == 3 || directionIndex == 4 || directionIndex == 7) spriteRenderer.flipX = true;
        else{
            spriteRenderer.flipX = false;
            spriteRenderer.flipY = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
