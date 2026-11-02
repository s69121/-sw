using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class TowerTargeting : MonoBehaviour
{
    [Tooltip("TowerStat이 있으면 아래 사거리/공격력/공격 간격은 TowerStat 값으로 덮어씁니다.")]
    [Min(0f)] public float attackRange = 3f;
    public LayerMask enemyLayer;
    [Tooltip("TowerStat이 없을 때 사용하는 초당 공격 횟수")]
    [Min(0.01f)] public float attackSpeed = 2f;
    [Min(0)] public int damage = 10;
    [Tooltip("물리 공격은 적의 물리 면역을 적용하고, 마법 공격은 물리 면역을 무시합니다.")]
    public EnemyDamageType damageType = EnemyDamageType.Physical;

    public GameObject rangeCircle;
    private bool showRange = false;

    public Sprite[] towerSprites;
    public Sprite[] shootSprites;

    [Header("Attack and stun presentation")]
    [Min(0f)] public float shootPoseDuration = 0.1f;
    public bool showStunIndicator = true;
    public Color stunTint = new Color(0.55f, 0.65f, 0.58f, 1f);

    private TowerStat stats;
    private SpriteRenderer spriteRenderer;
    private Tower placement;
    private Transform target;
    private int directionIndex;
    private static readonly HashSet<TowerTargeting> activeTowers = new HashSet<TowerTargeting>();
    private float stunnedUntil;
    private float stunDuration;
    private Color normalColor;
    private bool showingStun;
    private bool combatEnded;
    private Coroutine attackRoutine;
    private TowerStunIndicator stunIndicator;

    public bool IsStunned => Time.time < stunnedUntil;
    public float StunRemaining => Mathf.Max(0f, stunnedUntil - Time.time);
    public float StunFraction => stunDuration > 0f ? Mathf.Clamp01(StunRemaining / stunDuration) : 0f;
    public bool CanReceiveGaze => !combatEnded && isActiveAndEnabled &&
        (placement == null || !placement.dragging);
    private bool CanAttack => CanReceiveGaze && !IsStunned && !BossEntranceSequence.IsPlaying;

    // Seconds between attacks: TowerStat.Interval / SpeedPlus when present, otherwise 1 / attackSpeed.
    private float AttackCooldown => stats != null
        ? Mathf.Max(0.01f, stats.Interval / Mathf.Max(0.01f, stats.SpeedPlus))
        : 1f / Mathf.Max(0.01f, attackSpeed);

    private void Awake()
    {
        stats = GetComponent<TowerStat>();
        ApplyStats();
        placement = GetComponentInParent<Tower>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (rangeCircle != null) rangeCircle.SetActive(false);
        // Keep the placement range outside the visual sorting group.
        // Towers use the top world sorting layer so map-side UI and scenery cannot hide them.
        ActorDepthSorting.Attach(gameObject, placement != null ? placement.transform : transform, "tower");
    }

    private void ApplyStats()
    {
        if (stats == null) return;
        damage = Mathf.RoundToInt(stats.Damage * stats.DamagePlus);
        attackRange = stats.Range * stats.RangePlus;
    }

    private void OnEnable()
    {
        activeTowers.Add(this);
        if (!combatEnded && attackRoutine == null) attackRoutine = StartCoroutine(AttackRoutine());
    }

    private void OnDisable()
    {
        activeTowers.Remove(this);
        if (attackRoutine != null) StopCoroutine(attackRoutine);
        attackRoutine = null;
        target = null;
        ClearStun();
        SetPose(towerSprites);
    }

    public static void StopAllForVictory()
    {
        foreach (TowerTargeting tower in activeTowers)
        {
            if (tower == null) continue;
            tower.combatEnded = true;
            if (tower.attackRoutine != null) tower.StopCoroutine(tower.attackRoutine);
            tower.attackRoutine = null;
            tower.target = null;
            tower.ClearStun();
            tower.SetPose(tower.towerSprites);
        }
    }

    public static TowerTargeting FindGazeTarget(Vector3 origin, float range)
    {
        TowerTargeting best = null;
        float bestDistance = Mathf.Max(0f, range) * Mathf.Max(0f, range);
        foreach (TowerTargeting tower in activeTowers)
        {
            if (tower == null || !tower.CanReceiveGaze) continue;
            float distance = (tower.transform.position - origin).sqrMagnitude;
            if (distance <= bestDistance) { bestDistance = distance; best = tower; }
        }
        return best;
    }

    public void ApplyStun(float duration)
    {
        if (!CanReceiveGaze || duration <= 0f) return;
        // Refresh the remaining time rather than stacking an endless stun.
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        stunDuration = StunRemaining;
        if (!showingStun && spriteRenderer != null)
        {
            normalColor = spriteRenderer.color;
            Color color = stunTint;
            color.a = normalColor.a;
            spriteRenderer.color = color;
            showingStun = true;
        }
        if (showStunIndicator && stunIndicator == null)
            stunIndicator = TowerStunIndicator.Create(this, spriteRenderer);
    }

    private void ClearStun()
    {
        stunnedUntil = 0f;
        stunDuration = 0f;
        if (showingStun && spriteRenderer != null) spriteRenderer.color = normalColor;
        showingStun = false;
        if (stunIndicator != null) stunIndicator.Hide();
    }

    private void Update()
    {
        // Stats can change at runtime (upgrades), so refresh every frame.
        ApplyStats();
        UpdateRangeSize();
        if (showingStun && !IsStunned) ClearStun();
    }

    private IEnumerator AttackRoutine()
    {
        // Let placement and enemy initialization finish before acquiring targets.
        yield return null;
        while (!combatEnded)
        {
            while (!CanAttack && !combatEnded) yield return null;
            if (combatEnded) break;
            FindTarget();
            if (target == null)
            {
                yield return new WaitForSeconds(0.05f);
                continue;
            }
            // Aim first so a newly selected enemy is not shot with the previous pose.
            ChangeDirection();
            Attack();
            float cooldown = AttackCooldown;
            float elapsed = 0f;
            bool restored = false;
            while (elapsed < cooldown && !combatEnded)
            {
                if (CanAttack) elapsed += Time.deltaTime;
                if (!restored && elapsed >= Mathf.Min(shootPoseDuration, cooldown))
                {
                    SetPose(towerSprites);
                    restored = true;
                }
                yield return null;
            }
            SetPose(towerSprites);
        }
        attackRoutine = null;
    }

    private void Attack()
    {
        if (!CanAttack || target == null) return;
        Enemy enemy = target.GetComponent<Enemy>();
        if (enemy == null || !enemy.IsTargetable) return;
        SetPose(shootSprites);
        enemy.TakeDamage(damage, damageType);
    }

    private void FindTarget()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, Mathf.Max(0f, attackRange), enemyLayer);
        float closestDistance = Mathf.Infinity;
        Transform closestEnemy = null;
        foreach (Collider2D hit in colliders)
        {
            Enemy candidate = hit.GetComponentInParent<Enemy>();
            if (candidate == null || !candidate.IsTargetable) continue;
            float distance = (candidate.transform.position - transform.position).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestEnemy = candidate.transform;
            }
        }
        target = closestEnemy;
    }

    private void ChangeDirection()
    {
        if (target == null) return;
        Vector2 direction = target.position - transform.position;
        float angle = Mathf.Repeat(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, 360f);
        directionIndex = Mathf.RoundToInt(angle / 45f) % 8;
        SetPose(towerSprites);
    }

    private void SetPose(Sprite[] frames)
    {
        if (spriteRenderer == null) return;
        if (frames != null && directionIndex < frames.Length && frames[directionIndex] != null)
            spriteRenderer.sprite = frames[directionIndex];
        spriteRenderer.flipX = directionIndex == 3 || directionIndex == 4 || directionIndex == 7;
        spriteRenderer.flipY = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0f, attackRange));
    }

    void OnMouseDown()
    {
        if (rangeCircle == null) return;
        showRange = !showRange;
        rangeCircle.SetActive(showRange);
    }

    void UpdateRangeSize()
    {
        if (rangeCircle == null) return;
        SpriteRenderer sr = rangeCircle.GetComponent<SpriteRenderer>();

        if (sr != null && sr.sprite != null)
        {
            float diameter = sr.sprite.bounds.size.x;
            float scale = (attackRange * 2f) / diameter;
            rangeCircle.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
