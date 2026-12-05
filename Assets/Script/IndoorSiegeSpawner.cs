using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 실내 포위 생성기
//   플레이어가 건물 안(적 생성 금지 구역)에 있으면 화면 가장자리가 대부분 건물 안쪽이라
//   WaveSystem이 생성 자리를 못 찾아 적이 끊김. 이때만 건물 밖·화면 밖의 가까운 곳에서
//   일반 적을 보충 생성해 문으로 들어오게 함.
//   - WaveSystem이 그사이 직접 생성에 성공했다면 보충하지 않음 (적이 더 많아지지 않음)
//   - WaveSystem은 수정하지 않고 공개된 기능(진행 상태, 웨이브 데이터, 적 등록)만 사용
//   - 게임 시작 시 WaveSystem 오브젝트에 자동으로 붙음
public class IndoorSiegeSpawner : MonoBehaviour
{
    [Tooltip("플레이어가 건물 안에 있을 때 건물 밖에서 적을 보충 생성합니다.")]
    public bool siegeEnabled = true;

    [Tooltip("현재 밤의 생성 주기 × 이 값 동안 새 적이 하나도 없으면 한 마리를 보충합니다.")]
    [Min(1f)] public float waitMultiplier = 1.5f;

    private const float ScanInterval = 0.2f;
    private const float RingStep = 1.5f;
    private const float RingRange = 14f;
    private const int RingSamples = 24;

    private WaveSystem waves;
    private Transform player;
    private readonly HashSet<Enemy> knownEnemies = new HashSet<Enemy>();
    private float lastNewEnemyTime;
    private float nextScan;
    private int wallMask = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

    private static void Attach()
    {
        WaveSystem w = FindAnyObjectByType<WaveSystem>();
        if (w != null && w.GetComponent<IndoorSiegeSpawner>() == null)
            w.gameObject.AddComponent<IndoorSiegeSpawner>();
    }

    private void Awake()
    {
        waves = GetComponent<WaveSystem>();
        lastNewEnemyTime = Time.time;
    }

    private void Update()
    {
        // 웨이브 진행 중(보스 등장 전)에만 동작. 그 외에는 대기 시간을 계속 초기화
        if (!siegeEnabled || waves == null || !waves.IsWaveActive || waves.BossSpawnedThisWave)
        {
            lastNewEnemyTime = Time.time;
            return;
        }

        if (Time.time >= nextScan)
        {
            nextScan = Time.time + ScanInterval;
            ScanNewEnemies();
        }

        if (player == null) player = waves.playerTarget;
        if (player == null) return;
        if (!BuildingLayout.IsInsideAnyWallEnclosedSpace(player.position)) return;

        Wave wave = waves.CurrentWaveData;
        if (wave == null) return;
        float wait = Mathf.Max(0.1f, wave.spawnInterval) * waitMultiplier;
        if (Time.time - lastNewEnemyTime < wait) return;
        if (!waves.CanSpawnRegular) return;

        lastNewEnemyTime = Time.time;   // 자리를 못 찾아도 다음 주기에 다시 시도
        SpawnOne(wave);
    }

    // 새로 나타난 적(WaveSystem 생성, 소환, 보충 모두)이 있으면 마지막 생성 시각을 갱신
    private void ScanNewEnemies()
    {
        if (knownEnemies.Count > 500) knownEnemies.Clear();
        foreach (Enemy e in Enemy.ActiveEnemies)
            if (e != null && knownEnemies.Add(e))
                lastNewEnemyTime = Time.time;
    }

    private void SpawnOne(Wave wave)
    {
        GameObject prefab = PickRegular(wave);
        if (prefab == null || !TryFindOutsidePosition(out Vector3 pos)) return;

        GameObject go = Instantiate(prefab, pos, Quaternion.identity);
        Enemy enemy = go.GetComponent<Enemy>();
        if (enemy == null) { Destroy(go); return; }
        enemy.QuestSourcePrefab = prefab;
        if (!Mathf.Approximately(wave.healthMultiplier, 1f))
        {
            enemy.maxHealth *= wave.healthMultiplier;
            enemy.health = Mathf.Max(1f, enemy.health * wave.healthMultiplier);
        }
        if (!Mathf.Approximately(wave.speedMultiplier, 1f)) enemy.moveSpeed *= wave.speedMultiplier;
        waves.RegisterEnemy(enemy);
        enemy.SetChaseTarget(player);
        knownEnemies.Add(enemy);
    }

    // 현재 밤의 생성 가중치대로 일반 적을 고름 (보스 제외, WaveSystem과 같은 규칙)
    private static GameObject PickRegular(Wave wave)
    {
        if (wave.monster == null) return null;
        float total = 0f;
        foreach (Monster m in wave.monster)
            if (IsRegular(m)) total += m.spawnWeight;
        if (total <= 0f) return null;
        float roll = Random.value * total;
        foreach (Monster m in wave.monster)
        {
            if (!IsRegular(m)) continue;
            roll -= m.spawnWeight;
            if (roll <= 0f) return m.enemyPrefab;
        }
        return null;
    }

    private static bool IsRegular(Monster m)
    {
        if (m == null || !m.enabled || m.spawnWeight <= 0f || m.enemyPrefab == null) return false;
        Enemy profile = m.enemyPrefab.GetComponent<Enemy>();
        return profile != null && !profile.IsMidBoss && !profile.IsFinalBoss;
    }

    // 플레이어 주변을 원 모양으로 넓혀 가며 화면 밖·건물 밖의 생성 가능한 지점을 찾음 (가까운 원부터)
    private bool TryFindOutsidePosition(out Vector3 position)
    {
        position = Vector3.zero;
        Camera cam = Camera.main;
        Vector2 origin = player.position;
        float start = 10f;
        if (cam != null)
        {
            float depth = Mathf.Abs(cam.transform.position.z - player.position.z);
            Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
            Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
            start = ((Vector2)(max - min)).magnitude * 0.5f + 1f;
        }

        var candidates = new List<Vector2>();
        for (float r = start; r <= start + RingRange; r += RingStep)
        {
            float offset = Random.Range(0f, 360f);
            for (int i = 0; i < RingSamples; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, offset + i * (360f / RingSamples)) * Vector2.right;
                Vector2 c = origin + dir * r;
                if (IsOffScreen(cam, c) && IsValidSpawn(c)) candidates.Add(c);
            }
            if (candidates.Count > 0)
            {
                position = candidates[Random.Range(0, candidates.Count)];
                return true;
            }
        }
        return false;
    }

    private static bool IsOffScreen(Camera cam, Vector2 pos)
    {
        if (cam == null) return true;
        Vector3 vp = cam.WorldToViewportPoint(pos);
        return vp.x < -0.02f || vp.x > 1.02f || vp.y < -0.02f || vp.y > 1.02f;
    }

    // WaveSystem 생성 조건과 같음: 맵 안, 생성 금지 구역 아님, 벽 아님, 플레이어까지 걸어갈 수 있음
    private bool IsValidSpawn(Vector2 pos)
    {
        CityMap map = CityMap.Instance;
        if (map != null)
        {
            Rect inner = map.Bounds;
            inner.xMin += 1f; inner.yMin += 1f; inner.xMax -= 1f; inner.yMax -= 1f;
            if (!inner.Contains(pos)) return false;
        }
        if (BuildingLayout.IsInsideAnyWallEnclosedSpace(pos)) return false;
        if (wallMask < 0) wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        if (wallMask != 0 && Physics2D.OverlapCircle(pos, 0.4f, wallMask) != null) return false;
        return EnemyNavigator.CanReach(pos, player.position);
    }
}
