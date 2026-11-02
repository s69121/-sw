using UnityEngine;

public class EnemyArrow : MonoBehaviour
{
    private static Sprite arrowSprite;
    private Vector3 destination;
    private BaseHealth target;
    private float damage;
    private float speed;
    private float expires;
    private Enemy source;

    public static void Launch(Vector3 origin, Vector3 destination, BaseHealth target, float damage, float speed, int sortingLayerID, Enemy source = null)
    {
        if (arrowSprite == null)
        {
            string[] pixels = { "...ww.......s...", "....ww......ss..", "bbbbbbbbbbbbsss.", "....ww......ss..", "...ww.......s..." };
            Texture2D texture = new Texture2D(16, 5, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 16; x++)
                    texture.SetPixel(x, y, pixels[y][x] == 's' ? new Color32(200, 218, 228, 255) :
                        pixels[y][x] == 'b' ? new Color32(115, 71, 39, 255) :
                        pixels[y][x] == 'w' ? new Color32(240, 232, 207, 255) : Color.clear);
            texture.Apply();
            arrowSprite = Sprite.Create(texture, new Rect(0, 0, 16, 5), new Vector2(0.5f, 0.5f), 24f);
        }
        GameObject shot = new GameObject("Skeleton Arrow");
        shot.transform.position = origin;
        Vector3 direction = destination - origin;
        shot.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        SpriteRenderer renderer = shot.AddComponent<SpriteRenderer>();
        renderer.sprite = arrowSprite;
        renderer.sortingLayerID = sortingLayerID;
        renderer.sortingOrder = 100;
        EnemyArrow arrow = shot.AddComponent<EnemyArrow>();
        arrow.destination = destination;
        arrow.target = target;
        arrow.source = source;
        arrow.damage = damage;
        arrow.speed = Mathf.Max(1f, speed);
        arrow.expires = Time.time + 5f;
    }

    private void Update()
    {
        if (BossEntranceSequence.IsPlaying) return;
        if (target == null || target.currentHealth <= 0f || Time.time >= expires)
        {
            Destroy(gameObject);
            return;
        }
        transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
        if (Vector3.SqrMagnitude(transform.position - destination) < 0.0001f)
        {
            float before = target.currentHealth;
            target.TakeDamage(damage);
            if (source != null && target.currentHealth < before) source.NotifyAttackHit();
            Destroy(gameObject);
        }
    }
}
