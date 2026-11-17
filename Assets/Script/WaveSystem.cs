using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// 생성 위치
public enum WaveSpawnArea
{
    [InspectorName("화면 바로 바깥")] ScreenEdge,
    [InspectorName("스폰 포인트 (플레이어에게서 먼 곳)")] SpawnPoints,
    [InspectorName("플레이어 주변 먼 거리 랜덤")] FarFromPlayer,
}

[System.Serializable]
public class Monster
{
    public GameObject enemyPrefab;
    [Tooltip("이 웨이브에서 나오는 총 마리 수")]
    [Min(0)] public int EnemyCount = 5;
    [Tooltip("웨이브 시작 후 몇 초에 첫 생성")]
    [Min(0f)] public float startTime = 0f;
    [Tooltip("총 마리 수를 몇 초에 걸쳐 나눠 생성할지 (0 = 한 번에 전부)")]
    [Min(0f)] public float spawnDuration = 60f;
    [Tooltip("한 번에 몇 마리씩 무리지어 생성할지")]
    [Min(1)] public int groupSize = 1;
    public WaveSpawnArea spawnArea = WaveSpawnArea.ScreenEdge;
}

[System.Serializable]
public class Wave
{
    public string name = "Wave";
    public Monster[] monster;
    [Tooltip("이 웨이브의 최대 진행 시간(초). 시간이 지나면 남은 적이 있어도 다음 웨이브 시작. 0 = 다 잡을 때까지")]
    [Min(0f)] public float maxDuration = 240f;
    [Tooltip("웨이브가 끝난 뒤 다음 웨이브까지 쉬는 시간(초)")]
    [Min(0f)] public float waveDelay = 20f;
    [Tooltip("이 웨이브 적들의 체력 배율")]
    [Min(0.1f)] public float healthMultiplier = 1f;
    [Tooltip("이 웨이브 적들의 이동 속도 배율")]
    [Min(0.1f)] public float speedMultiplier = 1f;
    public WaveStartAnnouncement announcement = new WaveStartAnnouncement();
}

// 웨이브 매니저
//   waves 배열에서 웨이브마다 몬스터 종류 / 총 마리 수 / 등장 시점 / 나눠 나오는 시간 / 무리 크기 / 생성 위치를 설정
//   - 웨이브 종료: 예정된 적이 전부 나오고 다 잡으면 끝. maxDuration이 지나면 남은 적이 있어도 다음 웨이브
//   - 마지막 웨이브의 최종 보스(마왕)를 잡으면 게임 클리어
public class WaveSystem : MonoBehaviour
{
    public Wave[] waves;
    public Transform[] waypoints;

    [Header("생성 위치")]
    [Tooltip("SpawnPoints 모드에서 쓰는 지점들 (비우면 화면 바깥 생성)")]
    public Transform[] spawnPoints;
    [Tooltip("SpawnPoints 모드: 플레이어에게서 최소 이 거리 이상 떨어진 지점만 사용")]
    [Min(0f)] public float spawnPointMinDistance = 20f;
    [Tooltip("FarFromPlayer 모드: 플레이어로부터의 거리 범위")]
    public Vector2 farSpawnDistance = new Vector2(18f, 30f);

    [Header("충돌")]
    [Tooltip("체크하면 적 몸이 플레이어를 막음 (많이 몰리면 갇혀서 빠져나올 수 없음). 해제하면 적 사이를 뚫고 지나갈 수 있고 닿으면 공격만 받음")]
    public bool enemiesBlockPlayer = false;
    [Tooltip("체크하면 적끼리 겹치지 않고 서로 밀어냄 → 좁은 골목/문에서 한 줄로 늘어섬")]
    public bool enemySeparation = true;
    [Tooltip("적끼리 밀어내는 세기 (유닛/초)")]
    [Min(0f)] public float separationStrength = 4f;

    [Header("제한")]
    [Tooltip("동시에 살아 있는 적 최대 수 (넘으면 생성을 잠시 멈춤). 보스는 예외")]
    [Min(1)] public int maxAliveEnemies = 60;
    [Tooltip("게임 시작 후 첫 웨이브까지 대기 시간(초)")]
    [Min(0f)] public float firstWaveDelay = 5f;
    [Tooltip("보스 없는 웨이브가 끝날 때 남은 적을 1초간 사라지게 함 (Wave 브랜치 기능). 끄면 남은 적이 다음 웨이브로 이어짐")]
    public bool clearEnemiesOnWaveEnd = true;

    [Header("Final boss presentation")]
    public bool showFinalBossHealthBar = true;
    public bool showGameClearScreen = true;

    public RandomMapGenerator mapGenerator;
    public BaseHealth baseHealth;
    public Transform playerTarget;

    public bool IsCleared { get; private set; }
    public int CurrentWave => w + 1;                 // 1부터
    public int TotalWaves => waves != null ? waves.Length : 0;
    public float WaveElapsed => Time.time - waveStartTime;
    public int AliveCount { get { livingEnemies.RemoveAll(e => e == null); return livingEnemies.Count; } }
    public bool InBreak { get; private set; }

    // ===== UI용 진행 상황 =====
    public enum WavePhase { NotStarted, Prepare, Announcing, Wave, Break, Cleared }
    public WavePhase Phase { get; private set; } = WavePhase.NotStarted;
    public bool IsWaveActive => isActiveAndEnabled && Phase == WavePhase.Wave && !IsCleared && !IsGameOver;
    public bool FinalBossSpawned { get; private set; }
    private float phaseEndTime;

    public Wave CurrentWaveData => waves != null && w >= 0 && w < waves.Length ? waves[w] : null;
    public Wave NextWaveData => waves != null && w + 1 < waves.Length ? waves[w + 1] : null;

    // 현재 단계(준비 / 쉬는 시간 / 웨이브 제한 시간)의 남은 시간. 제한이 없으면 -1
    public float PhaseRemaining
    {
        get
        {
            if (Phase == WavePhase.Wave)
            {
                Wave cur = CurrentWaveData;
                if (cur == null) return -1f;
                if (w == waves.Length - 1) return -1f;                 // 마지막 웨이브는 마왕을 잡을 때까지
                return cur.maxDuration > 0f ? Mathf.Max(0f, waveStartTime + cur.maxDuration - Time.time) : -1f;
            }
            if (Phase == WavePhase.Prepare || Phase == WavePhase.Break) return Mathf.Max(0f, phaseEndTime - Time.time);
            return -1f;
        }
    }

    // 마지막 웨이브에서 최종 보스가 나오는 시각(웨이브 시작 후 초). 없으면 0
    public float FinalBossStartTime
    {
        get
        {
            if (waves == null || waves.Length == 0) return 0f;
            Wave last = waves[waves.Length - 1];
            if (last.monster != null)
                foreach (Monster m in last.monster)
                {
                    if (m == null || m.enemyPrefab == null || m.EnemyCount <= 0) continue;
                    Enemy e = m.enemyPrefab.GetComponent<Enemy>();
                    if (e != null && e.IsFinalBoss) return m.startTime;
                }
            return 0f;
        }
    }

    // 웨이브 i가 타임라인에서 차지하는 최대 시간 (제한 시간 + 쉬는 시간). 마지막 웨이브는 마왕 등장까지
    public float PlannedWaveLength(int i)
    {
        if (waves == null || i < 0 || i >= waves.Length) return 0f;
        if (i == waves.Length - 1) return FinalBossStartTime;
        return waves[i].maxDuration + waves[i].waveDelay;
    }

    // 마왕 등장까지 남은 시간 (최대 기준. 웨이브를 빨리 정리하면 앞당겨짐). 이미 나왔거나 알 수 없으면 -1
    public float FinalBossCountdown
    {
        get
        {
            if (waves == null || waves.Length == 0 || FinalBossSpawned || IsCleared) return -1f;
            int last = waves.Length - 1;
            float t;
            switch (Phase)
            {
                case WavePhase.NotStarted:
                    t = firstWaveDelay + SumPlanned(0, last); break;
                case WavePhase.Prepare:
                    t = PhaseRemaining + SumPlanned(0, last); break;
                case WavePhase.Announcing:
                    t = SumPlanned(w, last); break;
                case WavePhase.Wave:
                    if (w == last) t = FinalBossStartTime - WaveElapsed;
                    else t = PhaseRemaining + waves[w].waveDelay + SumPlanned(w + 1, last);
                    break;
                case WavePhase.Break:
                    t = PhaseRemaining + SumPlanned(w + 1, last); break;
                default: return -1f;
            }
            return Mathf.Max(0f, t);
        }
    }

    // 웨이브 [from, lastIndex] 의 계획 시간 합 (마지막 웨이브는 마왕 등장 시각까지)
    private float SumPlanned(int from, int lastIndex)
    {
        float s = 0f;
        for (int i = Mathf.Max(0, from); i <= lastIndex; i++) s += PlannedWaveLength(i);
        return s;
    }

    // 전체 타임라인(준비 시간 ~ 마왕 등장)에서 지금까지 진행된 비율 0~1
    public float TimelineProgress
    {
        get
        {
            if (waves == null || waves.Length == 0) return 0f;
            float total = firstWaveDelay + SumPlanned(0, waves.Length - 1);
            if (FinalBossSpawned || IsCleared || total <= 0f) return 1f;
            float left = FinalBossCountdown;
            return left < 0f ? 1f : Mathf.Clamp01(1f - left / total);
        }
    }

    private readonly List<Enemy> livingEnemies = new List<Enemy>();
    private int w = 0;
    private float waveStartTime;
    private FinalBossPresentation bossPresentation;
    private BossEntranceSequence entranceSequence;

    private void OnDisable()
    {
        if (entranceSequence != null) entranceSequence.Cancel();
        StopAllCoroutines();
    }

    void Start()
    {
        ApplyEnemyCollision();
        StartCoroutine(WaveRoutine());
    }

    public void ApplyEnemyCollision()
    {
        int player = LayerMask.NameToLayer(CityMap.PlayerLayer);
        int enemy = LayerMask.NameToLayer(CityMap.EnemyLayer);
        if (player >= 0 && enemy >= 0) Physics2D.IgnoreLayerCollision(player, enemy, !enemiesBlockPlayer);
        Enemy.SeparationEnabled = enemySeparation;
        Enemy.SeparationStrength = separationStrength;
    }

    // 플레이어 추적 모드(playerTarget 지정)면 경로용 맵 생성기를 기다리지 않음
    private bool MapReady =>
        playerTarget != null ||
        (mapGenerator != null && mapGenerator.isGenerated && !mapGenerator.isGenerating &&
         mapGenerator.enemyPath != null && mapGenerator.enemyPath.Count > 0);

    private struct SpawnEvent
    {
        public float time;
        public int monster;
        public int count;
        public bool boss;
    }

    IEnumerator WaveRoutine()
    {
        if (waves == null || waves.Length == 0) yield break;
        while (!MapReady) yield return null;
        Phase = WavePhase.Prepare;
        phaseEndTime = Time.time + firstWaveDelay;
        if (firstWaveDelay > 0f) yield return new WaitForSeconds(firstWaveDelay);

        for (w = 0; w < waves.Length; w++)
        {
            Wave wave = waves[w];
            InBreak = false;
            Phase = WavePhase.Announcing;
            if (wave.announcement != null) yield return wave.announcement.Show(w + 1);

            Phase = WavePhase.Wave;
            waveStartTime = Time.time;
            List<SpawnEvent> events = BuildSchedule(wave);
            int next = 0;
            bool lastWave = w == waves.Length - 1;

            while (true)
            {
                float t = Time.time - waveStartTime;
                // 예정 시각이 된 생성 처리
                while (next < events.Count && events[next].time <= t)
                {
                    SpawnEvent ev = events[next];
                    if (!ev.boss && AliveCount >= maxAliveEnemies) break; // 너무 많으면 잠시 보류
                    next++;
                    if (ev.boss) yield return SpawnBoss(wave, ev.monster);
                    else SpawnGroup(wave, ev.monster, ev.count);
                }

                bool allSpawned = next >= events.Count;
                if (allSpawned && AliveCount == 0) break;
                if (!lastWave && wave.maxDuration > 0f && t >= wave.maxDuration) break;
                if (IsCleared) yield break;
                yield return null;
            }

            if (w >= waves.Length - 1) break;
            if (clearEnemiesOnWaveEnd && !HasBoss(wave)) ClearLivingEnemies();
            InBreak = true;
            Phase = WavePhase.Break;
            phaseEndTime = Time.time + wave.waveDelay;
            if (wave.waveDelay > 0f) yield return new WaitForSeconds(wave.waveDelay);
        }
        if (!IsCleared) Phase = WavePhase.NotStarted;
    }

    // 웨이브에 중간 보스 / 최종 보스가 포함돼 있는지
    private static bool HasBoss(Wave wave)
    {
        if (wave.monster == null) return false;
        foreach (Monster m in wave.monster)
        {
            if (m == null || m.enemyPrefab == null || m.EnemyCount <= 0) continue;
            Enemy e = m.enemyPrefab.GetComponent<Enemy>();
            if (e != null && (e.IsMidBoss || e.IsFinalBoss)) return true;
        }
        return false;
    }

    // 살아 있는 적을 사라지게 함 (체력 소진 후 1초 페이드아웃)
    private void ClearLivingEnemies()
    {
        livingEnemies.RemoveAll(e => e == null);
        foreach (Enemy enemy in livingEnemies.ToArray())
            if (enemy != null) enemy.ClearAtWaveEnd();
        livingEnemies.Clear();
    }

    // 몬스터별 (startTime, spawnDuration, groupSize)로 생성 일정을 만듦
    private List<SpawnEvent> BuildSchedule(Wave wave)
    {
        var list = new List<SpawnEvent>();
        if (wave.monster == null) return list;
        for (int i = 0; i < wave.monster.Length; i++)
        {
            Monster m = wave.monster[i];
            if (m == null || m.enemyPrefab == null || m.EnemyCount <= 0) continue;
            Enemy profile = m.enemyPrefab.GetComponent<Enemy>();
            bool boss = profile != null && (profile.IsMidBoss || profile.IsFinalBoss);
            if (boss)
            {
                for (int n = 0; n < m.EnemyCount; n++)
                    list.Add(new SpawnEvent { time = m.startTime + n * Mathf.Max(0f, m.spawnDuration) / Mathf.Max(1, m.EnemyCount), monster = i, count = 1, boss = true });
                continue;
            }
            int group = Mathf.Max(1, m.groupSize);
            int groups = Mathf.CeilToInt(m.EnemyCount / (float)group);
            int remaining = m.EnemyCount;
            for (int g = 0; g < groups; g++)
            {
                float time = groups <= 1 || m.spawnDuration <= 0f ? m.startTime : m.startTime + m.spawnDuration * g / (groups - 1);
                int c = Mathf.Min(group, remaining);
                remaining -= c;
                list.Add(new SpawnEvent { time = time, monster = i, count = c });
            }
        }
        list.Sort((a, b) => a.time.CompareTo(b.time));
        return list;
    }

    private void SpawnGroup(Wave wave, int index, int count)
    {
        Monster m = wave.monster[index];
        Vector3 center = GetSpawnPosition(m.spawnArea);
        for (int n = 0; n < count; n++)
        {
            Vector3 pos = center;
            if (n > 0)
            {
                Vector3 offset = (Vector3)(Random.insideUnitCircle * 1.2f);
                if (IsWalkable(center + offset)) pos = center + offset;
            }
            SpawnEnemy(wave, m, pos);
        }
    }

    private IEnumerator SpawnBoss(Wave wave, int index)
    {
        while (!MapReady) yield return null;
        Monster m = wave.monster[index];
        Enemy boss = SpawnEnemy(wave, m, GetSpawnPosition(m.spawnArea));
        MidBossEffects effects = boss != null ? boss.GetComponent<MidBossEffects>() : null;
        if (boss == null || effects == null || !effects.showEntrance) yield break;
        if (entranceSequence == null) entranceSequence = gameObject.AddComponent<BossEntranceSequence>();
        if (entranceSequence.Prepare()) yield return entranceSequence.Play(boss, effects);
    }

    Enemy SpawnEnemy(Wave wave, Monster m, Vector3 spawnPosition)
    {
        GameObject go = Instantiate(m.enemyPrefab, spawnPosition, Quaternion.identity);
        Enemy enemy = go.GetComponent<Enemy>();
        if (enemy == null)
        {
            Debug.LogError("몬스터 Prefab에 Enemy 스크립트가 없습니다.");
            Destroy(go);
            return null;
        }

        if (!Mathf.Approximately(wave.healthMultiplier, 1f))
        {
            enemy.maxHealth *= wave.healthMultiplier;
            enemy.health = Mathf.Max(1f, enemy.health * wave.healthMultiplier);
        }
        if (!Mathf.Approximately(wave.speedMultiplier, 1f)) enemy.moveSpeed *= wave.speedMultiplier;

        RegisterEnemy(enemy);
        enemy.SetChaseTarget(playerTarget);
        return enemy;
    }

    // ===================== 생성 위치 =====================
    private Vector3 GetSpawnPosition(WaveSpawnArea area)
    {
        if (area == WaveSpawnArea.SpawnPoints && TryPickSpawnPoint(out Vector3 p)) return p;
        if (area == WaveSpawnArea.FarFromPlayer && TryPickFar(out Vector3 f)) return f;
        return GetScreenEdgePosition();
    }

    private bool TryPickSpawnPoint(out Vector3 pos)
    {
        pos = default;
        if (spawnPoints == null || spawnPoints.Length == 0) return false;
        var candidates = new List<Vector3>();
        Vector3 player = playerTarget != null ? playerTarget.position : Vector3.zero;
        foreach (Transform t in spawnPoints)
            if (t != null && Vector2.Distance(t.position, player) >= spawnPointMinDistance && IsValidSpawn(t.position))
                candidates.Add(t.position);
        if (candidates.Count == 0) return false;
        pos = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    private bool TryPickFar(out Vector3 pos)
    {
        pos = default;
        Vector3 player = playerTarget != null ? playerTarget.position : Vector3.zero;
        for (int i = 0; i < 30; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 c = player + (Vector3)(dir * Random.Range(farSpawnDistance.x, farSpawnDistance.y));
            if (IsValidSpawn(c)) { pos = c; return true; }
        }
        return false;
    }

    private Vector3 GetScreenEdgePosition()
    {
        Camera cam = Camera.main;
        if (cam == null) return playerTarget != null ? playerTarget.position + Vector3.right * 15f : Vector3.zero;
        float depth = Mathf.Abs(cam.transform.position.z);
        Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
        float margin = 1f;

        // 화면 바로 바깥에서 생성하되, 맵 밖 / 벽 속 / 플레이어에게 갈 수 없는 곳은 다시 뽑음
        // (맵 가장자리에서 맵 밖에 생성되면 경계벽에 막혀 플레이어를 영영 못 쫓아옴)
        CityMap map = CityMap.Instance;
        Vector3 candidate = Vector3.zero;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            switch (Random.Range(0, 4))
            {
                case 0: candidate = new Vector3(min.x - margin, Random.Range(min.y, max.y), 0f); break;
                case 1: candidate = new Vector3(max.x + margin, Random.Range(min.y, max.y), 0f); break;
                case 2: candidate = new Vector3(Random.Range(min.x, max.x), min.y - margin, 0f); break;
                default: candidate = new Vector3(Random.Range(min.x, max.x), max.y + margin, 0f); break;
            }
            if (map == null) return candidate;
            if (IsValidSpawn(candidate)) return candidate;
        }
        // 화면 바깥 자리가 전부 막혔으면 맵 안쪽의 가장 가까운 걸을 수 있는 칸
        return EnemyNavigator.NearestWalkable(candidate);
    }

    private bool IsWalkable(Vector3 pos)
    {
        CityMap map = CityMap.Instance;
        if (map != null && !map.Contains(pos)) return false;
        int wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        return Physics2D.OverlapCircle(pos, 0.4f, wallMask) == null;
    }

    private bool IsValidSpawn(Vector3 pos)
    {
        CityMap map = CityMap.Instance;
        if (map == null) return true;
        Rect inner = map.Bounds;
        inner.xMin += 1f; inner.yMin += 1f; inner.xMax -= 1f; inner.yMax -= 1f;
        if (!inner.Contains(pos)) return false;
        if (!IsWalkable(pos)) return false;
        return playerTarget == null || EnemyNavigator.CanReach(pos, playerTarget.position);
    }

    // ===================== 등록 / 클리어 =====================
    // Includes summoned enemies so a wave cannot finish while summons are still alive.
    public void RegisterEnemy(Enemy enemy)
    {
        if (enemy == null || livingEnemies.Contains(enemy)) return;
        livingEnemies.Add(enemy);
        enemy.SetWaveSystem(this);
        if (enemy.IsFinalBoss) FinalBossSpawned = true;
        if (enemy.IsFinalBoss && showFinalBossHealthBar)
        {
            if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
            bossPresentation.ShowBoss(enemy);
        }
    }

    public void NotifyEnemyDefeated(Enemy enemy)
    {
        // Only a defeated final boss counts: scene unloads and despawns do not trigger victory.
        // 플레이어 추적 모드에서는 기지(baseHealth)가 없을 수 있으므로 없으면 기지 체크를 건너뜀
        if (IsCleared || enemy == null || !enemy.IsFinalBoss || enemy.health > 0) return;
        if (baseHealth != null && baseHealth.currentHealth <= 0f) return;
        CompleteGame();
    }

    // 플레이어가 쓰러지면 전투를 멈추고 게임 오버 화면을 표시함. (PlayerHealth에서 호출)
    public bool IsGameOver { get; private set; }
    public void GameOver()
    {
        if (IsCleared || IsGameOver) return;
        IsGameOver = true;
        StopGame();
        if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
        bossPresentation.ShowGameOver();
    }

    private void CompleteGame()
    {
        if (IsCleared || IsGameOver) return;
        if (baseHealth != null && baseHealth.currentHealth <= 0f) return;
        IsCleared = true;
        Phase = WavePhase.Cleared;
        StopGame();
        if (!showGameClearScreen) return;
        if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
        bossPresentation.ShowVictory();
    }

    // 웨이브·몹·타워 동작을 멈춤.
    private void StopGame()
    {
        StopAllCoroutines();
        if (baseHealth != null) baseHealth.EndCombat();
        foreach (Enemy living in livingEnemies)
            if (living != null) living.StopCombat();
        foreach (Tower tower in FindObjectsByType<Tower>(FindObjectsSortMode.None)) tower.StopForVictory();
    }
}
