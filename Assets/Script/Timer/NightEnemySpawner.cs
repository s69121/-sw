
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class NightEnemySpawner : MonoBehaviour
{
    [Header("시스템 연결")]

    public SurvivalTimeManager timeManager;

    public WaveSystem waveSystem;

    public Transform player;

    public Camera gameCamera;

    [Header("점거 0개 - 기본 몬스터")]

    public GameObject goblinPrefab;

    public GameObject slimePrefab;

    [Header("점거 1개 - 추가 몬스터")]

    public GameObject centaurPrefab;

    public GameObject skeletonPrefab;

    [Header("점거 2개 - 추가 몬스터")]

    public GameObject ghostPrefab;

    public GameObject vampirePrefab;

    [Header("스폰 설정")]

    [Min(0.1f)]
    public float spawnInterval = 1.5f;

    [Min(1)]
    public int maxLivingEnemies = 50;

    [Min(0.5f)]
    public float screenMargin = 1.5f;

    [Range(10f, 180f)]
    public float spawnAngle = 90f;

    [Min(1)]
    public int spawnAttempts = 40;

    private float spawnTimer;

    private bool wasNight;

    private PlayerMovement playerMovement;

    private int wallMask;

    private readonly List<GameObject> spawnPool =
        new List<GameObject>();

    private void Start()
    {
        if (timeManager == null)
            timeManager = SurvivalTimeManager.Instance;

        if (waveSystem == null)
            waveSystem =
                FindAnyObjectByType<WaveSystem>();

        if (player == null && waveSystem != null)
            player = waveSystem.playerTarget;

        if (player == null)
        {
            GameObject obj =
                GameObject.FindWithTag("Player");

            if (obj != null)
                player = obj.transform;
        }

        if (player != null)
            playerMovement =
                player.GetComponent<PlayerMovement>();

        if (gameCamera == null)
            gameCamera = Camera.main;

        wallMask = LayerMask.GetMask(
            CityMap.BuildingWallLayer,
            CityMap.MapBoundsLayer);
    }

    private void Update()
    {
        if (timeManager == null ||
            player == null ||
            gameCamera == null ||
            waveSystem == null)
            return;

        bool finalBossBattle = waveSystem.FinalBossSpawned;
        if ((!finalBossBattle && timeManager.IsFinished) ||
            !timeManager.HasStarted ||
            waveSystem.IsGameOver ||
            waveSystem.IsCleared)
            return;

        if (PauseManager.IsPaused ||
            BossEntranceSequence.IsPlaying)
            return;

        // 낮에는 스폰하지 않음
        if (!finalBossBattle && !timeManager.IsNight)
        {
            wasNight = false;
            spawnTimer = 0f;
            return;
        }

        // 밤이 시작되는 순간
        if (!wasNight)
        {
            wasNight = true;
            spawnTimer = 0f;
        }

        spawnTimer -= Time.deltaTime;

        if (spawnTimer > 0f)
            return;

        spawnTimer = spawnInterval;

        if (CountLivingEnemies() >= maxLivingEnemies)
            return;

        if (!waveSystem.CanSpawnRegular)
            return;

        SpawnNightEnemy(finalBossBattle);
    }

    private int CountLivingEnemies()
    {
        int count = 0;

        foreach (Enemy enemy in Enemy.ActiveEnemies)
        {
            if (enemy != null &&
                enemy.health > 0f &&
                !enemy.CombatEnded)
            {
                count++;
            }
        }

        return count;
    }

    private void BuildSpawnPool()
    {
        spawnPool.Clear();

        AddPrefab(goblinPrefab);
        AddPrefab(slimePrefab);

        int count = timeManager.CapturedZoneCount;

        if (count >= 1)
        {
            AddPrefab(centaurPrefab);
            AddPrefab(skeletonPrefab);
        }

        if (count >= 2)
        {
            AddPrefab(ghostPrefab);
            AddPrefab(vampirePrefab);
        }
    }

    private void AddPrefab(GameObject prefab)
    {
        if (prefab == null)
            return;

        Enemy profile = prefab.GetComponent<Enemy>();

        if (profile == null ||
            profile.IsMidBoss ||
            profile.IsFinalBoss)
            return;

        spawnPool.Add(prefab);
    }

    private void SpawnNightEnemy(bool allDirections)
    {
        BuildSpawnPool();

        if (spawnPool.Count == 0)
            return;

        if (!TryGetSpawnPosition(allDirections, out Vector3 position))
            return;

        GameObject prefab = spawnPool[
            Random.Range(0, spawnPool.Count)];

        GameObject instance = Instantiate(
            prefab,
            position,
            Quaternion.identity);

        Enemy enemy = instance.GetComponent<Enemy>();

        if (enemy == null)
        {
            Destroy(instance);
            return;
        }

        // 기존 퀘스트 및 처치 집계 유지
        enemy.QuestSourcePrefab = prefab;

        // 기존 WaveSystem에 몬스터 등록
        waveSystem.RegisterEnemy(enemy);

        // 기존 추적 AI 유지
        enemy.SetChaseTarget(player);
    }

    private bool TryGetSpawnPosition(
        bool allDirections, out Vector3 position)
    {
        position = Vector3.zero;

        Vector2 origin = player.position;

        Vector2 facing = playerMovement != null
            ? playerMovement.FacingDirection
            : Vector2.down;

        float depth = gameCamera.WorldToViewportPoint(
            player.position).z;

        Vector3 min = gameCamera.ViewportToWorldPoint(
            new Vector3(0f, 0f, depth));

        Vector3 max = gameCamera.ViewportToWorldPoint(
            new Vector3(1f, 1f, depth));

        min.x -= screenMargin;
        min.y -= screenMargin;

        max.x += screenMargin;
        max.y += screenMargin;

        for (int i = 0; i < spawnAttempts; i++)
        {
            float angle = allDirections
                ? Random.Range(-180f, 180f)
                : Random.Range(-spawnAngle * 0.5f, spawnAngle * 0.5f);

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle)
                * facing;

            float tx = direction.x > 0.0001f
                ? (max.x - origin.x) / direction.x
                : direction.x < -0.0001f
                    ? (min.x - origin.x) / direction.x
                    : float.PositiveInfinity;

            float ty = direction.y > 0.0001f
                ? (max.y - origin.y) / direction.y
                : direction.y < -0.0001f
                    ? (min.y - origin.y) / direction.y
                    : float.PositiveInfinity;

            float distance = Mathf.Min(
                tx > 0f ? tx : float.PositiveInfinity,
                ty > 0f ? ty : float.PositiveInfinity);

            if (float.IsInfinity(distance))
                continue;

            Vector3 candidate =
                origin + direction * distance;

            candidate.z = player.position.z;

            if (!IsValidSpawn(candidate))
                continue;

            position = candidate;
            return true;
        }

        // 전방이 막혀 있으면 다른 방향의
        // 화면 밖 위치를 탐색
        for (int i = 0; i < spawnAttempts; i++)
        {
            Vector3 candidate;

            switch (Random.Range(0, 4))
            {
                case 0:
                    candidate = new Vector3(
                        min.x,
                        Random.Range(min.y, max.y),
                        player.position.z);
                    break;

                case 1:
                    candidate = new Vector3(
                        max.x,
                        Random.Range(min.y, max.y),
                        player.position.z);
                    break;

                case 2:
                    candidate = new Vector3(
                        Random.Range(min.x, max.x),
                        min.y,
                        player.position.z);
                    break;

                default:
                    candidate = new Vector3(
                        Random.Range(min.x, max.x),
                        max.y,
                        player.position.z);
                    break;
            }

            if (!IsValidSpawn(candidate))
                continue;

            position = candidate;
            return true;
        }

        return false;
    }

    private bool IsValidSpawn(Vector3 position)
    {
        Vector3 viewport =
            gameCamera.WorldToViewportPoint(position);

        // 화면 내부 스폰 금지
        if (viewport.x >= 0f && viewport.x <= 1f &&
            viewport.y >= 0f && viewport.y <= 1f)
            return false;

        CityMap map = CityMap.Instance;

        if (map != null)
        {
            Rect bounds = map.Bounds;

            bounds.xMin += 1f;
            bounds.yMin += 1f;

            bounds.xMax -= 1f;
            bounds.yMax -= 1f;

            if (!bounds.Contains(position))
                return false;
        }

        if (BuildingLayout
            .IsInsideAnyWallEnclosedSpace(position))
            return false;

        if (Physics2D.OverlapCircle(
            position, 0.4f, wallMask) != null)
            return false;

        return EnemyNavigator.CanReach(
            position,
            player.position);
    }
}
