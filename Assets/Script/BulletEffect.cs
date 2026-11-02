using UnityEngine;
using UnityEngine.InputSystem;


public class BulletEffect : MonoBehaviour
{
    public float lifeTime = 0.2f;

    private SpriteRenderer sr;
    private float timer;
    private Color startColor;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        startColor = sr.color;
    }

    void Update()
    {
        timer += Time.deltaTime;

        float alpha = 1f - timer / lifeTime;

        sr.color = new Color( startColor.r, startColor.g, startColor.b, alpha);

        if (timer >= lifeTime)
            Destroy(gameObject);
    }
}
