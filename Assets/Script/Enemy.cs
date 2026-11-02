using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public GameObject BladehitImage;
    public float hitDuration = 0.15f;
    public GameObject damageTextPrefab;

    private Coroutine hitCoroutine;
    public RandomMapGenerator mapGenerator;
    public float moveSpeed = 2f;
    public float health = 100;
    public float attackDamage = 1f;
    public float attackInterval = 1f;

    private List<Vector3> enemyPath;
    private int pathIndex = 0;
    private bool hasReachedEnd = false;

    public Transform healthBar;
    public float maxHealth = 100f;

    public BaseHealth baseHealth;
    public void SetBaseHealth(BaseHealth health)
    {
        baseHealth = health;
    }
    public void SetMapGenerator(RandomMapGenerator generator)
    {
        mapGenerator = generator;
    }
    public void TakeDamage(float damage)
    {
        health -= damage;

        healthBar.localScale = new Vector3(health / maxHealth, 0.1f,1f);

        GameObject text = Instantiate(damageTextPrefab, transform.position + Vector3.up * 0.5f,Quaternion.identity);

        text.GetComponent<DamageText>().SetDamage(damage);


        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }

    public void TakeDamageBlade(float damage)
    {
        health -= damage;

        healthBar.localScale = new Vector3(health / maxHealth, 0.1f, 1f);
        GameObject text = Instantiate(damageTextPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);

        text.GetComponent<DamageText>().SetDamage(damage);
        if (hitCoroutine != null)
            StopCoroutine(hitCoroutine);

        hitCoroutine = StartCoroutine(BladeHitEffect());

        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }

    IEnumerator BladeHitEffect()
    {
        BladehitImage.SetActive(true);

        yield return new WaitForSeconds(hitDuration);

        BladehitImage.SetActive(false);

        hitCoroutine = null;
    }

    IEnumerator Start()
    {
        while (mapGenerator == null || !mapGenerator.isGenerated)
            yield return null;

        enemyPath = mapGenerator.enemyPath;

        if (enemyPath == null || enemyPath.Count == 0)
        {
            Destroy(gameObject);
            yield break;
        }

        transform.position = enemyPath[0];
        pathIndex = 1;

        while (pathIndex < enemyPath.Count)
        {
            Vector3 target = enemyPath[pathIndex];

            transform.position = Vector3.MoveTowards(
                transform.position,
                target,
                moveSpeed * Time.deltaTime
            );

            if (Vector3.Distance(transform.position, target) < 0.001f)
                pathIndex++;

            yield return null;
        }
        hasReachedEnd = true;

        while (hasReachedEnd)
        {
            if (baseHealth != null)
                baseHealth.TakeDamage(attackDamage);

            yield return new WaitForSeconds(attackInterval);
        }
    }
}
