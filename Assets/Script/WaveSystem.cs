using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class Monster
{
    [Tooltip("웨이브 내 출현 비율 가중치")]
    public int EnemyCount;
    public GameObject enemyPrefab;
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
    [Min(1f), Tooltip("웨이브 스폰 시간(초). 테스트는 20초, 실제 진행은 300초로 설정")]
    public float waveDurationSeconds = 300f;
    [Min(0.1f), Tooltip("몹 생성 간격(초)")]
    public float spawnIntervalSeconds = 1f;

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

    // 플레이어 추적 모드(playerTarget 지정)면 경로용 맵 생성기를 기다리지 않음
    private bool MapReady =>
        playerTarget != null ||
        (mapGenerator != null && mapGenerator.isGenerated && !mapGenerator.isGenerating &&
         mapGenerator.enemyPath != null && mapGenerator.enemyPath.Count > 0);

    IEnumerator WaveRoutine()
    {
        if (waves == null || waves.Length == 0)
            yield break;

        // 최초 맵 생성 대기
        while (!MapReady)
        {
            yield return null;
        }

        yield return firstWaveAnnouncement.Show(1);

        while (w < waves.Length)
        {
            float spawnEndsAt = Time.time + Mathf.Max(1f, waveDurationSeconds);
            var bosses = new List<int>();
            List<int> spawnOrder = BuildSpawnOrder(waves[w], bosses);
            int spawnIndex = 0;
            while (Time.time < spawnEndsAt)
            {
                while (Time.time < spawnEndsAt && !MapReady)
                {
                    yield return null;
                }

                if (Time.time >= spawnEndsAt) break;
                if (spawnOrder.Count == 0) break;
                if (spawnIndex == spawnOrder.Count)
                {
                    spawnOrder = BuildSpawnOrder(waves[w]);
                    spawnIndex = 0;
                }
                if (spawnOrder.Count == 0) break;
                int i = spawnOrder[spawnIndex++];
                SpawnEnemy(w, i);
                float delay = Mathf.Max(0.1f, spawnIntervalSeconds);
                yield return new WaitForSeconds(Mathf.Min(delay, Mathf.Max(0f, spawnEndsAt - Time.time)));
            }

            foreach (int bossIndex in bosses)
                yield return SpawnBoss(bossIndex);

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

    private List<int> BuildSpawnOrder(Wave wave, List<int> bosses = null)
    {
        var order = new List<int>();
        var extras = new List<int>();
        for (int i = 0; i < wave.monster.Length; i++)
        {
            Monster monster = wave.monster[i];
            if (monster.enemyPrefab == null || monster.EnemyCount <= 0) continue;
            Enemy profile = monster.enemyPrefab.GetComponent<Enemy>();
            if (profile != null && (profile.IsMidBoss || profile.IsFinalBoss))
            {
                if (bosses != null) bosses.Add(i);
                continue;
            }
            order.Add(i);
            for (int n = 1; n < monster.EnemyCount; n++) extras.Add(i);
        }
        Shuffle(order);
        Shuffle(extras);
        order.AddRange(extras);
        return order;
    }

    private static void Shuffle(List<int> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int swap = Random.Range(0, i + 1);
            int item = items[i];
            items[i] = items[swap];
            items[swap] = item;
        }
    }

    private IEnumerator SpawnBoss(int index)
    {
        while (!MapReady)
            yield return null;

        Enemy boss = SpawnEnemy(w, index);
        MidBossEffects effects = boss != null ? boss.GetComponent<MidBossEffects>() : null;
        if (boss == null || effects == null || !effects.showEntrance) yield break;
        if (entranceSequence == null) entranceSequence = gameObject.AddComponent<BossEntranceSequence>();
        if (entranceSequence.Prepare()) yield return entranceSequence.Play(boss, effects);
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

    // 화면 밖 랜덤 위치를 고르되, 추적 모드에서는 벽/장애물 안이나 갇힌 곳이 아닌
    // "플레이어까지 걸어갈 수 있는 칸"으로 보정함 (못 찾으면 다른 위치로 최대 12번 재시도)
    private Vector3 GetSpawnPosition()
    {
        Vector3 fallback = RandomOffscreenPosition();
        if (playerTarget == null) return fallback;
        for (int i = 0; i < 12; i++)
        {
            Vector3 candidate = i == 0 ? fallback : RandomOffscreenPosition();
            if (EnemyNavigator.TryGetSpawnCell(candidate, playerTarget.position, 4, out Vector3 cell))
                return cell;
        }
        return fallback;
    }

    private Vector3 RandomOffscreenPosition()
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
        CompleteGame();
    }

    private void CompleteGame()
    {
        if (IsCleared || baseHealth == null || baseHealth.currentHealth <= 0f) return;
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
