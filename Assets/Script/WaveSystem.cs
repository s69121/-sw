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
    public Transform spawnPoint;
    public Transform[] waypoints;
    public float waveDelay = 5f;

    [Header("Wave 1 start announcement")]
    public WaveStartAnnouncement firstWaveAnnouncement = new WaveStartAnnouncement();

    private int w = 0;

    public RandomMapGenerator mapGenerator;
    public BaseHealth baseHealth;
    void Start()
    {
        StartCoroutine(WaveRoutine());
    }

    IEnumerator WaveRoutine()
    {
        if (waves == null || waves.Length == 0) yield break;
        while (mapGenerator != null && !mapGenerator.isGenerated)
            yield return null;
        yield return firstWaveAnnouncement.Show();
        while (true)
        {
            int enemySpecies = waves[w].monster.Length;
            

            for (int i = 0; i < enemySpecies; i++)
            {
                int enemyCount = waves[w].monster[i].EnemyCount;
                for(int e = 0; e < enemyCount; e++)
                {
                    SpawnEnemy(w,i);
                    yield return new WaitForSeconds(waves[w].monster[i].spawnDelay);
                }
            }

            w++;
            if (w >= waves.Length) break;
            yield return new WaitForSeconds(waveDelay);
        }
    }

    void SpawnEnemy(int w, int i)
    {
        GameObject zombie = Instantiate(waves[w].monster[i].enemyPrefab, spawnPoint.position, Quaternion.identity);

        Enemy enemy = zombie.GetComponent<Enemy>();
        enemy.SetMapGenerator(mapGenerator);
        enemy.SetBaseHealth(baseHealth);

    }
}
//enemyScript.waypoints = waypoints; waves[w].monster[i].enemyPrefab
