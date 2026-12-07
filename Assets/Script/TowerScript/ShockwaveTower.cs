using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(TowerStat))]
public sealed class ShockwaveTower : MonoBehaviour
{
    [SerializeField] private SpriteRenderer rangeRing;
    [SerializeField] private SpriteRenderer pulseRing;
    [SerializeField, Min(0.05f)] private float pulseDuration = 0.35f;
    [SerializeField, Range(0f, 1f)] private float slowAmount = 0.3f;
    [SerializeField, Min(0f)] private float slowDuration = 1.5f;

    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();
    private TowerStat stats;
    private TowerSound towerSound;
    private float cooldown;
    private float pulseTimeRemaining;
    private float pulseRadius;

    private float Range => Mathf.Max(0f, stats.Range * stats.RangePlus);
    private float Interval => Mathf.Max(0.05f, stats.Interval / Mathf.Max(0.01f, stats.SpeedPlus));

    private void Awake()
    {
        stats = GetComponent<TowerStat>();
        towerSound = GetComponent<TowerSound>();
        if (rangeRing != null) rangeRing.enabled = false;
        if (pulseRing != null) pulseRing.enabled = false;
    }

    private void OnEnable()
    {
        cooldown = Interval;
    }

    private void OnDisable()
    {
        pulseTimeRemaining = 0f;
        if (pulseRing != null) pulseRing.enabled = false;
    }

    private void Update()
    {
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;

        if (rangeRing != null && rangeRing.enabled) FitRing(rangeRing, Range);
        UpdatePulse();

        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;

        cooldown += Interval;
        if (cooldown <= 0f) cooldown = Interval;
        EmitShockwave();
    }

    private void EmitShockwave()
    {
        pulseRadius = Range;
        if (pulseRadius <= 0f) return;

        foreach (Collider2D collider in Physics2D.OverlapCircleAll(transform.position, pulseRadius))
        {
            Enemy enemy = collider.GetComponentInParent<Enemy>();
            if (enemy != null && enemy.IsTargetable && TowerSight.CanSee(transform.position, enemy))
                hitEnemies.Add(enemy);
        }
        if (hitEnemies.Count == 0) return;

        pulseTimeRemaining = pulseDuration;
        UpdatePulseVisual(0f);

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

        float damage = Mathf.Max(0f, stats.Damage * stats.DamagePlus);
        foreach (Enemy enemy in hitEnemies)
        {
            if (enemy == null || !enemy.IsTargetable) continue;
            enemy.TakeDamage(damage);
            if (enemy is DemonKingBoss boss) boss.ApplyBossSlow(slowAmount, slowDuration);
            else enemy.ApplySlow(slowAmount, slowDuration);
        }
        hitEnemies.Clear();
    }

    private void UpdatePulse()
    {
        if (pulseTimeRemaining <= 0f) return;

        pulseTimeRemaining = Mathf.Max(0f, pulseTimeRemaining - Time.deltaTime);
        UpdatePulseVisual(1f - pulseTimeRemaining / pulseDuration);
    }

    private void UpdatePulseVisual(float progress)
    {
        if (pulseRing == null) return;
        pulseRing.enabled = progress < 1f;
        FitRing(pulseRing, pulseRadius * Mathf.Lerp(0.12f, 1f, progress));
        Color color = pulseRing.color;
        color.a = 0.9f * (1f - progress);
        pulseRing.color = color;
    }

    private static void FitRing(SpriteRenderer ring, float radius)
    {
        if (ring.sprite == null) return;
        Vector3 size = ring.sprite.bounds.size;
        float diameter = radius * 2f;
        ring.transform.localScale = new Vector3(diameter / size.x, diameter / size.y, 1f);
    }

    private void OnMouseDown()
    {
        stats.ToggleSelection(SetRangeVisible);
    }

    private void SetRangeVisible(bool visible)
    {
        if (rangeRing == null) return;
        rangeRing.enabled = visible;
        if (visible) FitRing(rangeRing, Range);
    }
}
