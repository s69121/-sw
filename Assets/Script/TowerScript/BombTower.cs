using UnityEngine;

[RequireComponent(typeof(TowerStat))]
public sealed class BombTower : MonoBehaviour
{
    [Min(0.05f)] public float explosionRadius = 1.5f;
    [Min(0.05f)] public float flightDuration = 0.65f;
    [Min(0f)] public float arcHeight = 1.2f;
    public Transform firePoint;
    public GameObject rangeCircle;
    public Sprite bombSprite;
    public Sprite explosionSprite;
    private TowerStat stats;
    private TowerSound towerSound;
    private float cooldown;
    private Enemy lastTarget;
    private float Range => Mathf.Max(0f, stats.Range * stats.RangePlus);

    private void Awake()
    {
        stats = GetComponent<TowerStat>();

        towerSound = GetComponent<TowerSound>();

        if (rangeCircle != null) rangeCircle.SetActive(false);
    }

    private void Update()
    {
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;
        UpdateRange();
        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;
        var candidates = TowerTargeting.Candidates;
        candidates.Clear();
        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        if (!TowerSight.CanSee(transform.position, origin)) return;
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(transform.position, Range))
        {
            Enemy enemy = collider.GetComponentInParent<Enemy>();
            if (enemy == null || !enemy.IsTargetable) continue;
            if (!TowerSight.CanSee(transform.position, enemy) || !TowerSight.CanSee(origin, enemy)) continue;
            if (!candidates.Contains(enemy)) candidates.Add(enemy);
        }
        // 둔화탄으로 지시된 적 먼저, 없으면 가장 가까운 적
        Enemy target = TowerTargeting.Pick(lastTarget, candidates, transform.position);
        lastTarget = target;
        if (target == null) return;
        Vector3 destination = target.transform.position;
        destination.z = origin.z;
        BombProjectile projectile = new GameObject("Bomb").AddComponent<BombProjectile>();
        SpriteRenderer source = GetComponent<SpriteRenderer>();
        projectile.Launch(origin, destination, Mathf.Max(0.05f, flightDuration), Mathf.Max(0f, arcHeight),Mathf.Max(0.05f, explosionRadius), Mathf.Max(0f, stats.Damage * stats.DamagePlus),bombSprite, explosionSprite, source);
        
        towerSound?.PlayAttackSound();

        cooldown = Mathf.Max(0.05f, stats.Interval / Mathf.Max(0.01f, stats.SpeedPlus));
    }

    private void UpdateRange()
    {
        if (rangeCircle == null || !rangeCircle.activeSelf) return;
        SpriteRenderer renderer = rangeCircle.GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null) return;
        float diameter = Range * 2f;
        Vector3 size = renderer.sprite.bounds.size;
        rangeCircle.transform.localScale = new Vector3(diameter / Mathf.Max(0.001f, size.x),
            diameter / Mathf.Max(0.001f, size.y), 1f);
    }

    private void OnMouseDown()
    {
        stats.ToggleSelection(SetRangeVisible);
    }

    private void SetRangeVisible(bool visible)
    {
        if (rangeCircle == null) return;
        rangeCircle.SetActive(visible);
        if (visible) UpdateRange();
    }

    private void OnDrawGizmosSelected()
    {
        TowerStat settings = GetComponent<TowerStat>();
        if (settings == null) return;
        Gizmos.color = new Color(1f, 0.55f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0f, settings.Range * settings.RangePlus));
    }
}
