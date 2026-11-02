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
    public Transform spawnPoint;
    public Transform[] waypoints;
    public float waveDelay = 5f;

    [Header("Wave 1 start announcement")]
    public WaveStartAnnouncement firstWaveAnnouncement = new WaveStartAnnouncement();

    [Header("Wave 2 start announcement")]
    public WaveStartAnnouncement secondWaveAnnouncement = new WaveStartAnnouncement();
    [Header("Wave 3 start announcement")]
    public WaveStartAnnouncement thirdWaveAnnouncement = new WaveStartAnnouncement();
    private readonly List<Enemy> livingEnemies = new List<Enemy>();
    private int w = 0;
    [Header("Final boss presentation")]
    public bool showFinalBossHealthBar = true;
    public bool showGameClearScreen = true;
    public bool IsCleared { get; private set; }
    private FinalBossPresentation bossPresentation;
    private BossEntranceSequence entranceSequence;

    private void OnDisable()
    {
        if (entranceSequence != null) entranceSequence.Cancel();
        StopAllCoroutines();
    }

    public RandomMapGenerator mapGenerator;
    public BaseHealth baseHealth;
    void Start()
    {
        if (mapGenerator == null)
        {
            Debug.LogError("WaveSystem: Map Generator가 연결되지 않아 웨이브를 시작할 수 없습니다.", this);
            return;
        }
        StartCoroutine(WaveRoutine());
    }

    IEnumerator WaveRoutine()
    {
        if (waves == null || waves.Length == 0)
        {
            Debug.LogError("WaveSystem: 웨이브 데이터가 비어 있습니다.", this);
            yield break;
        }
        while (!mapGenerator.isGenerated)
            yield return null;
        if (mapGenerator.enemyPath == null || mapGenerator.enemyPath.Count == 0)
        {
            Debug.LogError("WaveSystem: 맵 경로가 생성되지 않아 웨이브를 시작할 수 없습니다.", this);
            yield break;
        }
        yield return firstWaveAnnouncement.Show(1);
        while (true)
        {
            if (waves[w] == null || waves[w].monster == null || waves[w].monster.Length == 0)
            {
                Debug.LogError($"WaveSystem: {w + 1} 웨이브의 적 설정이 비어 있습니다.", this);
                yield break;
            }
            int enemySpecies = waves[w].monster.Length;
            for (int i = 0; i < enemySpecies; i++)
            {
                int enemyCount = waves[w].monster[i].EnemyCount;
                for(int e = 0; e < enemyCount; e++)
                {
                    Enemy spawned = SpawnEnemy(w,i);
                    MidBossEffects effects = spawned != null ? spawned.GetComponent<MidBossEffects>() : null;
                    if (spawned != null && (spawned.IsMidBoss || spawned.IsFinalBoss) && effects != null && effects.showEntrance)
                    {
                        if (entranceSequence == null) entranceSequence = gameObject.AddComponent<BossEntranceSequence>();
                        if (entranceSequence.Prepare()) yield return entranceSequence.Play(spawned, effects);
                    }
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
            if (w == 2) yield return thirdWaveAnnouncement.Show(3);
        }
    }

    Enemy SpawnEnemy(int w, int i)
    {
        Monster monster = waves[w].monster[i];
        if (monster == null || monster.enemyPrefab == null)
        {
            Debug.LogError($"WaveSystem: {w + 1} 웨이브 {i + 1}번째 적 프리팹이 비어 있습니다.", this);
            return null;
        }

        Vector3 spawnPosition = spawnPoint != null
            ? spawnPoint.position
            : mapGenerator.enemyPath[0];
        GameObject zombie = Instantiate(monster.enemyPrefab, spawnPosition, Quaternion.identity);
        Enemy enemy = zombie.GetComponent<Enemy>();
        if (enemy == null)
        {
            Debug.LogError($"WaveSystem: '{monster.enemyPrefab.name}' 프리팹에 Enemy 컴포넌트가 없습니다.", monster.enemyPrefab);
            Destroy(zombie);
            return null;
        }
        RegisterEnemy(enemy);
        enemy.SetMapGenerator(mapGenerator);
        enemy.SetBaseHealth(baseHealth);
        if (mapGenerator != null && mapGenerator.enemyPath != null && mapGenerator.enemyPath.Count > 0)
            zombie.transform.position = mapGenerator.enemyPath[0];
        return enemy;
    }

    // Includes summoned enemies so a wave cannot finish while summons are still alive.
    public void RegisterEnemy(Enemy enemy)
    {
        if (enemy == null || livingEnemies.Contains(enemy)) return;
        livingEnemies.Add(enemy);
        enemy.SetWaveSystem(this);
        if (enemy.IsFinalBoss && showFinalBossHealthBar)
        {
            if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
            bossPresentation.ShowBoss(enemy);
        }
    }

    public void NotifyEnemyDefeated(Enemy enemy)
    {
        // Only a defeated final boss counts: scene unloads and despawns do not trigger victory.
        if (IsCleared || enemy == null || !enemy.IsFinalBoss || enemy.health > 0 ||
            baseHealth == null || baseHealth.currentHealth <= 0f) return;
        IsCleared = true;
        StopAllCoroutines();
        baseHealth.EndCombat();
        foreach (Enemy living in livingEnemies)
            if (living != null) living.StopCombat();
        TowerTargeting.StopAllForVictory();
        foreach (EnemyArrow arrow in FindObjectsByType<EnemyArrow>(FindObjectsSortMode.None)) Destroy(arrow.gameObject);
        foreach (MedusaGaze gaze in FindObjectsByType<MedusaGaze>(FindObjectsSortMode.None)) Destroy(gaze.gameObject);
        foreach (NecromancerSpellFlash spell in FindObjectsByType<NecromancerSpellFlash>(FindObjectsSortMode.None)) Destroy(spell.gameObject);
        foreach (Tower tower in FindObjectsByType<Tower>(FindObjectsSortMode.None)) tower.StopForVictory();
        if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
        bossPresentation.ShowVictory(showGameClearScreen);
    }
}
//enemyScript.waypoints = waypoints; waves[w].monster[i].enemyPrefab
