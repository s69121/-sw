using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public RandomMapGenerator mapGenerator;
    public float moveSpeed = 2f;

    private List<Vector3> enemyPath;
    private int pathIndex = 0;
    public int health = 100;
    public float attackDamage = 1f;
    public float attackInterval = 1f;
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
    public void TakeDamage(int damage)
    {
        health -= damage;

        healthBar.localScale = new Vector3(health / maxHealth, 0.1f,1f);

        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }

    IEnumerator Start()
    {
        while (mapGenerator == null || !mapGenerator.isGenerated)
            yield return null;

        enemyPath = new List<Vector3>(
            mapGenerator.enemyPath
        );

        if (enemyPath == null || enemyPath.Count == 0)
        {
            Destroy(gameObject);
            yield break;
        }

        transform.position = enemyPath[0];
        pathIndex = 1;

        while (true)
        {
            // 맵이 재생성되는 경우
            if (mapGenerator.isGenerating)
            {
                // 이전 경로에서 현재 진행률 계산
                float progress = GetPathProgress(
                    enemyPath,
                    transform.position
                );

                // 새로운 맵 생성 완료까지 대기
                while (mapGenerator.isGenerating)
                {
                    yield return null;
                }

                // 새로운 경로 가져오기
                enemyPath = new List<Vector3>(
                    mapGenerator.enemyPath
                );

                if (enemyPath.Count == 0)
                {
                    Destroy(gameObject);
                    yield break;
                }

                // 기존 진행률에 해당하는 새 경로 위치 계산
                transform.position = GetPositionOnPath(
                    enemyPath,
                    progress,
                    out pathIndex
                );

                hasReachedEnd = false;
            }

            // 아직 이동할 경로가 남아 있는 경우
            if (pathIndex < enemyPath.Count)
            {
                Vector3 target = enemyPath[pathIndex];

                transform.position = Vector3.MoveTowards(
                    transform.position,
                    target,
                    moveSpeed * Time.deltaTime
                );

                if (
                    Vector3.Distance(
                        transform.position,
                        target
                    ) < 0.001f
                )
                {
                    pathIndex++;
                }

                yield return null;
            }
            else
            {
                // 길의 끝에 도착
                hasReachedEnd = true;

                if (baseHealth != null)
                {
                    baseHealth.TakeDamage(attackDamage);
                }

                yield return new WaitForSeconds(
                    attackInterval
                );
            }
        }
    }
    // 현재 몬스터가 경로의 몇 %까지 이동했는지 계산
    float GetPathProgress(
        List<Vector3> path,
        Vector3 position
    )
    {
        if (path == null || path.Count < 2)
            return 0f;

        float totalLength = 0f;

        for (int i = 0; i < path.Count - 1; i++)
        {
            totalLength += Vector3.Distance(
                path[i],
                path[i + 1]
            );
        }

        if (totalLength <= 0f)
            return 0f;

        float closestDistance = float.PositiveInfinity;
        float distanceAlongPath = 0f;
        float accumulatedDistance = 0f;

        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 start = path[i];
            Vector3 end = path[i + 1];

            Vector3 segment = end - start;

            float segmentLength = segment.magnitude;

            if (segmentLength <= 0f)
                continue;

            float t = Mathf.Clamp01(
                Vector3.Dot(
                    position - start,
                    segment
                ) / segment.sqrMagnitude
            );

            Vector3 closestPoint = start + segment * t;

            float distance = (
                position - closestPoint
            ).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;

                distanceAlongPath =
                    accumulatedDistance + segmentLength * t;
            }

            accumulatedDistance += segmentLength;
        }

        return Mathf.Clamp01(
            distanceAlongPath / totalLength
        );
    }

    // 새로운 경로에서 기존 진행률에 해당하는 위치 계산
    Vector3 GetPositionOnPath(
        List<Vector3> path,
        float progress,
        out int nextIndex
    )
    {
        nextIndex = 1;

        if (path == null || path.Count == 0)
            return transform.position;

        if (path.Count == 1)
        {
            nextIndex = path.Count;
            return path[0];
        }

        float totalLength = 0f;

        for (int i = 0; i < path.Count - 1; i++)
        {
            totalLength += Vector3.Distance(
                path[i],
                path[i + 1]
            );
        }

        if (totalLength <= 0f)
        {
            nextIndex = path.Count;
            return path[path.Count - 1];
        }

        float targetDistance = progress * totalLength;

        float accumulatedDistance = 0f;

        for (int i = 0; i < path.Count - 1; i++)
        {
            float segmentLength = Vector3.Distance(
                path[i],
                path[i + 1]
            );

            if (
                targetDistance <= accumulatedDistance + segmentLength ||
                i == path.Count - 2
            )
            {
                float t = Mathf.Clamp01(
                    (targetDistance - accumulatedDistance)
                    / segmentLength
                );

                nextIndex = i + 1;

                return Vector3.Lerp(
                    path[i],
                    path[i + 1],
                    t
                );
            }

            accumulatedDistance += segmentLength;
        }

        nextIndex = path.Count;

        return path[path.Count - 1];
    }
}
