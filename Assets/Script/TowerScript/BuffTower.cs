using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(TowerStat))]
public sealed class BuffTower : MonoBehaviour
{
    [Tooltip("Added to DamagePlus: 0.25 means +25% of base damage. Multiple towers add together.")]
    [Min(0f)] public float damageBonus = 0.25f;
    [Min(0.02f)] public float refreshInterval = 0.1f;
    public SpriteRenderer auraRing;
    public SpriteRenderer pulseRing;
    public SpriteRenderer coreGlow;

    private TowerStat stats;
    private TowerSound towerSound;
    [Header("버프 효과음 설정")]
    public float buffSoundInterval = 2f;
    private float buffSoundTimer;
    private float refreshTimer;
    private float animationTime;
    private readonly Dictionary<TowerStat, float> applied = new Dictionary<TowerStat, float>();
    private readonly HashSet<TowerStat> inRange = new HashSet<TowerStat>();
    private readonly List<TowerStat> removed = new List<TowerStat>();

    public float BuffRange
    {
        get
        {
            if (stats == null) stats = GetComponent<TowerStat>();
            return Mathf.Max(0f, stats.Range * stats.RangePlus);
        }
    }

    public int AffectedTowerCount => applied.Count;
    private void Awake()
    {
        stats = GetComponent<TowerStat>();
        towerSound = GetComponent<TowerSound>();
        SetRangeVisible(false);
    }

    private void OnEnable() { refreshTimer = 0f; }

    private void LateUpdate()
    {
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;
        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f)
        {
            RefreshBuffs();
            refreshTimer = Mathf.Max(0.02f, refreshInterval);
        }
        // BladeTower caches its damage in Start; adapt it without editing that script.
        foreach (TowerStat target in applied.Keys) RefreshCachedDamage(target);

        if (AffectedTowerCount > 0 && damageBonus > 0f)
        {
            buffSoundTimer -= Time.deltaTime;

            if (buffSoundTimer <= 0f)
            {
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

                buffSoundTimer = Mathf.Max(
                    0.1f, buffSoundInterval
                );
            }
        }
        else
        {
            buffSoundTimer = 0f;
        }

        animationTime += Time.deltaTime;
        UpdateVisuals();
    }

    public void RefreshBuffs()
    {
        if (!isActiveAndEnabled) { ReleaseBuffs(); return; }
        float radiusSquared = BuffRange * BuffRange;
        float bonus = Mathf.Max(0f, damageBonus);
        inRange.Clear();
        foreach (TowerStat target in FindObjectsByType<TowerStat>(FindObjectsSortMode.None))
        {
            if (target == null || !target.isActiveAndEnabled || target.gameObject.scene != gameObject.scene ||
                target.GetComponentInParent<BuffTower>() != null ||
                ((Vector2)target.transform.position - (Vector2)transform.position).sqrMagnitude > radiusSquared)
                continue;
            inRange.Add(target);
        }

        removed.Clear();
        foreach (var entry in applied)
        {
            if (!inRange.Contains(entry.Key))
            {
                if (entry.Key != null)
                {
                    entry.Key.DamagePlus -= entry.Value;
                    RefreshCachedDamage(entry.Key);
                }
                removed.Add(entry.Key);
            }
        }
        foreach (TowerStat target in removed) applied.Remove(target);

        

        foreach (TowerStat target in inRange)
        {
             applied.TryGetValue(target, out float previousBonus);
            target.DamagePlus += bonus - previousBonus;
            applied[target] = bonus;
            RefreshCachedDamage(target);
        }
       
    }

    public void ReleaseBuffs()
    {
        foreach (var entry in applied)
        {
            if (entry.Key == null) continue;
            entry.Key.DamagePlus -= entry.Value;
            RefreshCachedDamage(entry.Key);
        }
        applied.Clear();
        inRange.Clear();
    }

    private static void RefreshCachedDamage(TowerStat target)
    {
        if (target == null) return;
        BladeTower blade = target.GetComponent<BladeTower>();
        if (blade != null) blade.attackDamage = target.Damage * target.DamagePlus;
    }

    public void UpdateVisuals()
    {
        float diameter = BuffRange * 2f;
        if (auraRing != null)
        {
            Fit(auraRing, diameter);
            auraRing.color = new Color(0.25f, 1f, 0.65f, 0.65f);
        }
        float phase = Mathf.Repeat(animationTime * 0.45f, 1f);
        if (pulseRing != null)
        {
            Fit(pulseRing, diameter * Mathf.Lerp(0.25f, 1f, phase));
            pulseRing.color = new Color(0.4f, 1f, 0.6f, (1f - phase) * 0.25f);
        }
        if (coreGlow != null)
        {
            float pulse = 0.5f + Mathf.Sin(animationTime * 3f) * 0.5f;
            Fit(coreGlow, Mathf.Lerp(0.35f, 0.5f, pulse));
            coreGlow.color = new Color(0.35f, 1f, 0.65f, Mathf.Lerp(0.3f, 0.55f, pulse));
        }
    }

    private static void Fit(SpriteRenderer renderer, float diameter)
    {
        if (renderer.sprite == null) return;
        Vector3 size = renderer.sprite.bounds.size;
        renderer.transform.localScale = new Vector3(diameter / Mathf.Max(0.001f, size.x),
            diameter / Mathf.Max(0.001f, size.y), 1f);
    }

    private void OnMouseDown()
    {
        stats.ToggleSelection(SetRangeVisible);
    }

    private void SetRangeVisible(bool visible)
    {
        if (auraRing != null) auraRing.enabled = visible;
        if (pulseRing != null) pulseRing.enabled = visible;
        if (!visible) return;
        UpdateVisuals();
    }

    private void OnDisable() { ReleaseBuffs(); }
    private void OnDestroy() { ReleaseBuffs(); }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.25f, 1f, 0.65f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, BuffRange);
    }
}
