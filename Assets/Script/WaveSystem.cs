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
    //public Transform spawnPoint;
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
    public Transform playerTarget;
    void Start()
    {
        StartCoroutine(WaveRoutine());
    }

    IEnumerator WaveRoutine()
    {
        if (waves == null || waves.Length == 0)
            yield break;

        // 최초 맵 생성 대기
        while (mapGenerator == null ||
               !mapGenerator.isGenerated ||
               mapGenerator.isGenerating ||
               mapGenerator.enemyPath == null ||
               mapGenerator.enemyPath.Count == 0)
        {
            yield return null;
        }

        yield return firstWaveAnnouncement.Show(1);

        while (w < waves.Length)
        {
            int enemySpecies = waves[w].monster.Length;

            for (int i = 0; i < enemySpecies; i++)
            {
                int enemyCount = waves[w].monster[i].EnemyCount;

                for (int e = 0; e < enemyCount; e++)
                {
                    // 맵이 재생성 중이면 완료될 때까지 기다림
                    while (mapGenerator == null ||
                           !mapGenerator.isGenerated ||
                           mapGenerator.isGenerating ||
                           mapGenerator.enemyPath == null ||
                           mapGenerator.enemyPath.Count == 0)
                    {
                        yield return null;
                    }

                    Enemy spawned = SpawnEnemy(w, i);

                    MidBossEffects effects = spawned != null
                        ? spawned.GetComponent<MidBossEffects>()
                        : null;

                    if (spawned != null &&
                        (spawned.IsMidBoss || spawned.IsFinalBoss) &&
                        effects != null &&
                        effects.showEntrance)
                    {
                        if (entranceSequence == null)
                            entranceSequence = gameObject.AddComponent<BossEntranceSequence>();

                        if (entranceSequence.Prepare())
                            yield return entranceSequence.Play(spawned, effects);
                    }

                    yield return new WaitForSeconds(
                        waves[w].monster[i].spawnDelay
                    );
                }
            }

            // 살아 있는 몬스터가 모두 처치될 때까지 대기
            while (true)
            {
                livingEnemies.RemoveAll(enemy => enemy == null);

                if (livingEnemies.Count == 0)
                    break;

                yield return null;
            }

            w++;

            if (w >= waves.Length)
                break;

            yield return new WaitForSeconds(waveDelay);

            if (w == 1)
                yield return secondWaveAnnouncement.Show(2);

            if (w == 2)
                yield return thirdWaveAnnouncement.Show(3);
        }
    }

    Enemy SpawnEnemy(int w, int i)
    {
        Vector3 spawnPosition = GetSpawnPosition();

        GameObject zombie = Instantiate(
            waves[w].monster[i].enemyPrefab,
            spawnPosition,
            Quaternion.identity
        );

        Enemy enemy = zombie.GetComponent<Enemy>();

        if (enemy == null)
        {
            Debug.LogError("몬스터 Prefab에 Enemy 스크립트가 없습니다.");
            Destroy(zombie);
            return null;
        }

        RegisterEnemy(enemy);

        enemy.SetMapGenerator(mapGenerator);
        enemy.SetBaseHealth(baseHealth);
        enemy.SetChaseTarget(playerTarget);

        return enemy;
    }

    private Vector3 GetSpawnPosition()
    {
        Camera cam = Camera.main;
        float depth = Mathf.Abs(cam.transform.position.z);
        Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
        float margin = 1f;

        switch (Random.Range(0, 4))
        {
            case 0: return new Vector3(min.x - margin, Random.Range(min.y, max.y), 0f);
            case 1: return new Vector3(max.x + margin, Random.Range(min.y, max.y), 0f);
            case 2: return new Vector3(Random.Range(min.x, max.x), min.y - margin, 0f);
            default: return new Vector3(Random.Range(min.x, max.x), max.y + margin, 0f);
        }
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
        foreach (EnemyArrow arrow in FindObjectsByType<EnemyArrow>(FindObjectsSortMode.None)) Destroy(arrow.gameObject);
        foreach (NecromancerSpellFlash spell in FindObjectsByType<NecromancerSpellFlash>(FindObjectsSortMode.None)) Destroy(spell.gameObject);
        foreach (Tower tower in FindObjectsByType<Tower>(FindObjectsSortMode.None)) tower.StopForVictory();
        if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
        bossPresentation.ShowVictory(showGameClearScreen);
    }
}
//enemyScript.waypoints = waypoints; waves[w].monster[i].enemyPrefab
