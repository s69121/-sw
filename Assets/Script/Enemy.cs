using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyRole
{
    Normal,
    MidBoss,
    FinalBoss
}

public enum EnemyDamageType
{
    Physical,
    Magical
}

public enum EnemyTraitType
{
    None,
    FastMovement,
    PhysicalImmunity,
    HitCountHealth,
    RangedAttack,
    Invisibility,
    TowerStun,
    LifeSteal,
    Summon
}

[Serializable]
public class EnemyTraitSettings
{
    [Tooltip("슬라임의 물리 공격 면역 여부")]
    public bool ignoresPhysicalDamage;

    [Tooltip("스켈레톤: 이 횟수만큼 공격을 받으면 체력이 1 감소합니다. 0이면 비활성화합니다.")]
    [Min(0)] public int hitsPerHealthLoss;

    [Tooltip("원거리 공격의 사거리")]
    [Min(0f)] public float rangedAttackRange;

    [Min(1f)] public float arrowSpeed = 18f;

    [Tooltip("고스트 투명화 또는 타워 기절 지속 시간(초)")]
    [Min(0f)] public float effectDuration;

    [Tooltip("뱀파이어가 공격 적중 시 회복하는 체력")]
    [Min(0)] public int healPerAttack;

    [Tooltip("네크로맨서가 소환하는 적 프리팹")]
    public GameObject summonPrefab;

    [Tooltip("한 번에 소환하는 적 수")]
    [Min(0)] public int summonCount;

    [Tooltip("몬스터 소환 간격(초)")]
    [Min(0f)] public float summonInterval;
}

public class Enemy : MonoBehaviour
{
    [Header("Enemy profile")]
    [SerializeField] private string displayName = "Zombie";
    [SerializeField, Min(1)] private int waveNumber = 1;
    [SerializeField] private EnemyRole role = EnemyRole.Normal;
    [SerializeField] private EnemyTraitType traitType = EnemyTraitType.None;
    [SerializeField, TextArea(2, 4)] private string traitMemo = "기본 적. 특수 능력 없음.";
    [SerializeField] private EnemyTraitSettings traitSettings = new EnemyTraitSettings();

    [Header("Movement and combat")]
    public RandomMapGenerator mapGenerator;
    [Min(0f)] public float moveSpeed = 2f;
    [Min(1)] public int health = 100;
    [Min(0f)] public float attackDamage = 1f;
    [Min(0.05f)] public float attackInterval = 1f;
    [Min(1f)] public float maxHealth = 100f;
    public Transform healthBar;
    public BaseHealth baseHealth;

    [Header("Right-facing sprite animation")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] walkRightFrames;
    [SerializeField] private Sprite[] attackRightFrames;
    [SerializeField, Min(0.1f)] private float walkFramesPerSecond = 8f;
    [SerializeField, Min(0.1f)] private float attackFramesPerSecond = 8f;
    [SerializeField, Min(0)] private int attackHitFrame = 2;
    [SerializeField, Min(0.01f)] private float hitFlashDuration = 0.08f;

    private List<Vector3> enemyPath;
    private int pathIndex;
    private int receivedHits;
    private bool hasReachedEnd;
    private Color originalSpriteColor = Color.white;
    private Coroutine hitFlashRoutine;
    private Vector3 fullHealthBarScale;
    private Vector3 fullHealthBarPosition;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalSpriteColor = spriteRenderer.color;

        if (healthBar != null)
        {
            fullHealthBarScale = healthBar.localScale;
            fullHealthBarPosition = healthBar.localPosition;
        }
        RefreshHealthBar();
    }

    public void SetBaseHealth(BaseHealth healthTarget)
    {
        baseHealth = healthTarget;
    }

    public void SetMapGenerator(RandomMapGenerator generator)
    {
        mapGenerator = generator;
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, EnemyDamageType.Physical);
    }

    public void TakeDamage(int damage, EnemyDamageType damageType)
    {
        if (damage <= 0 || health <= 0)
            return;

        if (damageType == EnemyDamageType.Physical && traitSettings.ignoresPhysicalDamage)
        {
            PlayHitFlash();
            return;
        }

        if (traitSettings.hitsPerHealthLoss > 0)
        {
            receivedHits++;
            damage = receivedHits / traitSettings.hitsPerHealthLoss;
            receivedHits %= traitSettings.hitsPerHealthLoss;
        }
        health = Mathf.Max(0, health - damage);
        RefreshHealthBar();
        PlayHitFlash();

        if (health == 0)
            Destroy(gameObject);
    }

    private void RefreshHealthBar()
    {
        if (healthBar == null || maxHealth <= 0f)
            return;

        float healthRatio = Mathf.Clamp01(health / maxHealth);
        healthBar.localScale = new Vector3(fullHealthBarScale.x * healthRatio,
            fullHealthBarScale.y, fullHealthBarScale.z);
        // The shared bar sprite has a centered pivot. Keep its left edge anchored.
        healthBar.localPosition = fullHealthBarPosition +
            Vector3.left * fullHealthBarScale.x * (1f - healthRatio) * 0.5f;
    }

    private void PlayHitFlash()
    {
        if (spriteRenderer == null)
            return;

        if (hitFlashRoutine != null)
            StopCoroutine(hitFlashRoutine);

        hitFlashRoutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(hitFlashDuration);

        if (spriteRenderer != null)
            spriteRenderer.color = originalSpriteColor;

        hitFlashRoutine = null;
    }

    private IEnumerator Start()
    {
        while (mapGenerator == null || !mapGenerator.isGenerated)
            yield return null;

        enemyPath = mapGenerator.enemyPath;
        if (enemyPath == null || enemyPath.Count == 0)
        {
            Destroy(gameObject);
            yield break;
        }

        transform.position = enemyPath[0];
        pathIndex = 1;

        int walkFrameIndex = 0;
        float nextWalkFrameTime = Time.time;
        SetFrame(walkRightFrames, walkFrameIndex);

        while (pathIndex < enemyPath.Count)
        {
            if (traitSettings.rangedAttackRange > 0f && baseHealth != null &&
                Vector2.Distance(transform.position, enemyPath[enemyPath.Count - 1]) <= traitSettings.rangedAttackRange)
            {
                if (spriteRenderer != null)
                    spriteRenderer.flipX = enemyPath[enemyPath.Count - 1].x < transform.position.x;
                yield return PlayAttackAndDamageBase();
                continue;
            }
            Vector3 target = enemyPath[pathIndex];
            Vector3 previousPosition = transform.position;
            if (spriteRenderer != null && Mathf.Abs(target.x - transform.position.x) > 0.001f)
                spriteRenderer.flipX = target.x < transform.position.x;
            transform.position = Vector3.MoveTowards(
                transform.position,
                target,
                moveSpeed * Time.deltaTime
            );

            if (Vector3.Distance(transform.position, target) < 0.001f)
                pathIndex++;

            if (transform.position != previousPosition && walkRightFrames != null && walkRightFrames.Length > 0 && Time.time >= nextWalkFrameTime)
            {
                walkFrameIndex = (walkFrameIndex + 1) % walkRightFrames.Length;
                SetFrame(walkRightFrames, walkFrameIndex);
                nextWalkFrameTime = Time.time + 1f / Mathf.Max(0.1f, walkFramesPerSecond);
            }

            yield return null;
        }

        hasReachedEnd = true;
        while (hasReachedEnd)
        {
            if (baseHealth != null)
                yield return PlayAttackAndDamageBase();
            else
                yield return new WaitForSeconds(attackInterval);
        }
    }

    private IEnumerator PlayAttackAndDamageBase()
    {
        if (baseHealth == null || baseHealth.currentHealth <= 0f)
        {
            yield return new WaitForSeconds(Mathf.Max(0.05f, attackInterval));
            yield break;
        }
        if (attackRightFrames == null || attackRightFrames.Length == 0)
        {
            ApplyAttack();
            yield return new WaitForSeconds(attackInterval);
            yield break;
        }

        int hitFrame = Mathf.Clamp(attackHitFrame, 0, attackRightFrames.Length - 1);
        float frameDelay = 1f / Mathf.Max(0.1f, attackFramesPerSecond);
        bool damageApplied = false;

        for (int i = 0; i < attackRightFrames.Length; i++)
        {
            SetFrame(attackRightFrames, i);
            if (i == hitFrame)
            {
                ApplyAttack();
                damageApplied = true;
            }

            yield return new WaitForSeconds(frameDelay);
        }

        if (!damageApplied)
            ApplyAttack();

        float animationDuration = attackRightFrames.Length * frameDelay;
        float remainingInterval = Mathf.Max(0f, attackInterval - animationDuration);
        if (remainingInterval > 0f)
            yield return new WaitForSeconds(remainingInterval);
    }

    private void ApplyAttack()
    {
        if (baseHealth == null || baseHealth.currentHealth <= 0f) return;
        if (traitSettings.rangedAttackRange <= 0f)
        {
            baseHealth.TakeDamage(attackDamage);
            return;
        }
        Vector3 destination = enemyPath[enemyPath.Count - 1] + Vector3.up * 0.35f;
        Vector3 origin = spriteRenderer != null ? spriteRenderer.bounds.center : transform.position;
        EnemyArrow.Launch(origin, destination, baseHealth, attackDamage, traitSettings.arrowSpeed,
            spriteRenderer != null ? spriteRenderer.sortingLayerID : 0);
    }

    private void SetFrame(Sprite[] frames, int index)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;

        if (frames[index] != null)
            spriteRenderer.sprite = frames[index];
    }
}
