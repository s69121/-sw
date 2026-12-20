using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 적 역할을 구분함.
public enum EnemyRole
{
    [InspectorName("일반 적")] Normal,
    [InspectorName("중간 보스")] MidBoss,
    [InspectorName("최종 보스")] FinalBoss
}

// 적 특수 능력 종류를 지정함.
public enum EnemyTraitType
{
    [InspectorName("없음")] None,
    [InspectorName("빠른 이동")] FastMovement,
    [InspectorName("타격 횟수형 체력")] HitCountHealth,
    [InspectorName("원거리 공격")] RangedAttack,
    [InspectorName("투명화")] Invisibility,
    [InspectorName("타워 기절")] TowerStun,
    [InspectorName("생명력 흡수")] LifeSteal,
    [InspectorName("적 소환")] Summon
}

[Serializable]
// 특수 능력 수치와 소환 대상을 설정함.
public class EnemyTraitSettings
{
    [InspectorName("체력 감소에 필요한 피격 횟수"), Tooltip("스켈레톤: 이 횟수만큼 공격을 받으면 체력이 1 감소합니다. 0이면 비활성화합니다.")]
    [Min(0)] public int hitsPerHealthLoss;

    [InspectorName("원거리 공격 사거리"), Tooltip("원거리 공격의 사거리")]
    [Min(0f)] public float rangedAttackRange;


    [InspectorName("효과 지속 시간(초)"), Tooltip("고스트 투명화 또는 메두사의 플레이어 기절 지속 시간(초)")]
    [Min(0f)] public float effectDuration;

    [InspectorName("투명화 해제 시간(초)"), Tooltip("고스트: 투명화 사이에 모습을 드러내는 시간(초)")]
    [Min(0.1f)] public float invisibilityInterval = 6f;

    [InspectorName("투명화 중 불투명도"), Tooltip("투명화 중 플레이어에게 보이는 불투명도. 타워는 이때 조준하지 못합니다.")]
    [Range(0f, 1f)] public float invisibleOpacity = 0.18f;


    [InspectorName("공격 적중 시 회복량"), Tooltip("뱀파이어가 공격 적중 시 회복하는 체력")]
    [Min(0)] public int healPerAttack;

    [InspectorName("소환할 적 프리팹"), Tooltip("네크로맨서가 소환하는 적 프리팹")]
    public GameObject summonPrefab;

    [InspectorName("소환할 적 프리팹 목록"), Tooltip("소환할 적 종류. 목록이 비어 있으면 소환할 적 프리팹을 사용합니다. 보스와 소환사는 제외됩니다.")]
    public GameObject[] summonPrefabs;

    [InspectorName("동시 소환수 최대 수"), Tooltip("이 소환사가 동시에 유지하는 소환수 상한")]
    [Min(1)] public int maxLivingSummons = 6;

    [InspectorName("소환 간격(초)"), Tooltip("한 무리 안에서 소환수들이 나타나는 시간 간격(초)")]
    [Min(0f)] public float summonSpawnDelay = 0.25f;


    [InspectorName("한 번에 소환하는 수"), Tooltip("한 번에 소환하는 적 수")]
    [Min(0)] public int summonCount;

    [InspectorName("소환 주기(초)"), Tooltip("몬스터 소환 간격(초)")]
    [Min(0f)] public float summonInterval;
}

public class Enemy : MonoBehaviour
{
    // 적 이름·역할·특수 능력을 설정함.
    [Header("적 기본 설정")]
    [SerializeField, InspectorName("표시 이름")] private string displayName = "Zombie";
    [SerializeField, InspectorName("적 역할")] private EnemyRole role = EnemyRole.Normal;
    [SerializeField, InspectorName("특수 능력")] private EnemyTraitType traitType = EnemyTraitType.None;
    // 특수 능력 설명을 저장함.
    [SerializeField, TextArea(2, 4), InspectorName("특수 능력 설명")] private string traitMemo = "기본 적. 특수 능력 없음.";
    [SerializeField, InspectorName("특수 능력 설정")] private EnemyTraitSettings traitSettings = new EnemyTraitSettings();

    // 이동 속도·체력·공격 범위를 설정함.
    [Header("이동 및 전투")]
    [InspectorName("이동 속도"), Min(0f)] public float moveSpeed = 2f;
    [Tooltip("벽(BuildingWall)/맵 경계에 막히는지 검사할 때 쓰는 몸 반지름")]
    [InspectorName("벽 검사 반지름"), Min(0.01f)] public float wallCheckRadius = 0.3f;
    [InspectorName("현재 체력"), Min(1)] public float health = 100f;
    [InspectorName("공격력"), Min(0f)] public float attackDamage = 1f;
    [InspectorName("공격 간격(초)"), Min(0.05f)] public float attackInterval = 1f;
    [InspectorName("플레이어 공격 사거리"), Min(0f)] public float playerAttackRange = 0.8f;
    [InspectorName("최대 체력"), Min(1f)] public float maxHealth = 100f;
    [InspectorName("기존 체력바 위치")] public Transform healthBar;

    // 화면 체력바 크기와 피해 표시 지연을 설정함.
    [Header("화면 체력바")]
    private bool deathSoundPlayed = false;
    [InspectorName("체력바 크기"), Tooltip("화면에 표시되는 체력바의 너비와 높이입니다.")] public Vector2 healthBarScreenSize = new Vector2(56f, 5f);
    [InspectorName("화면 가장자리 여백"), Min(0f)] public float healthBarEdgePadding = 18f;
    [InspectorName("피해 표시 대기 시간(초)"), Min(0f)] public float damageTrailHold = 0.035f;
    [InspectorName("피해 표시 지속 시간(초)"), Min(0.01f)] public float damageTrailDuration = 0.18f;

    // 걷기·공격 스프라이트와 속도를 설정함.
    [Header("오른쪽 방향 스프라이트 애니메이션")]
    [SerializeField, InspectorName("스프라이트 렌더러")] private SpriteRenderer spriteRenderer;
    [SerializeField, InspectorName("걷기 애니메이션 프레임")] private Sprite[] walkRightFrames;
    [SerializeField, InspectorName("공격 애니메이션 프레임")] private Sprite[] attackRightFrames;
    [SerializeField, InspectorName("원거리 투사체 스프라이트")] private Sprite rangedProjectileSprite;
    [SerializeField, InspectorName("걷기 프레임 속도(초당)"), Min(0.1f)] private float walkFramesPerSecond = 8f;
    [SerializeField, InspectorName("공격 프레임 속도(초당)"), Min(0.1f)] private float attackFramesPerSecond = 8f;
    [SerializeField, InspectorName("공격 적중 프레임"), Min(0)] private int attackHitFrame = 2;
    [SerializeField, InspectorName("피격 섬광 지속 시간(초)"), Min(0.01f)] private float hitFlashDuration = 0.08f;

    // 화면 밖으로 멀리 뒤처진 일반 적을 플레이어 앞쪽 화면 밖으로 옮김 (뱀파이어 서바이벌식). 보스는 제외.
    [Header("뒤처짐 재배치")]
    [SerializeField, InspectorName("뒤처지면 앞으로 재배치"), Tooltip("일반 적이 화면 밖 멀리 떨어진 채 대기 시간이 지나면 플레이어 앞쪽 화면 밖으로 옮깁니다.")]
    private bool relocateWhenLeftBehind = true;
    [SerializeField, InspectorName("재배치까지 대기(초)"), Min(0.5f)] private float relocateDelay = 4f;


    private Transform chaseTarget;
    private EnemyActionSound enemyActionSound;
    private float slowAmount;
    private float slowUntil;
    private float EffectiveMoveSpeed => moveSpeed * (Time.time < slowUntil ? 1f - slowAmount : 1f);
    private int receivedHits;
    private Color originalSpriteColor = Color.white;
    private Coroutine hitFlashRoutine;
    private EnemyHealthBar screenHealthBar;
    private Collider2D enemyCollider;
    private List<Collider2D> bossContacts;
    private Dictionary<EntityId, float> nextTowerContactHit;
    private bool isInvisible;
    private bool isFlashing;
    private float nextVisibilityChange;
    public bool HealthBarVisible => !isInvisible && !IsFinalBoss && (!IsPortal || isActiveAndEnabled);
    private bool combatEnded;
    public bool CombatEnded => combatEnded;
    public bool IsPortal { get; set; }
    public event Action PortalBroken;
    public Transform RallyPoint { get; set; }
    public Action<Enemy> TrackSummon { get; set; }
    public bool IsTargetable => health > 0 && !isInvisible && !combatEnded && (!IsPortal || isActiveAndEnabled);
    public bool IsFinalBoss => role == EnemyRole.FinalBoss;
    public bool IsMidBoss => role == EnemyRole.MidBoss;
    public Sprite PresentationSprite => spriteRenderer != null ? spriteRenderer.sprite : null;

    // 전투 종료 시 적의 동작을 멈춤.
    public void StopCombat()
    {
        combatEnded = true;
        StopAllCoroutines();
        isFlashing = false;
        ApplySpriteColor();
    }

    // 자연 소멸은 공격 횟수나 플레이어 처치 기록에 포함하지 않는다.
    public void DrainDaylightHealth(float fraction)
    {
        if (IsPortal || IsFinalBoss || combatEnded || health <= 0f || fraction <= 0f) return;
        float loss = maxHealth * fraction;
        if (health <= loss)
        {
            ClearAtWaveEnd();
            return;
        }
        health -= loss;
        RefreshHealthBar();
    }

    // 체력을 소진하고 1초간 사라짐.
    public void ClearAtWaveEnd()
    {
        if (combatEnded || health <= 0) return;
        combatEnded = true;
        StopAllCoroutines();
        if (enemyCollider != null) enemyCollider.enabled = false;
        float selfDamage = health;
        health = Mathf.Max(0f, health - selfDamage);
        isInvisible = false;
        isFlashing = false;
        ApplySpriteColor();
        RefreshHealthBar();
        if (screenHealthBar != null) screenHealthBar.FadeOut(1f);
        StartCoroutine(FadeOutAndDestroy());
    }

    private IEnumerator FadeOutAndDestroy()
    {
        if (spriteRenderer == null) { Destroy(gameObject, 1f); yield break; }
        Color color = spriteRenderer.color;
        for (float elapsed = 0f; elapsed < 1f; elapsed += Time.deltaTime)
        {
            color.a = originalSpriteColor.a * (1f - elapsed);
            spriteRenderer.color = color;
            yield return null;
        }
        color.a = 0f;
        spriteRenderer.color = color;
        Destroy(gameObject);
    }
    private bool playerWasNear;
    private WaveSystem owningWave;
    private float nextSummonTime;
    private readonly List<Enemy> livingSummons = new List<Enemy>();
    public string DisplayName => displayName;
    public GameObject QuestSourcePrefab { get; set; }
    public bool SummonedByFinalBoss { get; set; }
    public string TraitDescription => traitMemo;


    // 적이 플레이어를 때렸을 때 (공격한 적, 피해량). UI/통계용
    public static event Action<Enemy, float> PlayerHit;

    public void SetWaveSystem(WaveSystem wave) { owningWave = wave; }
    private Collider2D chaseCollider;

    public void SetChaseTarget(Transform target)
    {
        chaseTarget = target;
        chaseCollider = target ? target.GetComponent<Collider2D>() : null;
    }

    // 벽에 붙으면 몸 중심은 벽에 걸릴 수 있으므로 이동 판정과 같은 발 중심을 사용한다.
    private Vector3 TargetPoint(Transform target) =>
        target == chaseTarget && chaseCollider && chaseCollider.isActiveAndEnabled
            ? chaseCollider.bounds.center : target.position;

    // 소환 몹이 소환사의 웨이브와 플레이어 대상을 이어받음.
    public void InitializeSummoned(Enemy summoner)
    {
        owningWave = summoner.owningWave;
        SetChaseTarget(summoner.chaseTarget);
        TrackSummon = summoner.TrackSummon;
        TrackSummon?.Invoke(this);
    }

    private bool SummonIsDue => traitType == EnemyTraitType.Summon && health > 0 &&
        Time.time >= nextSummonTime &&
        traitSettings.summonCount > 0 && traitSettings.summonInterval > 0f;

    // 설정된 적을 소환해 웨이브의 생존 목록에 등록함.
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
        // 소환 중 공격 애니메이션을 재생함.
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
            if (owningWave != null && !owningWave.CanSpawnRegular) yield break;
            Vector3 spawnPosition = owningWave != null
                ? owningWave.GetSafeSpawnPosition(transform.position)
                : transform.position;
            GameObject prefab = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            GameObject instance = Instantiate(prefab, spawnPosition, Quaternion.identity);
            // 한 무리당 소환 효과음 1회 재생
            if (i == 0)
            {
                enemyActionSound?.PlaySummonSound(chaseTarget);
            }
            Enemy unit = instance.GetComponent<Enemy>();
            unit.QuestSourcePrefab = prefab;
            unit.InitializeSummoned(this);
            livingSummons.Add(unit);
            if (owningWave != null) owningWave.RegisterEnemy(unit);
        }
        SetFrame(walkRightFrames, 0);
    }

    // 스프라이트·체력바·초기 상태를 준비함.
    private void Awake()
    {
        enemyActionSound = GetComponent<EnemyActionSound>();
        ActorDepthSorting.Attach(gameObject, transform);
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        enemyCollider = GetComponent<Collider2D>();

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
        InitBody();
    }

    // 투명화 능력을 시간에 맞춰 전환함.
    private void Update()
    {
        if (IsPortal) return;
        if (combatEnded || BossEntranceSequence.IsPlaying) return;
        if (chaseTarget != null && health > 0)
        {
            Vector3 point = TargetPoint(chaseTarget);
            bool near = Vector2.Distance(transform.position, point) <= playerAttackRange && HasLineOfSight(point);
            if (near && !playerWasNear) ApplyAttackToPlayer(chaseTarget.GetComponent<PlayerHealth>());
            playerWasNear = near;
        }
        // 적끼리 밀어내기: 이동 중이든 공격 중이든 매 프레임 적용 (공격하느라 멈춘 적도 겹치지 않게)
        if (chaseTarget != null && health > 0)
        {
            Vector3 push = SeparationStep();
            if (push != Vector3.zero) transform.position = StepBlockedByWalls(transform.position, transform.position + push);
        }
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

    private void FixedUpdate()
    {
        if ((!IsMidBoss && !IsFinalBoss) || !IsTargetable ||
            BossEntranceSequence.IsPlaying || attackDamage <= 0f ||
            enemyCollider == null || !enemyCollider.enabled)
            return;

        // 보스는 Transform으로 이동하므로 몸체 콜라이더가 겹치는 타워를 직접 확인한다.
        bossContacts ??= new List<Collider2D>();
        nextTowerContactHit ??= new Dictionary<EntityId, float>();
        var filter = new ContactFilter2D().NoFilter();
        filter.useTriggers = false;
        int count = enemyCollider.Overlap(filter, bossContacts);
        float now = Time.fixedTime;

        for (int i = 0; i < count; i++)
        {
            TowerHealth tower = bossContacts[i].GetComponentInParent<TowerHealth>();
            if (tower == null || !tower.isActiveAndEnabled || tower.currentHealth <= 0f)
                continue;

            EntityId towerId = tower.GetEntityId();
            if (nextTowerContactHit.TryGetValue(towerId, out float nextHit) && now < nextHit)
                continue;

            nextTowerContactHit[towerId] = now + Mathf.Max(0.05f, attackInterval);
            tower.TakeDamage(attackDamage);
        }
    }

    // 투명 상태와 체력바 표시를 갱신함.
    private void SetInvisible(bool value)
    {
        isInvisible = value;
        enemyCollider.enabled = !value;
        ApplySpriteColor();
        if (screenHealthBar != null) screenHealthBar.SetVisible(!value);
    }

    // 피격 섬광과 투명 효과를 색상에 적용함.
    private void ApplySpriteColor()
    {
        if (spriteRenderer == null) return;
        Color color = isFlashing ? Color.red : originalSpriteColor;
        color.a = originalSpriteColor.a * (isInvisible ? traitSettings.invisibleOpacity : 1f);
        spriteRenderer.color = color;
    }

    public void TakeDamage(float damage)
    {
        ApplyDamage(damage);
    }

    public void ApplySlow(float amount, float duration)
    {
        if (!IsTargetable || amount <= 0f || duration <= 0f) return;

        slowAmount = Mathf.Clamp01(amount);
        slowUntil = Time.time + duration;
    }

    // BladeTower의 피해 요청을 공통 처리로 전달함.
    public void TakeDamageBlade(float damage)
    {
        ApplyDamage(damage);
    }

    // 피격 횟수 특성을 반영하고 체력·체력바·사망을 처리함.
    private void ApplyDamage(float damage)
    {
        if (combatEnded || BossEntranceSequence.IsPlaying || damage <= 0 || health <= 0 ||
            (IsPortal && !isActiveAndEnabled))
            return;
        if (this is DemonKingBoss demonKing)
            damage = demonKing.ReduceDamageWithShield(damage);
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
            if (IsPortal)
            {
                StopAllCoroutines();
                combatEnded = true;
                enemyCollider.enabled = false;
                isFlashing = false;
                ApplySpriteColor();
                enabled = false;
                PortalBroken?.Invoke();
                return;
            }
            QuestManager.Instance?.RecordEnemyDefeat(this);
            if (owningWave != null) owningWave.NotifyEnemyDefeated(this);
            {
                PlayDeathSound();
                Destroy(gameObject);
            }
        }
    }

    // 현재 체력 비율을 체력바에 반영함.
    public void BeginPortalDefense()
    {
        Bounds bounds = spriteRenderer.bounds;
        Vector3 below = new Vector3(bounds.center.x, bounds.min.y - 0.25f, transform.position.z);
        if (screenHealthBar) screenHealthBar.BeginPortalProgress(transform.InverseTransformPoint(below));
    }

    public void SetPortalProgress(float progress)
    {
        if (screenHealthBar) screenHealthBar.SetHealth(progress);
    }

    public void StabilizePortal()
    {
        if (screenHealthBar) Destroy(screenHealthBar.gameObject);
        originalSpriteColor = new Color(0.08f, 0.55f, 1f);
        ApplySpriteColor();
    }

    private void RefreshHealthBar()
    {
        if (screenHealthBar != null)
            screenHealthBar.SetHealth(maxHealth > 0f ? health / maxHealth : 0f);
    }

    // 피격 섬광을 시작함.
    private void PlayHitFlash()
    {
        if (spriteRenderer == null)
            return;

        if (hitFlashRoutine != null)
            StopCoroutine(hitFlashRoutine);

        hitFlashRoutine = StartCoroutine(HitFlashRoutine());
    }

    // 피격 색을 원래 색으로 되돌림.
    private IEnumerator HitFlashRoutine()
    {
        isFlashing = true;
        ApplySpriteColor();
        yield return new WaitForSeconds(hitFlashDuration);

        isFlashing = false;
        ApplySpriteColor();

        hitFlashRoutine = null;
    }

    // 벽과 맵 경계를 직접 검사해 이동을 막거나 미끄러뜨림.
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
        relocateFrame = -1;
        relocationsThisFrame = 0;
        PlayerHit = null;
        ActiveEnemies.Clear();
        SeparationEnabled = true;
        SeparationStrength = 4f;
    }

    // ===== 적끼리 밀어내기 (가벼운 충돌) =====
    // 서로 겹치면 떨어지는 방향으로 밀어서 좁은 골목/문에서 한 줄로 늘어서게 함. 보스는 무거워서 잘 안 밀림.
    public static readonly List<Enemy> ActiveEnemies = new List<Enemy>();
    public static bool SeparationEnabled = true;
    public static float SeparationStrength = 4f;   // 겹쳤을 때 밀어내는 속도(유닛/초)

    [Header("Body (enemy separation)")]
    [Tooltip("다른 적과 겹치지 않으려는 몸 반지름. 0 이하면 충돌체 크기로 자동 계산")]
    [SerializeField] private float bodyRadius = -1f;
    [Tooltip("밀리는 정도의 무게. 0 이하면 자동 (일반 1, 보스 5)")]
    [SerializeField] private float bodyMass = -1f;
    private float radius, mass;

    private void OnEnable() { if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this); }
    private void OnDisable() { ActiveEnemies.Remove(this); }

    private void InitBody()
    {
        radius = bodyRadius;
        if (radius <= 0f)
        {
            Collider2D col = GetComponent<Collider2D>();
            radius = col != null ? Mathf.Clamp(Mathf.Min(col.bounds.extents.x, col.bounds.extents.y) * 0.8f, 0.25f, 1f) : 0.35f;
        }
        mass = bodyMass > 0f ? bodyMass : (role == EnemyRole.Normal ? 1f : 5f);
    }

    // 겹친 적들에게서 떨어지는 이동량 (이번 프레임)
    private Vector3 SeparationStep()
    {
        if (!SeparationEnabled || SeparationStrength <= 0f) return Vector3.zero;
        Vector2 me = transform.position;
        Vector2 push = Vector2.zero;
        for (int i = 0; i < ActiveEnemies.Count; i++)
        {
            Enemy other = ActiveEnemies[i];
            if (other == null || other == this || other.health <= 0) continue;
            Vector2 d = me - (Vector2)other.transform.position;
            float minDist = radius + other.radius;
            float sq = d.sqrMagnitude;
            if (sq >= minDist * minDist) continue;
            float dist = Mathf.Sqrt(sq);
            Vector2 dir = dist > 0.0001f ? d / dist : UnityEngine.Random.insideUnitCircle.normalized;
            float overlap = (minDist - dist) / minDist;               // 0~1
            float share = other.mass / (mass + other.mass);          // 가벼운 쪽이 더 많이 밀림
            push += dir * overlap * share * 2f;
        }
        if (push == Vector2.zero) return Vector3.zero;
        float max = SeparationStrength * Time.deltaTime;
        return (Vector3)Vector2.ClampMagnitude(push * SeparationStrength * Time.deltaTime, max);
    }

    // 벽(BuildingWall/MapBounds)에 가리지 않고 목표가 보이는지. 벽 너머로는 공격/기절을 하지 않음
    public float PushByPlayer(Vector2 step)
    {
        if (IsPortal || IsMidBoss || IsFinalBoss) return 0f;
        Vector3 before = transform.position;
        transform.position = StepBlockedByWalls(before, before + (Vector3)step);
        return Vector2.Dot((Vector2)(transform.position - before), step.normalized);
    }

    // 적과 목표 사이 전체 구간에서 벽을 검사한다.
    private bool HasLineOfSight(Vector3 target)
    {
        return Physics2D.Linecast(transform.position, target, WallMask).collider == null;
    }

    private Vector3 StepBlockedByWalls(Vector3 from, Vector3 to)
    {
        return EnemyNavigator.MoveAlongWalls(from, to, wallCheckRadius, WallMask);
    }

    // 벽 회피 길찾기 지점을 0.1초마다 갱신함.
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
        if (wantsToMove && moved < EffectiveMoveSpeed * Time.deltaTime * 0.25f)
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

    // 일반 몹의 접근 방향을 좌·우·정면 순서로 배정함.
    private static readonly int[] FlankPattern = { -1, 1, -1, 1, 0 };
    private static int flankCounter;
    private int flankSide;
    private bool flankAssigned;
    private TowerStat nearbyTower;

    // 타워 체력 컴포넌트 위치를 공격 목표로 반환함.
    private Vector3 TowerPosition(TowerStat tower)
    {
        TowerHealth health = tower.GetComponentInParent<TowerHealth>();
        if (health == null) health = tower.GetComponentInChildren<TowerHealth>();
        return health != null ? health.transform.position : tower.transform.position;
    }

    // 현재 적과 가장 가까운 타워를 찾음. 플레이어와의 비교는 호출부에서 매 프레임 수행함.
    private TowerStat FindNearestTower()
    {
        nearbyTower = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (TowerStat tower in FindObjectsOfType<TowerStat>())
        {
            if (tower == null || !tower.isActiveAndEnabled) continue;
            TowerHealth health = tower.GetComponentInParent<TowerHealth>();
            if (health != null && health.currentHealth <= 0f) continue;
            float distance = ((Vector2)(TowerPosition(tower) - transform.position)).sqrMagnitude;
            if (distance < nearestDistance) { nearestDistance = distance; nearbyTower = tower; }
        }
        return nearbyTower;
    }

    // 벽 회피 지점과 측면 접근 방향을 계산함.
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

    // 플레이어·타워 추적, 공격, 특수 능력과 걷기 애니메이션을 처리함.
    private IEnumerator Start()
    {
        if (IsPortal) yield break;
        while (chaseTarget == null) yield return null;
        PlayerHealth playerHealth = chaseTarget.GetComponent<PlayerHealth>();
        PlayerMovement playerMovement = chaseTarget.GetComponent<PlayerMovement>();

        while (BossEntranceSequence.IsPlaying) yield return null;

        nextSummonTime = Time.time + Mathf.Max(0.1f, traitSettings.summonInterval);
        int walkFrameIndex = 0;
        float walkFrameAccumulator = 0f;
        SetFrame(walkRightFrames, walkFrameIndex);
        while (chaseTarget != null)
        {
            if (BossEntranceSequence.IsPlaying) { yield return null; continue; }
            if (SummonIsDue) yield return SummonMonsters();
            TowerStat towerTarget = FindNearestTower();
            Vector3 playerPoint = TargetPoint(chaseTarget);
            bool towerIsCloser = !IsMidBoss && !IsFinalBoss && towerTarget != null &&
                ((Vector2)(TowerPosition(towerTarget) - transform.position)).sqrMagnitude <
                ((Vector2)(playerPoint - transform.position)).sqrMagnitude;
            float attackRange = traitSettings.rangedAttackRange > 0f
                ? traitSettings.rangedAttackRange
                : playerAttackRange;
            if (towerIsCloser && Vector2.Distance(transform.position, TowerPosition(towerTarget)) <= attackRange &&
                HasLineOfSight(TowerPosition(towerTarget)))
            {
                Vector3 targetPosition = TowerPosition(towerTarget);
                if (spriteRenderer != null && Mathf.Abs(targetPosition.x - transform.position.x) > 0.001f)
                    spriteRenderer.flipX = targetPosition.x < transform.position.x;
                yield return PlayAttackAndDamageTower(towerTarget);
                continue;
            }
            Vector3 target = towerIsCloser ? TowerPosition(towerTarget) : playerPoint;
            if (RallyPoint && Vector2.Distance(transform.position, RallyPoint.position) <= 2.5f)
                RallyPoint = null;
            if (!towerIsCloser && playerHealth != null && Vector2.Distance(transform.position, target) <= attackRange &&
                HasLineOfSight(target))
            {
                if (spriteRenderer != null && Mathf.Abs(target.x - transform.position.x) > 0.001f)
                    spriteRenderer.flipX = target.x < transform.position.x;
                yield return PlayAttackAndDamagePlayer(playerHealth);
                continue;
            }
            // 플레이어를 쫓다가 화면 밖 멀리 뒤처지면 앞쪽으로 재배치 (타워로 가는 중이면 제외)
            if (towerIsCloser) leftBehindTimer = 0f;
            else if (TryRelocateAhead(playerMovement)) { yield return null; continue; }
            // 안전장치: 맵 밖에 있으면(경계벽 바깥) 길을 못 찾으므로 맵 안 가장 가까운 칸으로 옮김
            if (CityMap.Instance != null && !CityMap.Instance.Contains(transform.position))
            {
                Vector3 nearest = EnemyNavigator.NearestWalkable(transform.position);
                if (!PortalSiegeManager.BlocksEnemyEntry(transform.position, nearest, wallCheckRadius))
                    transform.position = nearest;
            }
            Vector3 previousPosition = transform.position;
            Vector3 moveTarget = ChaseWaypoint(RallyPoint ? RallyPoint.position : target);
            if (spriteRenderer != null && Mathf.Abs(moveTarget.x - transform.position.x) > 0.001f)
                spriteRenderer.flipX = moveTarget.x < transform.position.x;
            transform.position = StepBlockedByWalls(transform.position, Vector3.MoveTowards(transform.position, moveTarget, EffectiveMoveSpeed * Time.deltaTime));
            TrackStuck(previousPosition, transform.position, moveTarget);
            // 적이 실제로 이동할 때 접근 효과음 재생
            if (Vector2.Distance(
                previousPosition, transform.position) > 0.0001f)
            {
                enemyActionSound?.PlayApproachSound(chaseTarget);
            }
            else if (!PauseManager.IsPaused)
            {
                enemyActionSound?.StopApproachSound();
            }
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

    }

    // ===== 뒤처짐 재배치 =====
    private const float FarViewportMargin = 0.3f;   // 화면 밖으로 화면 크기의 30% 이상 벗어나야 '뒤처짐'
    private const float RelocateAngle = 90f;        // 플레이어 정면 기준 재배치 각도 범위
    private const int MaxRelocationsPerFrame = 3;   // 한 프레임에 옮기는 적 수 제한 (렉 방지)
    private static int relocateFrame = -1;
    private static int relocationsThisFrame;
    private float leftBehindTimer;

    private bool TryRelocateAhead(PlayerMovement movement)
    {
        if (!relocateWhenLeftBehind || role != EnemyRole.Normal || owningWave == null ||
            !owningWave.IsWaveActive || chaseTarget == null)
        {
            leftBehindTimer = 0f;
            return false;
        }
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        bool far = vp.x < -FarViewportMargin || vp.x > 1f + FarViewportMargin ||
                   vp.y < -FarViewportMargin || vp.y > 1f + FarViewportMargin;
        if (!far) { leftBehindTimer = 0f; return false; }

        leftBehindTimer += Time.deltaTime;
        if (leftBehindTimer < relocateDelay) return false;

        if (relocateFrame != Time.frameCount) { relocateFrame = Time.frameCount; relocationsThisFrame = 0; }
        if (relocationsThisFrame >= MaxRelocationsPerFrame) return false;
        relocationsThisFrame++;

        if (!TryFindAheadPosition(cam, movement, out Vector3 pos))
        {
            leftBehindTimer = relocateDelay * 0.5f;   // 자리가 없으면 잠시 뒤 다시 시도
            return false;
        }
        pos.z = transform.position.z;
        transform.position = pos;
        leftBehindTimer = 0f;
        nextNavTime = 0f;
        stuckTimer = 0f;
        strictUntil = 0f;
        playerWasNear = false;
        return true;
    }

    // 플레이어가 바라보는 방향의 화면 바로 바깥에서 걸어갈 수 있는 위치를 찾음 (WaveSystem 생성 조건과 같음)
    private bool TryFindAheadPosition(Camera cam, PlayerMovement movement, out Vector3 position)
    {
        position = Vector3.zero;
        Vector2 origin = chaseTarget.position;
        Vector2 facing = movement != null ? movement.FacingDirection : Vector2.down;
        if (facing.sqrMagnitude < 0.0001f) facing = Vector2.down;
        float depth = Mathf.Abs(cam.transform.position.z - chaseTarget.position.z);
        Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth)) - Vector3.one;
        Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth)) + Vector3.one;
        for (int attempt = 0; attempt < 8; attempt++)
        {
            float angle = UnityEngine.Random.Range(-RelocateAngle * 0.5f, RelocateAngle * 0.5f);
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * facing;
            float tx = dir.x > 0.0001f ? (max.x - origin.x) / dir.x :
                       dir.x < -0.0001f ? (min.x - origin.x) / dir.x : float.PositiveInfinity;
            float ty = dir.y > 0.0001f ? (max.y - origin.y) / dir.y :
                       dir.y < -0.0001f ? (min.y - origin.y) / dir.y : float.PositiveInfinity;
            float distance = Mathf.Min(tx > 0f ? tx : float.PositiveInfinity, ty > 0f ? ty : float.PositiveInfinity);
            if (float.IsInfinity(distance)) continue;
            Vector2 candidate = origin + dir * distance;
            if (!IsValidRelocation(candidate)) continue;
            position = candidate;
            return true;
        }
        return false;
    }

    private bool IsValidRelocation(Vector2 pos)
    {
        if (PortalSiegeManager.BlocksEnemyEntry(transform.position, pos, wallCheckRadius)) return false;
        CityMap map = CityMap.Instance;
        if (map != null)
        {
            Rect inner = map.Bounds;
            inner.xMin += 1f; inner.yMin += 1f; inner.xMax -= 1f; inner.yMax -= 1f;
            if (!inner.Contains(pos)) return false;
        }
        if (BuildingLayout.IsInsideAnyWallEnclosedSpace(pos)) return false;
        if (WallMask != 0 && Physics2D.OverlapCircle(pos, Mathf.Max(0.4f, wallCheckRadius), WallMask) != null) return false;
        return EnemyNavigator.CanReach(pos, TargetPoint(chaseTarget));
    }

    // 공격 애니메이션의 지정 프레임에 플레이어에게 피해를 줌.

    private IEnumerator PlayAttackAndDamagePlayer(PlayerHealth target)
    {
        // 접근 효과음 정지
        enemyActionSound?.StopApproachSound();

        if (isInvisible) SetInvisible(false);

        if (attackRightFrames == null ||
            attackRightFrames.Length == 0)
        {
            // 공격 효과음 재생
            enemyActionSound?.PlayAttackSound(chaseTarget);

            if (traitSettings.rangedAttackRange > 0f)
                StartCoroutine(FlyArrow(
                    target.transform,
                    () => ApplyAttackToPlayer(target)));
            else
                ApplyAttackToPlayer(target);

            yield return new WaitForSeconds(attackInterval);
            yield break;
        }

        int hitFrame = Mathf.Clamp(
            attackHitFrame, 0, attackRightFrames.Length - 1);

        float frameDelay =
            1f / Mathf.Max(0.1f, attackFramesPerSecond);

        for (int i = 0; i < attackRightFrames.Length; i++)
        {
            SetFrame(attackRightFrames, i);

            if (i == hitFrame && target != null &&
                HasLineOfSight(TargetPoint(target.transform)))
            {
                // 공격 프레임에 맞춰 효과음 재생
                enemyActionSound?.PlayAttackSound(chaseTarget);

                if (traitSettings.rangedAttackRange > 0f)
                    StartCoroutine(FlyArrow(
                        target.transform,
                        () => ApplyAttackToPlayer(target)));
                else
                    ApplyAttackToPlayer(target);
            }

            yield return new WaitForSeconds(frameDelay);
        }

        float remainingInterval = Mathf.Max(
            0f,
            attackInterval - attackRightFrames.Length * frameDelay);

        if (remainingInterval > 0f)
            yield return new WaitForSeconds(remainingInterval);
    }


    // 공격 애니메이션의 지정 프레임에 타워에 피해를 줌.

    private IEnumerator PlayAttackAndDamageTower(TowerStat target)
    {
        // 접근 효과음 정지
        enemyActionSound?.StopApproachSound();

        if (isInvisible) SetInvisible(false);

        if (attackRightFrames == null ||
            attackRightFrames.Length == 0)
        {
            // 공격 효과음 재생
            enemyActionSound?.PlayAttackSound(chaseTarget);

            TowerHealth towerHealth = target != null
                ? target.GetComponentInParent<TowerHealth>()
                : null;

            if (towerHealth == null && target != null)
                towerHealth = target.GetComponentInChildren<TowerHealth>();

            Transform hitTarget = towerHealth != null
                ? towerHealth.transform
                : target.transform;

            if (!HasLineOfSight(hitTarget.position)) yield break;
            if (traitSettings.rangedAttackRange > 0f)
                StartCoroutine(FlyArrow(hitTarget, () =>
                {
                    if (towerHealth != null && HasLineOfSight(towerHealth.transform.position))
                        towerHealth.TakeDamage(attackDamage);
                }));
            else if (towerHealth != null)
                towerHealth.TakeDamage(attackDamage);

            yield return new WaitForSeconds(attackInterval);
            yield break;
        }

        int hitFrame = Mathf.Clamp(
            attackHitFrame, 0, attackRightFrames.Length - 1);

        float frameDelay =
            1f / Mathf.Max(0.1f, attackFramesPerSecond);

        for (int i = 0; i < attackRightFrames.Length; i++)
        {
            SetFrame(attackRightFrames, i);

            if (i == hitFrame && target != null)
            {
                // 공격 효과음 재생
                enemyActionSound?.PlayAttackSound(chaseTarget);

                TowerHealth towerHealth =
                    target.GetComponentInParent<TowerHealth>();

                if (towerHealth == null)
                    towerHealth = target.GetComponentInChildren<TowerHealth>();

                Transform hitTarget = towerHealth != null
                    ? towerHealth.transform
                    : target.transform;

                if (!HasLineOfSight(hitTarget.position)) break;
                if (traitSettings.rangedAttackRange > 0f)
                    StartCoroutine(FlyArrow(hitTarget, () =>
                    {
                        if (towerHealth != null && HasLineOfSight(towerHealth.transform.position))
                            towerHealth.TakeDamage(attackDamage);
                    }));
                else if (towerHealth != null)
                    towerHealth.TakeDamage(attackDamage);
            }

            yield return new WaitForSeconds(frameDelay);
        }

        float remainingInterval = Mathf.Max(
            0f,
            attackInterval - attackRightFrames.Length * frameDelay);

        if (remainingInterval > 0f)
            yield return new WaitForSeconds(remainingInterval);
    }

    // 화살을 표적까지 빠르게 날리고 명중 피해를 적용함.
    private IEnumerator FlyArrow(Transform target, Action hit)
    {
        float visibleUntil = Time.time + 0.35f;
        GameObject arrow = new GameObject("Skeleton Arrow");
        arrow.transform.position = transform.position;
        arrow.transform.localScale = Vector3.one * 0.5f;
        ActorDepthSorting.Attach(arrow, arrow.transform);
        Transform visual = new GameObject("Arrow Sprite").transform;
        visual.SetParent(arrow.transform, false);
        visual.localPosition = -rangedProjectileSprite.bounds.center;
        SpriteRenderer renderer = visual.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = rangedProjectileSprite;
        renderer.sortingOrder = 1;

        while (target != null)
        {
            Vector3 point = TargetPoint(target);
            Vector2 direction = point - arrow.transform.position;
            if (direction.sqrMagnitude <= 0.05f * 0.05f) break;
            arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            Vector2 next = Vector2.MoveTowards(arrow.transform.position, point, 12f * Time.deltaTime);
            if (Physics2D.Linecast(arrow.transform.position, next, WallMask).collider != null)
            {
                Destroy(arrow);
                yield break;
            }
            arrow.transform.position = next;
            yield return null;
        }
        if (target != null && Physics2D.Linecast(arrow.transform.position, TargetPoint(target), WallMask).collider == null)
            hit();
        if (Time.time < visibleUntil) yield return new WaitForSeconds(visibleUntil - Time.time);
        Destroy(arrow);
    }

    // 플레이어 피해를 적용하고 생명력 흡수를 갱신함.
    private void ApplyAttackToPlayer(PlayerHealth target)
    {
        if (combatEnded || BossEntranceSequence.IsPlaying || health <= 0 || target == null || attackDamage <= 0f) return;
        // 근접 공격: 피격 순간에 다시 확인. 공격 동작 중에 사거리 밖으로 피했거나 벽 뒤로 숨었으면 빗나감
        Vector3 point = TargetPoint(target.transform);
        if (!HasLineOfSight(point)) return;
        if (traitSettings.rangedAttackRange <= 0f &&
            Vector2.Distance(transform.position, point) > playerAttackRange + 0.4f) return;
        if (!target.TakeDamage(attackDamage)) return;
        PlayerHit?.Invoke(this, attackDamage);
        if (traitType == EnemyTraitType.TowerStun)
        {
            float stunTime = traitSettings.effectDuration;
            chaseTarget.GetComponent<PlayerMovement>().Stun(stunTime);
            target.ShowStun(stunTime);
        }
        NotifyAttackHit();
    }

    // 공격 적중 시 뱀파이어의 체력을 회복함.
    public void NotifyAttackHit()
    {
        if (combatEnded || health <= 0 || traitType != EnemyTraitType.LifeSteal || traitSettings.healPerAttack <= 0) return;
        float missing = Mathf.Max(0, Mathf.FloorToInt(maxHealth) - health);
        if (missing == 0) return;
        health += Mathf.Min(missing, traitSettings.healPerAttack);
        RefreshHealthBar();
    }

    // 지정한 걷기 또는 공격 프레임을 표시함.
    private void SetFrame(Sprite[] frames, int index)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
            return;

        if (frames[index] != null)
            spriteRenderer.sprite = frames[index];
    }
    private void PlayDeathSound()
    {
        if (deathSoundPlayed)
            return;

        deathSoundPlayed = true;

        AudioManager.Instance?.PlayEnemyDeath(
            transform.position
        );
    }
}
