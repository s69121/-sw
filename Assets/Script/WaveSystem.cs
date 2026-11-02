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
        GameObject zombie = Instantiate(waves[w].monster[i].enemyPrefab, spawnPoint.position, Quaternion.identity);
        Enemy enemy = zombie.GetComponent<Enemy>();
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
