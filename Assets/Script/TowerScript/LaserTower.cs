using System.Collections.Generic;
using UnityEngine;

// A pulse damages every enemy intersecting the same rectangle that is rendered.
[RequireComponent(typeof(TowerStat))]
public sealed class LaserTower : MonoBehaviour
{
    [Min(0.05f)] public float beamWidth = 0.7f;
    [Min(0.01f)] public float beamDuration = 0.2f;
    public Transform firePoint;
    public SpriteRenderer beamRenderer;
    public GameObject rangeCircle;
    public LaserTowerVFX visuals;
    [Min(0f)] public float chargeDuration = 0.35f;
    [Min(1f)] public float rotateSpeed = 360f;

    private TowerStat stats;
    private TowerSound towerSound;
    private float cooldown;
    private float visibleTime;
    private float chargeRemaining;
    private Enemy chargingTarget;
    private Enemy lastTarget;
    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    private float Range => Mathf.Max(0.01f, stats.Range * stats.RangePlus);
    private Vector2 Origin => firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;

    private void Awake()
    {
        Debug.Log("레이저 타워 Awake 실행됨");
        stats = GetComponent<TowerStat>();

        towerSound = GetComponent<TowerSound>();
        Debug.Log($"TowerSound 연결 여부: {towerSound != null}");

        if (beamRenderer != null) beamRenderer.enabled = false;
        if (rangeCircle != null) rangeCircle.SetActive(false);
        if (visuals != null) visuals.Stop();
    }

    private void Update()
    {
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;
        cooldown -= Time.deltaTime;
        visibleTime -= Time.deltaTime;
        if (visuals != null) visuals.Tick(Time.deltaTime);
        else if (beamRenderer != null) beamRenderer.enabled = visibleTime > 0f;
        // Keep the pulse direction fixed while it is visible.
        if (visibleTime > 0f) return;

        if (chargeRemaining > 0f)
        {
            if (!CanFireAt(chargingTarget))
            {
                CancelCharge();
                return;
            }
            chargeRemaining -= Time.deltaTime;
            if (visuals != null) visuals.Charge(Origin, TowerSight.ClearDistance(Origin, transform.up, Range), beamWidth, 1f - chargeRemaining / Mathf.Max(0.01f, chargeDuration));
            if (chargeRemaining <= 0f) Fire();
            return;
        }

        Enemy target = FindTarget();
        if (target == null) return;
        Vector2 direction = (Vector2)target.transform.position - (Vector2)transform.position;
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f), rotateSpeed * Time.deltaTime);
        if (cooldown <= 0f && Vector2.Angle(transform.up, direction) < 3f && CanFireAt(target))
        {
            chargingTarget = target;
            chargeRemaining = Mathf.Max(0f, chargeDuration);
            if (chargeRemaining <= 0f) Fire();
            else if (visuals != null) visuals.Charge(Origin, TowerSight.ClearDistance(Origin, transform.up, Range), beamWidth, 0f);
        }
    }

    private Enemy FindTarget()
    {
        var candidates = TowerTargeting.Candidates;
        candidates.Clear();
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(transform.position, Range))
        {
            Enemy enemy = collider.GetComponentInParent<Enemy>();
            if (enemy == null || !enemy.IsTargetable) continue;
            if (!TowerSight.CanSee(transform.position, enemy)) continue;   // 벽 너머 적은 제외
            if (!candidates.Contains(enemy)) candidates.Add(enemy);
        }
        // 둔화탄으로 지시된 적 먼저, 없으면 가장 가까운 적
        lastTarget = TowerTargeting.Pick(lastTarget, candidates, transform.position);
        return lastTarget;
    }

    private bool CanFireAt(Enemy target) =>
        target != null && target.IsTargetable &&
        TowerSight.CanSee(transform.position, target) &&
        TowerSight.CanSee(transform.position, Origin) &&
        TowerSight.CanSee(Origin, target);

    private void CancelCharge()
    {
        chargeRemaining = 0f;
        chargingTarget = null;
        if (visuals != null) visuals.Stop();
    }

    private void Fire()
    {
        Debug.Log("레이저 타워 실제 발사");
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

        if (towerSound != null)
        {
            Debug.Log("레이저 TowerSound 연결 성공");
            towerSound.PlayAttackSound();
        }
        else
        {
            Debug.LogWarning("레이저 TowerSound를 찾을 수 없음");
        }

        // 레이저는 벽에 닿으면 거기서 끊김 (벽 너머 적은 맞지 않음)
        float length = Mathf.Max(0.05f, TowerSight.ClearDistance(Origin, transform.up, Range));
        float width = Mathf.Max(0.05f, beamWidth);
        Vector2 center = Origin + (Vector2)transform.up * (length * 0.5f);
        hitEnemies.Clear();
        foreach (Collider2D collider in Physics2D.OverlapBoxAll(center, new Vector2(width, length), transform.eulerAngles.z))
        {
            Enemy enemy = collider.GetComponentInParent<Enemy>();
            if (CanFireAt(enemy) && hitEnemies.Add(enemy))
                enemy.TakeDamage(Mathf.Max(0f, stats.Damage * stats.DamagePlus));
        }

        if (visuals != null) visuals.Fire(Origin, length, width, beamDuration);
        else if (beamRenderer != null && beamRenderer.sprite != null)
        {
            Bounds bounds = beamRenderer.sprite.bounds;
            Vector3 scale = new Vector3(width / Mathf.Max(0.001f, bounds.size.x), length / Mathf.Max(0.001f, bounds.size.y), 1f);
            beamRenderer.transform.localScale = scale;
            beamRenderer.transform.localPosition = transform.InverseTransformPoint(center) - Vector3.Scale(bounds.center, scale);
            beamRenderer.enabled = true;
        }
        visibleTime = Mathf.Max(0.01f, beamDuration);
        chargeRemaining = 0f;
        chargingTarget = null;
        cooldown = Mathf.Max(visibleTime, stats.Interval / Mathf.Max(0.01f, stats.SpeedPlus));
    }

    private void OnMouseDown()
    {
        stats.ToggleSelection(SetRangeVisible);
    }

    private void SetRangeVisible(bool visible)
    {
        if (rangeCircle == null) return;
        SpriteRenderer renderer = rangeCircle.GetComponent<SpriteRenderer>();
        if (visible && renderer != null && renderer.sprite != null)
        {
            float scale = Range * 2f / Mathf.Max(0.001f, renderer.sprite.bounds.size.x);
            rangeCircle.transform.localScale = new Vector3(scale, scale, 1f);
        }
        rangeCircle.SetActive(visible);
    }

    private void OnDisable()
    {
        visibleTime = 0f;
        chargeRemaining = 0f;
        chargingTarget = null;
        if (beamRenderer != null) beamRenderer.enabled = false;
        if (visuals != null) visuals.Stop();
    }

    private void OnDrawGizmosSelected()
    {
        TowerStat settings = GetComponent<TowerStat>();
        if (settings == null) return;
        float length = Mathf.Max(0.01f, settings.Range * settings.RangePlus);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, length);
        Gizmos.matrix = Matrix4x4.TRS(Origin, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.up * (length * 0.5f), new Vector3(Mathf.Max(0.05f, beamWidth), length, 0f));
    }
}
