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

    [Tooltip("고스트 투명화 또는 메두사의 플레이어 기절 지속 시간(초)")]
    [Min(0f)] public float effectDuration;

    [Tooltip("고스트: 투명화 사이에 모습을 드러내는 시간(초)")]
    [Min(0.1f)] public float invisibilityInterval = 6f;

    [Tooltip("투명화 중 플레이어에게 보이는 불투명도. 타워는 이때 조준하지 못합니다.")]
    [Range(0f, 1f)] public float invisibleOpacity = 0.18f;


    [Tooltip("뱀파이어가 공격 적중 시 회복하는 체력")]
    [Min(0)] public int healPerAttack;

    [Tooltip("네크로맨서가 소환하는 적 프리팹")]
    public GameObject summonPrefab;

    [Tooltip("소환할 적 종류. 목록이 비어 있으면 Summon Prefab을 사용합니다. 보스/소환사는 제외됩니다.")]
    public GameObject[] summonPrefabs;

    [Tooltip("이 소환사가 동시에 유지하는 소환수 상한")]
    [Min(1)] public int maxLivingSummons = 6;

    [Tooltip("한 무리 안에서 소환수들이 나타나는 시간 간격(초)")]
    [Min(0f)] public float summonSpawnDelay = 0.25f;


    [Tooltip("한 번에 소환하는 적 수")]
    [Min(0)] public int summonCount;

    [Tooltip("몬스터 소환 간격(초)")]
    [Min(0f)] public float summonInterval;

    [Header("Medusa gaze")]
    [Min(0f)] public float gazeRange = 4f;
    [Min(0.1f)] public float gazeMinInterval = 5f;
    [Min(0.1f)] public float gazeMaxInterval = 8f;
    [Min(0.1f)] public float gazeSpeed = 12f;
    [Tooltip("눈빛이 출발하는 눈 위치. 왼쪽을 보면 X가 반전됩니다.")]
    public Vector2 gazeOriginOffset = new Vector2(0.15f, 0.85f);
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
    [Tooltip("벽(BuildingWall)/맵 경계에 막히는지 검사할 때 쓰는 몸 반지름")]
    [Min(0.01f)] public float wallCheckRadius = 0.3f;
    [Min(1)] public float health = 100f;
    [Min(0f)] public float attackDamage = 1f;
    [Min(0.05f)] public float attackInterval = 1f;
    [Min(0f)] public float playerAttackRange = 0.8f;
    [Min(1f)] public float maxHealth = 100f;
    public Transform healthBar;
    public BaseHealth baseHealth;

    [Header("Screen health bar")]
    public Vector2 healthBarScreenSize = new Vector2(56f, 5f);
    [Min(0f)] public float healthBarEdgePadding = 18f;
    [Min(0f)] public float damageTrailHold = 0.035f;
    [Min(0.01f)] public float damageTrailDuration = 0.18f;

    [Header("Right-facing sprite animation")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] walkRightFrames;
    [SerializeField] private Sprite[] attackRightFrames;
    [SerializeField, Min(0.1f)] private float walkFramesPerSecond = 8f;
    [SerializeField, Min(0.1f)] private float attackFramesPerSecond = 8f;
    [SerializeField, Min(0)] private int attackHitFrame = 2;
    [SerializeField, Min(0.01f)] private float hitFlashDuration = 0.08f;


    private List<Vector3> enemyPath;
    private Transform chaseTarget;
    private int pathIndex;
    private int receivedHits;
    private bool hasReachedEnd;
    private Color originalSpriteColor = Color.white;
    private Coroutine hitFlashRoutine;
    private EnemyHealthBar screenHealthBar;
    private bool isInvisible;
    private bool isFlashing;
    private float nextVisibilityChange;
    public bool HealthBarVisible => !isInvisible && !IsFinalBoss;
    private bool combatEnded;
    public bool CombatEnded => combatEnded;
    public bool IsTargetable => health > 0 && !isInvisible && !combatEnded;
    public bool IsFinalBoss => role == EnemyRole.FinalBoss;
    public bool IsMidBoss => role == EnemyRole.MidBoss;
    public Sprite PresentationSprite => spriteRenderer != null ? spriteRenderer.sprite : null;

    public void StopCombat()
    {
        combatEnded = true;
        StopAllCoroutines();
        isFlashing = false;
        ApplySpriteColor();
    }
    private WaveSystem owningWave;
    private bool summonedOnPath;
    private float nextSummonTime;
    private readonly List<Enemy> livingSummons = new List<Enemy>();
    private float nextGazeTime;
    public string DisplayName => displayName;
    public string TraitDescription => traitMemo;


    // 적이 플레이어를 때렸을 때 (공격한 적, 피해량). UI/통계용
    public static event Action<Enemy, float> PlayerHit;

    public void SetWaveSystem(WaveSystem wave) { owningWave = wave; }
    public void SetChaseTarget(Transform target) { chaseTarget = target; }
    // Called before Start: summoned units continue from their summoner's current route position.
    public void InitializeSummoned(Enemy summoner)
    {
        mapGenerator = summoner.mapGenerator;
        baseHealth = summoner.baseHealth;
        owningWave = summoner.owningWave;
        chaseTarget = summoner.chaseTarget;
        pathIndex = summoner.pathIndex;
        summonedOnPath = true;
    }

    private bool SummonIsDue => traitType == EnemyTraitType.Summon && health > 0 &&
        Time.time >= nextSummonTime &&
        traitSettings.summonCount > 0 && traitSettings.summonInterval > 0f;

    private IEnumerator SummonMonsters()
    {
        nextSummonTime = Time.time + Mathf.Max(0.1f, traitSettings.summonInterval);
        livingSummons.RemoveAll(unit => unit == null);
        int count = Mathf.Min(traitSettings.summonCount,
            Mathf.Max(0, traitSettings.maxLivingSummons - livingSummons.Count));
        var candidates = new List<GameObject>();
        GameObject[] pool = traitSettings.summonPrefabs;
        if (pool == null || pool.Length == 0) pool = new[] { traitSettings.summonPrefab };
        foreach (GameObject prefab in pool)
        {
            if (prefab == null) continue;
            Enemy unit = prefab.GetComponent<Enemy>();
            if (unit != null && unit.role == EnemyRole.Normal && unit.traitType != EnemyTraitType.Summon)
                candidates.Add(prefab);
        }
        if (count <= 0 || candidates.Count == 0) yield break;
        // Cast while stationary; the main movement/attack routine owns the animation.
        if (attackRightFrames != null)
            for (int frame = 0; frame < attackRightFrames.Length; frame++)
            {
                SetFrame(attackRightFrames, frame);
                yield return new WaitForSeconds(1f / Mathf.Max(0.1f, attackFramesPerSecond));
            }
        if (health <= 0) yield break;
        for (int i = 0; i < count; i++)
        {
            if (i > 0 && traitSettings.summonSpawnDelay > 0)
                yield return new WaitForSeconds(traitSettings.summonSpawnDelay);
            if (health <= 0) yield break;
            GameObject instance = Instantiate(candidates[UnityEngine.Random.Range(0, candidates.Count)],
                transform.position, Quaternion.identity);
            Enemy unit = instance.GetComponent<Enemy>();
            unit.InitializeSummoned(this);
            livingSummons.Add(unit);
            if (owningWave != null) owningWave.RegisterEnemy(unit);
        }
        SetFrame(walkRightFrames, 0);
    }

    private void Awake()
    {
        ActorDepthSorting.Attach(gameObject, transform);
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalSpriteColor = spriteRenderer.color;

        if (healthBar != null)
        {
            SpriteRenderer legacyBar = healthBar.GetComponent<SpriteRenderer>();
            if (legacyBar != null) legacyBar.enabled = false;
            if (!IsFinalBoss) screenHealthBar = EnemyHealthBar.Create(this, healthBar.localPosition);
        }
        RefreshHealthBar();
        nextVisibilityChange = Time.time + Mathf.Max(0.1f, traitSettings.invisibilityInterval);
    }

    private void Update()
    {
        if (combatEnded || BossEntranceSequence.IsPlaying) return;
        bool enabledTrait = traitType == EnemyTraitType.Invisibility && traitSettings.effectDuration > 0f;
        if (!enabledTrait)
        {
            if (isInvisible) SetInvisible(false);
            nextVisibilityChange = Time.time + Mathf.Max(0.1f, traitSettings.invisibilityInterval);
            return;
        }
        if (Time.time < nextVisibilityChange) return;
        SetInvisible(!isInvisible);
        nextVisibilityChange = Time.time + (isInvisible ? traitSettings.effectDuration :
            Mathf.Max(0.1f, traitSettings.invisibilityInterval));
    }

    private void SetInvisible(bool value)
    {
        isInvisible = value;
        ApplySpriteColor();
        if (screenHealthBar != null) screenHealthBar.SetVisible(!value);
    }

    private void ApplySpriteColor()
    {
        if (spriteRenderer == null) return;
        Color color = isFlashing ? Color.red : originalSpriteColor;
        color.a = originalSpriteColor.a * (isInvisible ? traitSettings.invisibleOpacity : 1f);
        spriteRenderer.color = color;
    }

    public void SetBaseHealth(BaseHealth healthTarget)
    {
        baseHealth = healthTarget;
    }

    public void SetMapGenerator(RandomMapGenerator generator)
    {
        mapGenerator = generator;
    }

    public void TakeDamage(float damage)
    {
        TakeDamage(damage, EnemyDamageType.Physical);
    }

    public void TakeDamageBlade(float damage)
    {
        TakeDamage(damage, EnemyDamageType.Physical);
    }

    public void TakeDamage(float damage, EnemyDamageType damageType)
    {
        if (combatEnded || BossEntranceSequence.IsPlaying || damage <= 0 || health <= 0)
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
        {
            if (owningWave != null) owningWave.NotifyEnemyDefeated(this);
            Destroy(gameObject);
        }
    }

    private void RefreshHealthBar()
    {
        if (screenHealthBar != null)
            screenHealthBar.SetHealth(maxHealth > 0f ? health / maxHealth : 0f);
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
        isFlashing = true;
        ApplySpriteColor();
        yield return new WaitForSeconds(hitFlashDuration);

        isFlashing = false;
        ApplySpriteColor();

        hitFlashRoutine = null;
    }

    // 공장 벽 / 공원 울타리 / 경찰서 벽(BuildingWall)과 맵 경계(MapBounds)에 막힘.
    // 적은 transform으로 움직여서 물리 충돌이 안 되므로 직접 검사함. 막히면 벽을 따라 미끄러짐.
    private static int wallMask = -1;

    private static int WallMask
    {
        get
        {
            if (wallMask < 0)
                wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
            return wallMask;
        }
    }

    // 플레이 시작마다 정적 상태 초기화 (도메인 리로드를 꺼둔 프로젝트라 이전 플레이 값이 남음)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        wallMask = -1;
        flankCounter = 0;
        PlayerHit = null;
    }

    // 벽(BuildingWall/MapBounds)에 가리지 않고 목표가 보이는지. 벽 너머로는 공격/기절을 하지 않음
    private bool HasLineOfSight(Vector3 target)
    {
        int mask = WallMask;
        if (mask == 0) return true;
        return Physics2D.Linecast(transform.position, target, mask).collider == null;
    }

    private Vector3 StepBlockedByWalls(Vector3 from, Vector3 to)
    {
        int wallMask = WallMask;
        if (wallMask == 0 || from == to) return to;
        // 이미 벽 안에 끼어 있으면 빠져나올 수 있게 그냥 이동
        if (Physics2D.OverlapCircle(from, wallCheckRadius, wallMask) != null) return to;

        if (Physics2D.OverlapCircle(to, wallCheckRadius, wallMask) == null) return to;
        Vector3 slideX = new Vector3(to.x, from.y, to.z);
        if (Physics2D.OverlapCircle(slideX, wallCheckRadius, wallMask) == null) return slideX;
        Vector3 slideY = new Vector3(from.x, to.y, to.z);
        if (Physics2D.OverlapCircle(slideY, wallCheckRadius, wallMask) == null) return slideY;
        return from;
    }

    // 플레이어 추적: 벽에 막히면 EnemyNavigator 흐름장을 따라 입구로 돌아감 (0.1초마다 갱신)
    private const float NavRefreshInterval = 0.1f;
    private Vector3 navWaypoint;
    private float nextNavTime;

    // 끼임 감지: 이동하려는데 0.5초 동안 거의 못 움직이면 1초 동안 흐름장을 한 칸씩 정확히 따라감
    private const float StuckTime = 0.5f;
    private const float StrictDuration = 1f;
    private float stuckTimer;
    private float strictUntil;

    private void TrackStuck(Vector3 before, Vector3 after, Vector3 moveTarget)
    {
        bool wantsToMove = (moveTarget - before).sqrMagnitude > 0.0004f;
        float moved = (after - before).magnitude;
        if (wantsToMove && moved < moveSpeed * Time.deltaTime * 0.25f)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer >= StuckTime)
            {
                stuckTimer = 0f;
                strictUntil = Time.time + StrictDuration;
                nextNavTime = 0f;
            }
        }
        else stuckTimer = Mathf.Max(0f, stuckTimer - Time.deltaTime);
    }

    // 포위 조: 생성 순서대로 왼쪽, 오른쪽, 왼쪽, 오른쪽, 정면 반복 (보스는 항상 정면)
    private static readonly int[] FlankPattern = { -1, 1, -1, 1, 0 };
    private static int flankCounter;
    private int flankSide;
    private bool flankAssigned;

    private Vector3 ChaseWaypoint(Vector3 playerPosition)
    {
        if (!flankAssigned)
        {
            flankAssigned = true;
            flankSide = role == EnemyRole.Normal ? FlankPattern[flankCounter++ % FlankPattern.Length] : 0;
        }
        if (Time.time >= nextNavTime)
        {
            nextNavTime = Time.time + NavRefreshInterval;
            bool strict = Time.time < strictUntil;
            navWaypoint = EnemyNavigator.NextWaypoint(transform.position, playerPosition, wallCheckRadius,
                strict ? 0 : flankSide, strict);
        }
        navWaypoint.z = transform.position.z;
        return navWaypoint;
    }

    private IEnumerator Start()
    {
        bool chasePlayer = chaseTarget != null;
        PlayerHealth playerHealth = chasePlayer ? chaseTarget.GetComponent<PlayerHealth>() : null;
        PlayerMovement playerMovement = chasePlayer ? chaseTarget.GetComponent<PlayerMovement>() : null;
        if (!chasePlayer)
        {
            while (mapGenerator == null || !mapGenerator.isGenerated)
                yield return null;

            enemyPath = mapGenerator.enemyPath;
            if (enemyPath == null || enemyPath.Count == 0)
            {
                Destroy(gameObject);
                yield break;
            }

            if (!summonedOnPath)
            {
                transform.position = enemyPath[0];
                pathIndex = 1;
            }
        }

        while (BossEntranceSequence.IsPlaying) yield return null;

        nextSummonTime = Time.time + Mathf.Max(0.1f, traitSettings.summonInterval);
        nextGazeTime = Time.time + UnityEngine.Random.Range(traitSettings.gazeMinInterval, traitSettings.gazeMaxInterval);

        int walkFrameIndex = 0;
        float walkFrameAccumulator = 0f;
        SetFrame(walkRightFrames, walkFrameIndex);
        while (chasePlayer ? chaseTarget != null : pathIndex < enemyPath.Count)
        {
            if (BossEntranceSequence.IsPlaying) { yield return null; continue; }
            if (SummonIsDue) yield return SummonMonsters();
            if (chasePlayer && traitType == EnemyTraitType.TowerStun && playerMovement != null &&
                Time.time >= nextGazeTime && Vector2.Distance(transform.position, chaseTarget.position) <= traitSettings.gazeRange &&
                HasLineOfSight(chaseTarget.position))
            {
                playerMovement.Stun(traitSettings.effectDuration);
                nextGazeTime = Time.time + UnityEngine.Random.Range(traitSettings.gazeMinInterval, traitSettings.gazeMaxInterval);
            }
            if (!chasePlayer && traitSettings.rangedAttackRange > 0f && baseHealth != null &&
                Vector2.Distance(transform.position, enemyPath[enemyPath.Count - 1]) <= traitSettings.rangedAttackRange)
            {
                if (spriteRenderer != null)
                    spriteRenderer.flipX = enemyPath[enemyPath.Count - 1].x < transform.position.x;
                yield return PlayAttackAndDamageBase();
                continue;
            }
            Vector3 target = chasePlayer ? chaseTarget.position : enemyPath[pathIndex];
            float attackRange = Mathf.Max(playerAttackRange, traitSettings.rangedAttackRange);
            if (chasePlayer && playerHealth != null && Vector2.Distance(transform.position, target) <= attackRange &&
                HasLineOfSight(target))
            {
                if (spriteRenderer != null && Mathf.Abs(target.x - transform.position.x) > 0.001f)
                    spriteRenderer.flipX = target.x < transform.position.x;
                yield return PlayAttackAndDamagePlayer(playerHealth);
                continue;
            }
            // 안전장치: 맵 밖에 있으면(경계벽 바깥) 길을 못 찾으므로 맵 안 가장 가까운 칸으로 옮김
            if (chasePlayer && CityMap.Instance != null && !CityMap.Instance.Contains(transform.position))
                transform.position = EnemyNavigator.NearestWalkable(transform.position);
            Vector3 previousPosition = transform.position;
            Vector3 moveTarget = chasePlayer ? ChaseWaypoint(target) : target;
            if (spriteRenderer != null && Mathf.Abs(moveTarget.x - transform.position.x) > 0.001f)
                spriteRenderer.flipX = moveTarget.x < transform.position.x;
            transform.position = StepBlockedByWalls(transform.position, Vector3.MoveTowards(transform.position, moveTarget, moveSpeed * Time.deltaTime));
            if (chasePlayer) TrackStuck(previousPosition, transform.position, moveTarget);
            if (!chasePlayer && Vector3.Distance(transform.position, target) < 0.001f) pathIndex++;
            if (transform.position != previousPosition && walkRightFrames != null && walkRightFrames.Length > 0)
            {
                walkFrameAccumulator += Time.deltaTime;
                float frameDelay = 1f / Mathf.Max(0.1f, walkFramesPerSecond);
                int steps = Mathf.FloorToInt(walkFrameAccumulator / frameDelay);
                if (steps > 0)
                {
                    walkFrameAccumulator -= steps * frameDelay;
                    walkFrameIndex = (walkFrameIndex + steps) % walkRightFrames.Length;
                    SetFrame(walkRightFrames, walkFrameIndex);
                }
            }
            yield return null;
        }

        if (chasePlayer) yield break;

        hasReachedEnd = true;
        while (hasReachedEnd)
        {
            if (BossEntranceSequence.IsPlaying) { yield return null; continue; }
            if (SummonIsDue) yield return SummonMonsters();
            yield return PlayAttackAndDamageBase();
        }
    }

    private IEnumerator PlayAttackAndDamageBase()
    {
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
                if (traitType == EnemyTraitType.Summon && hasReachedEnd && baseHealth != null)
                {
                    Vector3 origin = spriteRenderer != null ? spriteRenderer.bounds.center : transform.position;
                    NecromancerSpellFlash.Show(origin, enemyPath[enemyPath.Count - 1] + Vector3.up * 0.35f,
                        spriteRenderer != null ? spriteRenderer.sortingLayerID : 0);
                }
                ApplyAttack();
                damageApplied = true;
            }
            yield return new WaitForSeconds(frameDelay);
        }
        if (!damageApplied) ApplyAttack();
        float animationDuration = attackRightFrames.Length * frameDelay;
        float remainingInterval = Mathf.Max(0f, attackInterval - animationDuration);
        if (remainingInterval > 0f) yield return new WaitForSeconds(remainingInterval);
    }

    private IEnumerator PlayAttackAndDamagePlayer(PlayerHealth target)
    {
        if (attackRightFrames == null || attackRightFrames.Length == 0)
        {
            ApplyAttackToPlayer(target);
            yield return new WaitForSeconds(attackInterval);
            yield break;
        }
        int hitFrame = Mathf.Clamp(attackHitFrame, 0, attackRightFrames.Length - 1);
        float frameDelay = 1f / Mathf.Max(0.1f, attackFramesPerSecond);
        for (int i = 0; i < attackRightFrames.Length; i++)
        {
            SetFrame(attackRightFrames, i);
            if (i == hitFrame) ApplyAttackToPlayer(target);
            yield return new WaitForSeconds(frameDelay);
        }
        float remainingInterval = Mathf.Max(0f, attackInterval - attackRightFrames.Length * frameDelay);
        if (remainingInterval > 0f) yield return new WaitForSeconds(remainingInterval);
    }

    private void ApplyAttackToPlayer(PlayerHealth target)
    {
        if (traitType == EnemyTraitType.TowerStun || combatEnded || BossEntranceSequence.IsPlaying ||
            health <= 0 || target == null || attackDamage <= 0f) return;
        // 피격 순간에 다시 확인: 공격 동작 중에 사거리 밖으로 피했거나 벽 뒤로 숨었으면 빗나감
        float reach = Mathf.Max(playerAttackRange, traitSettings.rangedAttackRange) + 0.4f;
        if (Vector2.Distance(transform.position, target.transform.position) > reach ||
            !HasLineOfSight(target.transform.position)) return;
        if (target.TakeDamage(attackDamage))
        {
            NotifyAttackHit();
            PlayerHit?.Invoke(this, attackDamage);
        }
    }

    private void ApplyAttack()
    {
        // Medusa's stun is handled separately and does not deal health damage.
        if (traitType == EnemyTraitType.TowerStun) return;
        if (combatEnded || BossEntranceSequence.IsPlaying || health <= 0 || baseHealth == null || baseHealth.currentHealth <= 0f || attackDamage <= 0f) return;
        if (traitSettings.rangedAttackRange <= 0f)
        {
            float before = baseHealth.currentHealth;
            baseHealth.TakeDamage(attackDamage);
            if (baseHealth.currentHealth < before) NotifyAttackHit();
            return;
        }
        Vector3 destination = enemyPath[enemyPath.Count - 1] + Vector3.up * 0.35f;
        Vector3 origin = spriteRenderer != null ? spriteRenderer.bounds.center : transform.position;
        EnemyArrow.Launch(origin, destination, baseHealth, attackDamage, traitSettings.arrowSpeed,
            spriteRenderer != null ? spriteRenderer.sortingLayerID : 0, this);
    }

    // Called after confirmed damage, including projectile arrival. Never heals on animation alone.
    public void NotifyAttackHit()
    {
        if (combatEnded || health <= 0 || traitType != EnemyTraitType.LifeSteal || traitSettings.healPerAttack <= 0) return;
        float missing = Mathf.Max(0, Mathf.FloorToInt(maxHealth) - health);
        if (missing == 0) return;
        health += Mathf.Min(missing, traitSettings.healPerAttack);
        RefreshHealthBar();
    }

    private void SetFrame(Sprite[] frames, int index)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;

        if (frames[index] != null)
            spriteRenderer.sprite = frames[index];
    }

}
