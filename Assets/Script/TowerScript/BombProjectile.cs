using System.Collections.Generic;
using UnityEngine;

// Independent of its launcher: an airborne bomb still lands if the tower expires.
public sealed class BombProjectile : MonoBehaviour
{
    private Vector3 start, destination;
    private float flightDuration, arcHeight, radius, damage, elapsed;
    private Sprite explosionSprite;
    private SpriteRenderer visual;
    private bool exploded;
    private const float ExplosionDuration = 0.35f;

    public void Launch(Vector3 origin, Vector3 end, float seconds, float height, float blastRadius,float hitDamage, Sprite bomb, Sprite explosion, SpriteRenderer source)
    {
        start = origin; destination = end; flightDuration = seconds; arcHeight = height;
        radius = blastRadius; damage = hitDamage; explosionSprite = explosion;
        transform.position = start;
        visual = gameObject.AddComponent<SpriteRenderer>();
        visual.sprite = bomb;
        if (source != null)
        {
            visual.sharedMaterial = source.sharedMaterial;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = source.sortingOrder + 5;
        }
        Fit(0.35f);
    }

    private void Update()
    {
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;
        elapsed += Time.deltaTime;
        if (!exploded)
        {
            float t = Mathf.Clamp01(elapsed / flightDuration);
            transform.position = Vector3.Lerp(start, destination, t) + Vector3.up * (4f * arcHeight * t * (1f - t));
            transform.rotation = Quaternion.Euler(0f, 0f, t * -540f);
            if (t >= 1f) Explode();
        }
        else
        {
            float t = Mathf.Clamp01(elapsed / ExplosionDuration);
            // The outer edge starts at the full damage radius; animation never misrepresents the hit area.
            Fit(radius * 2f);
            visual.color = new Color(1f, Mathf.Lerp(1f, 0.25f, t), 1f - t, 1f - t);
            if (t >= 1f) Destroy(gameObject);
        }
    }

    private void Explode()
    {
        if (!TowerSight.CanSee(start, destination))
        {
            Destroy(gameObject);
            return;
        }

        exploded = true;
        elapsed = 0f;
        transform.SetPositionAndRotation(destination, Quaternion.identity);

        AudioManager.Instance?.PlayBombExplosion(destination);

        visual.sprite = explosionSprite;
        Fit(radius * 2f);
        // An enemy with several colliders receives exactly one hit per explosion.
        var hit = new HashSet<Enemy>();
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(destination, radius))
        {
            Enemy enemy = collider.GetComponentInParent<Enemy>();
            // 폭발도 벽을 넘지 않음 (벽 반대편 적은 피해 없음)
            if (enemy != null && enemy.IsTargetable && TowerSight.CanSee(start, enemy) &&
                TowerSight.CanSee(destination, enemy) && hit.Add(enemy))
                enemy.TakeDamage(damage);
        }
    }

    private void Fit(float diameter)
    {
        if (visual.sprite == null) return;
        Vector3 size = visual.sprite.bounds.size;
        transform.localScale = new Vector3(diameter / Mathf.Max(0.001f, size.x), diameter / Mathf.Max(0.001f, size.y), 1f);
    }
}
