using UnityEngine;
using System.Collections;
using UnityEngine.VFX;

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

            w++;
            if (w > waves.Length) break;
            yield return new WaitForSeconds(waveDelay);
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
        enemy.SetMapGenerator(mapGenerator);
        enemy.SetBaseHealth(baseHealth);

    }
}
//enemyScript.waypoints = waypoints; waves[w].monster[i].enemyPrefab