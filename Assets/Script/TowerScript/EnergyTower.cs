using UnityEngine;

[RequireComponent(typeof(TowerStat))]
public sealed class EnergyTower : MonoBehaviour
{
    [SerializeField] private SpriteRenderer beamRenderer;
    [SerializeField] private SpriteRenderer rangeRing;
    [SerializeField, Min(0f)] private float muzzleDistance = 0.55f;
    [SerializeField, Min(0.05f)] private float rampDuration = 3f;
    [SerializeField, Min(1f)] private float maxDamageMultiplier = 3f;

    private TowerStat stats;
    private TowerLoopSound towerLoopSound;
    private Enemy target;
    private float contactTime;
    private float tickTimer;

    private float Range => Mathf.Max(0f, stats.Range * stats.RangePlus);
    private float TickInterval => Mathf.Max(0.05f, stats.Interval / Mathf.Max(0.01f, stats.SpeedPlus));

    private void Awake()
    {
        stats = GetComponent<TowerStat>();
        towerLoopSound = GetComponent<TowerLoopSound>();
        if (rangeRing != null) rangeRing.enabled = false;
        ClearTarget();
    }

    private void Update()
    {
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;

        float range = Range;
        if (rangeRing != null && rangeRing.enabled) FitRangeRing(range);

        // 지시되지 않은 적을 쏘는 중에 둔화탄으로 지시된 적이 사거리에 들어오면 그쪽으로 바꿈
        // (지시된 적을 쏘는 중이면 끝까지 유지 → 오래 맞힐수록 세지는 피해가 끊기지 않음)
        if (IsInRange(target, range) && !TowerTargeting.IsMarked(target))
        {
            Enemy marked = FindTarget(range);
            if (marked != null && marked != target && TowerTargeting.IsMarked(marked))
            {
                ClearTarget();
                target = marked;
                DrawBeam();
                return;
            }
        }

        if (!IsInRange(target, range))
        {
            ClearTarget();
            target = FindTarget(range);
            if (target == null) return;

            DrawBeam();
            return;
        }

        if (!target.isActiveAndEnabled || !target.IsTargetable)
        {
            // Keep the lock on enemies that temporarily become untargetable.
            HideBeam();
            return;
        }

        float delta = Time.deltaTime;
        contactTime += delta;
        tickTimer += delta;
        float interval = TickInterval;
        while (tickTimer >= interval)
        {
            tickTimer -= interval;
            float damage = Mathf.Max(0f, stats.Damage * stats.DamagePlus) * DamageMultiplier(contactTime - tickTimer);
            target.TakeDamage(damage);
            if (target == null || target.health <= 0f)
            {
                ClearTarget();
                return;
            }
        }
        DrawBeam();
    }

    private bool IsInRange(Enemy enemy, float range)
    {
        return enemy != null && enemy.health > 0f && range > 0f &&
            ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude <= range * range &&
            TowerSight.CanSee(transform.position, enemy);   // 벽 뒤로 숨으면 조준이 풀림
    }

    private Enemy FindTarget(float range)
    {
        if (range <= 0f) return null;

        var candidates = TowerTargeting.Candidates;
        candidates.Clear();
        float rangeSquared = range * range;
        foreach (Enemy enemy in Enemy.ActiveEnemies)
        {
            if (enemy == null || !enemy.isActiveAndEnabled || !enemy.IsTargetable) continue;

            float distance = ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude;
            if (distance > rangeSquared) continue;
            if (!TowerSight.CanSee(transform.position, enemy)) continue;   // 벽 너머 적은 제외
            candidates.Add(enemy);
        }
        // 둔화탄으로 지시된 적 먼저, 없으면 가장 가까운 적
        return TowerTargeting.Pick(null, candidates, transform.position);
    }

    private float DamageMultiplier(float elapsed)
    {
        return Mathf.Lerp(1f, maxDamageMultiplier, elapsed / Mathf.Max(0.05f, rampDuration));
    }

    private void DrawBeam()
    {
        SetAttackSound(true);
        Vector2 direction = target.transform.position - transform.position;
        float distance = direction.magnitude;
        if (distance > 0.001f) transform.up = direction;
        if (beamRenderer == null || beamRenderer.sprite == null) return;

        float start = Mathf.Min(muzzleDistance, distance * 0.5f);
        float length = distance - start;
        float strength = Mathf.Clamp01(contactTime / Mathf.Max(0.05f, rampDuration));
        Bounds bounds = beamRenderer.sprite.bounds;
        Vector3 scale = new Vector3(Mathf.Lerp(0.16f, 0.38f, strength) / bounds.size.x,
            length / bounds.size.y, 1f);
        beamRenderer.transform.localScale = scale;
        beamRenderer.transform.localPosition = Vector3.up * (start + length * 0.5f) -
            Vector3.Scale(bounds.center, scale);
        beamRenderer.color = Color.Lerp(new Color(0.9f, 0.24f, 1f, 0.85f), new Color(1f, 0.68f, 0.96f), strength);
        beamRenderer.enabled = length > 0.001f;
    }

    private void ClearTarget()
    {
        target = null;
        contactTime = 0f;
        tickTimer = 0f;
        HideBeam();
    }

    private void HideBeam()
    {
        SetAttackSound(false);
        if (beamRenderer != null) beamRenderer.enabled = false;
    }

    private void OnDisable()
    {
        ClearTarget();
    }

    private void OnMouseDown()
    {
        stats.ToggleSelection(SetRangeVisible);
    }

    private void SetRangeVisible(bool visible)
    {
        if (rangeRing == null) return;
        rangeRing.enabled = visible;
        if (visible) FitRangeRing(Range);
    }

    private void FitRangeRing(float range)
    {
        if (rangeRing.sprite == null) return;
        Vector3 size = rangeRing.sprite.bounds.size;
        rangeRing.transform.localScale = new Vector3(range * 2f / size.x, range * 2f / size.y, 1f);
    }
    private void SetAttackSound(bool attacking)
    {
        if (towerLoopSound == null)
        {
            towerLoopSound = GetComponent<TowerLoopSound>();
        }

        if (towerLoopSound == null)
        {
            towerLoopSound = GetComponentInChildren<TowerLoopSound>();
        }

        if (towerLoopSound == null)
        {
            towerLoopSound =GetComponentInParent<TowerLoopSound>();
        }

        towerLoopSound?.SetAttacking(attacking);
    }
}
