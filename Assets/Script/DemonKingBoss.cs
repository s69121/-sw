using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class DemonKingBoss : Enemy
{
    [Header("Boss Animation")]
    [SerializeField] private Sprite[] bossWalkFrames = Array.Empty<Sprite>();
    [SerializeField] private Sprite[] bossAttackFrames = Array.Empty<Sprite>();
    [SerializeField, Min(1f)] private float bossWalkRate = 10f;
    [SerializeField, Min(1f)] private float bossAttackRate = 10f;
    [SerializeField, Min(0)] private int slashReleaseFrame = 8;

    [Header("Sword Wave")]
    [SerializeField] private Sprite swordWaveSprite;
    [SerializeField, Min(0.1f)] private float swordRange = 9f;
    [SerializeField, Min(0.1f)] private float swordSpeed = 8f;
    [SerializeField, Min(0.1f)] private float swordHitRadius = 0.65f;

    [Header("Shockwave")]
    [SerializeField] private Sprite shockwaveSprite;
    [SerializeField, Min(0.1f)] private float shockwaveInterval = 7f;
    [SerializeField, Min(0.1f)] private float shockwaveWindup = 0.8f;
    [SerializeField, Min(0.1f)] private float shockwaveRadius = 4.5f;
    [SerializeField, Min(0f)] private float shockwaveDamage = 20f;

    [Header("Entrance")]
    [SerializeField] private Sprite portalSprite;
    public Sprite PortalSprite => portalSprite;

    [Header("점거 수에 따른 최종 보스 능력")]
    [SerializeField, InspectorName("소환할 중간보스")] private GameObject[] midBossPrefabs;
    [SerializeField, InspectorName("중간보스 소환 주기(초)"), Min(1f)] private float midBossSummonInterval = 30f;
    [SerializeField, InspectorName("흡혈 비율"), Range(0f, 1f)] private float lifeStealRatio = 0.2f;
    [SerializeField, InspectorName("방어막 피해 감소 비율"), Range(0f, 1f)] private float shieldDamageReduction = 0.5f;

    public bool CanSummonMidBoss => CapturedZones < 1;
    public bool CanLifeSteal => CapturedZones < 2;
    public bool HasShield => CapturedZones < 3;
    private int CapturedZones => SurvivalTimeManager.Instance != null ? SurvivalTimeManager.Instance.CapturedZoneCount : 0;
    private Enemy summonedMidBoss;
    private SpriteRenderer shieldEffect;
    private SpriteRenderer shieldFill;
    private Texture2D shieldFillTexture;
    private Sprite shieldFillSprite;
    private float shieldHitTime = float.NegativeInfinity;

    public float ReduceDamageWithShield(float damage)
    {
        if (!HasShield) return damage;
        shieldHitTime = Time.time;
        return damage * (1f - shieldDamageReduction);
    }

    private Transform player;
    private Collider2D playerCollider;
    // 벽에 붙으면 몸 중심이 벽 안에 들어갈 수 있어 발 충돌체를 기준으로 추적한다.
    private Vector3 PlayerPoint => playerCollider && playerCollider.isActiveAndEnabled
        ? playerCollider.bounds.center : player.position;
    private SpriteRenderer body;
    private EnemyActionSound bossActionSound;
    private Vector3 waypoint;
    private float nextNavigationTime;
    private float walkTime;
    private float slowedUntil;
    private float movementSlow;
    private int wallMask;
    private readonly List<SpriteRenderer> attackEffects = new List<SpriteRenderer>();

    public void SetBossTarget(Transform target)
    {
        player = target;
        playerCollider = target ? target.GetComponent<Collider2D>() : null;
        nextNavigationTime = 0f;
    }

    public void ApplyBossSlow(float amount, float duration)
    {
        if (!IsTargetable || amount <= 0f || duration <= 0f) return;
        movementSlow = Mathf.Clamp01(amount);
        slowedUntil = Time.time + duration;
    }

    private IEnumerator Start()
    {
        bossActionSound = GetComponent<EnemyActionSound>();
        body = GetComponent<SpriteRenderer>();
        wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        if (player == null)
            SetBossTarget(GameObject.FindGameObjectWithTag("Player")?.transform);

        while (BossEntranceSequence.IsPlaying) yield return null;

        FinalBossPresentation presentation = GetComponent<FinalBossPresentation>();
        if (presentation == null) presentation = gameObject.AddComponent<FinalBossPresentation>();
        presentation.ShowBoss(this);

        float nextSword = Time.time + 0.5f;
        float nextShockwave = Time.time + shockwaveInterval;
        float nextSummon = Time.time + midBossSummonInterval;
        while (player != null && IsTargetable)
        {
            if (Time.timeScale <= 0f || BossEntranceSequence.IsPlaying)
            {
                yield return null;
                continue;
            }

            if (CanSummonMidBoss && Time.time >= nextSummon)
            {
                nextSummon = Time.time + midBossSummonInterval;
                SummonMidBoss();
            }

            if (Time.time >= nextShockwave)
            {
                nextShockwave = Time.time + shockwaveInterval;
                yield return CastShockwave();
            }
            else if (Time.time >= nextSword && CanReleaseSword())
            {
                nextSword = Time.time + attackInterval;
                yield return SwingSword();
            }
            else
            {
                MoveTowardPlayer();
            }
            yield return null;
        }
    }

    private void SummonMidBoss()
    {
        if (summonedMidBoss != null && !summonedMidBoss.CombatEnded && summonedMidBoss.health > 0f) return;
        if (midBossPrefabs == null || midBossPrefabs.Length == 0) return;
        var candidates = new List<GameObject>();
        foreach (GameObject prefab in midBossPrefabs)
            if (prefab != null && prefab.TryGetComponent(out Enemy enemy) && enemy.IsMidBoss)
                candidates.Add(prefab);
        if (candidates.Count == 0) return;

        GameObject selected = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        WaveSystem wave = FindAnyObjectByType<WaveSystem>();
        Vector3 spawnPosition = wave != null ? wave.GetSafeSpawnPosition(transform.position) : transform.position;
        GameObject instance = Instantiate(selected, spawnPosition, Quaternion.identity);
        summonedMidBoss = instance.GetComponent<Enemy>();
        summonedMidBoss.SummonedByFinalBoss = true;
        summonedMidBoss.QuestSourcePrefab = selected;
        summonedMidBoss.SetChaseTarget(player);
        if (wave != null) wave.RegisterEnemy(summonedMidBoss);
        MidBossEffects effects = summonedMidBoss.GetComponent<MidBossEffects>();
        if (effects != null && effects.showEntrance)
        {
            GameObject sequenceObject = wave != null ? wave.gameObject : gameObject;
            BossEntranceSequence sequence = sequenceObject.GetComponent<BossEntranceSequence>();
            if (sequence == null) sequence = sequenceObject.AddComponent<BossEntranceSequence>();
            StartCoroutine(sequence.Play(summonedMidBoss, effects));
        }
    }

    private void UpdateShieldEffect()
    {
        if (!HasShield)
        {
            if (shieldEffect != null) RemoveEffect(shieldEffect);
            if (shieldFill != null) RemoveEffect(shieldFill);
            shieldEffect = null;
            shieldFill = null;
            return;
        }
        if (shieldEffect == null)
        {
            if (shieldFillSprite == null) CreateShieldFillSprite();
            shieldFill = CreateEffect("Demon King Shield Fill", shieldFillSprite, transform.position);
            shieldFill.color = new Color(0.3f, 0.75f, 1f, 0.25f);
            shieldFill.sortingOrder--;
            SetEffectSize(shieldFill, Vector2.one * 2.15f);
            shieldEffect = CreateEffect("Demon King Shield", shockwaveSprite, transform.position);
            shieldEffect.color = new Color(0.45f, 0.8f, 1f, 0.85f);
            SetEffectSize(shieldEffect, Vector2.one * 3f);
        }
        shieldEffect.transform.position = transform.position;
        shieldFill.transform.position = transform.position;
        shieldEffect.transform.Rotate(0f, 0f, 15f * Time.deltaTime);
        float progress = (Time.time - shieldHitTime) / 0.2f;
        float pulse = progress >= 0f && progress < 1f ? Mathf.Sin(progress * Mathf.PI) : 0f;
        shieldEffect.color = Color.Lerp(new Color(0.45f, 0.8f, 1f, 0.85f), Color.white, pulse);
        shieldFill.color = Color.Lerp(new Color(0.3f, 0.75f, 1f, 0.25f), new Color(0.7f, 0.95f, 1f, 0.55f), pulse);
    }

    private void CreateShieldFillSprite()
    {
        const int size = 128;
        shieldFillTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        shieldFillTexture.filterMode = FilterMode.Bilinear;
        shieldFillTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
            float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            byte alpha = (byte)Mathf.RoundToInt(255f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.96f, 1f, distance))));
            pixels[y * size + x] = new Color32(255, 255, 255, alpha);
        }
        shieldFillTexture.SetPixels32(pixels);
        shieldFillTexture.Apply();
        shieldFillSprite = Sprite.Create(shieldFillTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private bool CanReleaseSword()
    {
        Vector3 target = PlayerPoint;
        return Vector2.Distance(transform.position, target) <= swordRange &&
            Physics2D.Linecast(transform.position, target, wallMask).collider == null;
    }

    private void MoveTowardPlayer()
    {
        Vector3 target = PlayerPoint;
        if (Time.time >= nextNavigationTime)
        {
            nextNavigationTime = Time.time + 0.12f;
            waypoint = EnemyNavigator.NextWaypoint(transform.position, target, wallCheckRadius, strict: true);
            waypoint.z = transform.position.z;
        }

        float speed = moveSpeed * (Time.time < slowedUntil ? 1f - movementSlow : 1f);
        Vector3 step = Vector3.MoveTowards(transform.position, waypoint, speed * Time.deltaTime) - transform.position;
        if (step.sqrMagnitude < 0.000001f) return;
        if (Vector2.Distance(transform.position, target) <= playerAttackRange &&
            Physics2D.Linecast(transform.position, target, wallMask).collider == null) return;
        Vector3 before = transform.position;
        Vector3 position = EnemyNavigator.MoveAlongWalls(before, before + step, wallCheckRadius, wallMask);
        if (position == before)
        {
            nextNavigationTime = 0f;
            return;
        }
        transform.position = position;
        walkTime += Time.deltaTime;
        ShowWalkFrame(walkTime, position - before);
    }

    public void ShowWalkFrame(float elapsed, Vector2 direction)
    {
        if (body == null) body = GetComponent<SpriteRenderer>();
        Face(direction);
        if (bossWalkFrames.Length > 0)
            body.sprite = bossWalkFrames[Mathf.FloorToInt(elapsed * bossWalkRate) % bossWalkFrames.Length];
    }

    private void Face(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > 0.001f) body.flipX = direction.x < 0f;
    }

    private IEnumerator SwingSword()
    {
        float frameDuration = 1f / bossAttackRate;
        int release = Mathf.Min(slashReleaseFrame, Mathf.Max(0, bossAttackFrames.Length - 1));
        for (int frame = 0; frame < Mathf.Max(1, bossAttackFrames.Length); frame++)
        {
            if (frame <= release && player != null)
                Face(PlayerPoint - transform.position);
            if (frame < bossAttackFrames.Length) body.sprite = bossAttackFrames[frame];
            if (frame == release && player != null)
            {
                Vector2 direction = (PlayerPoint - transform.position).normalized;
                if (direction == Vector2.zero) direction = body.flipX ? Vector2.left : Vector2.right;
                bossActionSound?.PlayAttackSound(player);
                StartCoroutine(FlySwordWave(direction));
            }
            yield return new WaitForSeconds(frameDuration);
        }
        ShowWalkFrame(0f, Vector2.zero);
    }

    private IEnumerator FlySwordWave(Vector2 direction)
    {
        Vector2 position = transform.position;
        SpriteRenderer sprite = CreateEffect("Demon King Sword Wave", swordWaveSprite, transform.position);
        sprite.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        SetEffectSize(sprite, new Vector2(1f, swordHitRadius * 2f));
        var hit = new HashSet<Component>();
        float remaining = swordRange;
        while (remaining > 0f && IsTargetable)
        {
            float step = Mathf.Min(remaining, swordSpeed * Time.deltaTime);
            if (step > 0f)
            {
                RaycastHit2D wall = Physics2D.CircleCast(position, swordHitRadius, direction, step, wallMask);
                if (wall.collider != null) step = wall.distance;
                foreach (Collider2D collider in Physics2D.OverlapCircleAll(position, swordHitRadius))
                    DamageTarget(collider, hit, attackDamage);
                foreach (RaycastHit2D contact in Physics2D.CircleCastAll(position, swordHitRadius, direction, step))
                    DamageTarget(contact.collider, hit, attackDamage);

                position += direction * step;
                remaining -= step;
                sprite.transform.position = new Vector3(position.x, position.y, transform.position.z);
                if (wall.collider != null) break;
            }
            yield return null;
        }
        RemoveEffect(sprite);
    }

    private IEnumerator CastShockwave()
    {
        Vector3 center = transform.position;
        SpriteRenderer ring = CreateEffect("Demon King Shockwave", shockwaveSprite, center);
        SetEffectSize(ring, Vector2.one * (shockwaveRadius * 2f));
        if (bossAttackFrames.Length > 0) body.sprite = bossAttackFrames[0];
        for (float elapsed = 0f; elapsed < shockwaveWindup; elapsed += Time.deltaTime)
        {
            ring.color = new Color(1f, 0.65f, 0.85f, Mathf.Lerp(0.25f, 0.75f, elapsed / shockwaveWindup));
            yield return null;
        }
        bossActionSound?.PlayShockwaveSound(player);
        var hit = new HashSet<Component>();
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, shockwaveRadius))
            DamageTarget(collider, hit, shockwaveDamage);

        const float fadeDuration = 0.38f;
        for (float elapsed = 0f; elapsed < fadeDuration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / fadeDuration;
            SetEffectSize(ring, Vector2.one * (shockwaveRadius * 2f * Mathf.Lerp(0.35f, 1f, progress)));
            ring.color = new Color(1f, 1f, 1f, 1f - progress);
            yield return null;
        }
        RemoveEffect(ring);
        ShowWalkFrame(0f, Vector2.zero);
    }

    private void DamageTarget(Collider2D collider, HashSet<Component> hit, float damage)
    {
        if (!IsTargetable || collider == null) return;
        PlayerHealth playerHealth = collider.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null && hit.Add(playerHealth) && playerHealth.TakeDamage(damage) && CanLifeSteal)
            health = Mathf.Min(maxHealth, health + damage * lifeStealRatio);
        TowerHealth tower = collider.GetComponentInParent<TowerHealth>();
        if (tower != null && hit.Add(tower))
            tower.TakeDamage(damage);
    }

    private SpriteRenderer CreateEffect(string effectName, Sprite asset, Vector3 position)
    {
        SpriteRenderer renderer = new GameObject(effectName).AddComponent<SpriteRenderer>();
        renderer.transform.position = position;
        renderer.sprite = asset;
        renderer.sortingLayerID = body.sortingLayerID;
        if (TryGetComponent(out UnityEngine.Rendering.SortingGroup sorting))
            renderer.sortingOrder = sorting.sortingOrder + 1;
        attackEffects.Add(renderer);
        return renderer;
    }

    public static void SetEffectSize(SpriteRenderer renderer, Vector2 size)
    {
        if (renderer.sprite == null) return;
        Vector2 bounds = renderer.sprite.bounds.size;
        renderer.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
    }

    private void RemoveEffect(SpriteRenderer renderer)
    {
        attackEffects.Remove(renderer);
        if (renderer != null) Destroy(renderer.gameObject);
    }

    private void LateUpdate()
    {
        if (CombatEnded) ClearEffects();
        else if (body != null && !BossEntranceSequence.IsPlaying) UpdateShieldEffect();
    }

    private void OnDestroy()
    {
        ClearEffects();
        if (shieldFillSprite != null) Destroy(shieldFillSprite);
        if (shieldFillTexture != null) Destroy(shieldFillTexture);
    }

    private void ClearEffects()
    {
        foreach (SpriteRenderer effect in attackEffects)
            if (effect != null) Destroy(effect.gameObject);
        attackEffects.Clear();
    }
}
