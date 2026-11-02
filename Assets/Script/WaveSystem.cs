using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class Monster
{
    public int EnemyCount;
    public GameObject enemyPrefab;
    public float spawnDelay;
    
}
[System.Serializable]
public class Wave
{
    public Monster[] monster;
    public float waveDelay;
}

public class WaveSystem : MonoBehaviour
{
    public Wave[] waves;
   // public Transform spawnPoint;
    public Transform[] waypoints;
    public float waveDelay = 5f;

    [Header("Wave 1 start announcement")]
    public WaveStartAnnouncement firstWaveAnnouncement = new WaveStartAnnouncement();

    [Header("Wave 2 start announcement")]
    public WaveStartAnnouncement secondWaveAnnouncement = new WaveStartAnnouncement();
    private readonly List<Enemy> livingEnemies = new List<Enemy>();
    private int w = 0;

    public RandomMapGenerator mapGenerator;
    public BaseHealth baseHealth;
    IEnumerator Start()
    {
        // 랜덤 맵이 생성될 때까지 대기
        while (mapGenerator == null ||
               !mapGenerator.isGenerated ||
               mapGenerator.isGenerating)
        {
            yield return null;
        }

        StartCoroutine(WaveRoutine());
    }

    IEnumerator WaveRoutine()
    {
        if (waves == null || waves.Length == 0) yield break;
        while (mapGenerator != null && !mapGenerator.isGenerated)
            yield return null;
        yield return firstWaveAnnouncement.Show(1);
        while (true)
        {
            int enemySpecies = waves[w].monster.Length;
            

            for (int i = 0; i < enemySpecies; i++)
            {
                int enemyCount = waves[w].monster[i].EnemyCount;
                for(int e = 0; e < enemyCount; e++)
                {
                    // 맵 생성이 완료될 때까지 대기
                    while (mapGenerator == null ||
                           !mapGenerator.isGenerated ||
                           mapGenerator.isGenerating ||
                           mapGenerator.enemyPath == null ||
                           mapGenerator.enemyPath.Count == 0)
                    {
                        yield return null;
                    }

                    SpawnEnemy(w,i);
                    yield return new WaitForSeconds(waves[w].monster[i].spawnDelay);
                }
            }

            // Spawning finishes first; surviving enemies must all be defeated before advancing.
            while (true)
            {
                livingEnemies.RemoveAll(enemy => enemy == null);
                if (livingEnemies.Count == 0) break;
                yield return null;
            }
            w++;
            if (w >= waves.Length) break;
            yield return new WaitForSeconds(waveDelay);
            if (w == 1) yield return secondWaveAnnouncement.Show(2);
        }
    }

    void SpawnEnemy(int w, int i)
    {

        if (mapGenerator == null ||
       !mapGenerator.isGenerated ||
       mapGenerator.isGenerating ||
       mapGenerator.enemyPath == null ||
       mapGenerator.enemyPath.Count == 0)
        {
            Debug.LogWarning("맵이 준비되지 않아 몬스터 생성을 건너뜁니다.");
            return;
        }

        // 랜덤 길의 첫 번째 위치 가져오기
        Vector3 spawnPosition = mapGenerator.enemyPath[0];

        GameObject zombie = Instantiate(waves[w].monster[i].enemyPrefab, spawnPosition, Quaternion.identity);

        Enemy enemy = zombie.GetComponent<Enemy>();
        livingEnemies.Add(enemy);
        enemy.SetMapGenerator(mapGenerator);
        enemy.SetBaseHealth(baseHealth);

    }
}
//enemyScript.waypoints = waypoints; waves[w].monster[i].enemyPrefab
