using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class Monster
{
    public GameObject enemyPrefab;
    [InspectorName("이 웨이브에서 생성")]
    public bool enabled = true;
    [InspectorName("생성 가중치"), Min(0f)]
    public float spawnWeight = 1f;
}

[System.Serializable]
public class Wave
{
    public string name = "wave1";
    public Monster[] monster;
    [InspectorName("일반 적 생성 주기(초)"), Min(0.1f)] public float spawnInterval = 1f;
    [Tooltip("보스가 없는 웨이브의 진행 시간입니다. 보스 웨이브에서는 보스의 등장 시각입니다.")]
    [Min(0f)] public float maxDuration = 240f;
    [Tooltip("웨이브가 끝난 뒤 다음 웨이브까지 쉬는 시간(초)")]
    [Min(0f)] public float waveDelay = 20f;
    public WaveStartAnnouncement announcement = new WaveStartAnnouncement();
    [InspectorName("보스 처치 보상 프리팹")] public GameObject bossDropPrefab;
    [HideInInspector] [Min(0.1f)] public float healthMultiplier = 1f;
    [HideInInspector] [Min(0.1f)] public float speedMultiplier = 1f;
}

// 웨이브 매니저
//   waves 배열에서 웨이브별 적 종류, 생성 주기, 진행 시간, 휴식 시간을 설정
//   - 보스 웨이브는 보스 등장 후 보스가 처치되면 다음 단계로 진행
//   - 마지막 웨이브의 최종 보스(마왕)를 잡으면 게임 클리어
public class WaveSystem : MonoBehaviour
{
    public Wave[] waves;
    [Header("기존 웨이브 자동 실행 여부")]
    public bool useLegacyWaveSystem = false;
    [Tooltip("게임 시작 후 첫 웨이브까지 대기 시간(초)")]
    [Min(0f)] public float firstWaveDelay = 30f;
    public Transform playerTarget;
    [SerializeField, Min(1)] private int maxLivingEnemies = 50;
    [SerializeField, Range(10f, 180f)] private float spawnAngle = 90f;
    public bool CanSpawnRegular
    {
        get
        {
            int count = 0;
            foreach (Enemy enemy in livingEnemies)
                if (enemy != null && enemy.health > 0 && ++count >= maxLivingEnemies) return false;
            return true;
        }
    }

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
    private bool finalBossSpawnRequested;
    private Coroutine waveRoutine;
    public bool BossSpawnedThisWave { get; private set; }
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
                if (BossSpawnedThisWave) return -1f;
                return cur.maxDuration > 0f ? Mathf.Max(0f, waveStartTime + cur.maxDuration - Time.time) : -1f;
            }
            if (Phase == WavePhase.Prepare || Phase == WavePhase.Break) return Mathf.Max(0f, phaseEndTime - Time.time);
            return -1f;
        }
    }

    // 마지막 웨이브에서 최종 보스가 나오는 시각은 웨이브 진행 시간이 끝나는 시점임.
    public float FinalBossStartTime
    {
        get
        {
            if (waves == null || waves.Length == 0) return 0f;
            Wave last = waves[waves.Length - 1];
            if (last.monster != null)
                foreach (Monster m in last.monster)
                {
                    if (m == null || !m.enabled || m.enemyPrefab == null) continue;
                    Enemy e = m.enemyPrefab.GetComponent<Enemy>();
                    if (e != null && e.IsFinalBoss) return last.maxDuration;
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
            if (IsCleared || total <= 0f) return 1f;
            if (FinalBossSpawned) return 0.98f;
            float elapsed = 0f;
            if (Phase == WavePhase.Prepare)
                elapsed = firstWaveDelay - PhaseRemaining;
            else if (Phase == WavePhase.Announcing || Phase == WavePhase.Wave || Phase == WavePhase.Break)
            {
                elapsed = firstWaveDelay + SumPlanned(0, w - 1);
                if (Phase == WavePhase.Wave)
                    elapsed += Mathf.Min(WaveElapsed, PlannedWaveLength(w));
                else if (Phase == WavePhase.Break)
                    elapsed += Mathf.Max(0f, waves[w].maxDuration + waves[w].waveDelay - PhaseRemaining);
            }
            return Mathf.Clamp01(elapsed / total);
        }
    }

    private readonly List<Enemy> livingEnemies = new List<Enemy>();
    private int w = 0;
    private float waveStartTime;
    private BossEntranceSequence entranceSequence;
    private bool midBossDefeated;
    private Vector3 defeatedBossPosition;

    private void OnDisable()
    {
        if (entranceSequence != null) entranceSequence.Cancel();
        StopAllCoroutines();
    }


    void Start()
    {
        if (playerTarget == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                playerTarget = player.transform;
        }

        int playerLayer =
            LayerMask.NameToLayer(CityMap.PlayerLayer);

        int enemy =
            LayerMask.NameToLayer(CityMap.EnemyLayer);

        if (playerLayer >= 0 && enemy >= 0)
        {
            Physics2D.IgnoreLayerCollision(
                playerLayer, enemy, true);
        }

        Enemy.SeparationEnabled = true;

        // 기존 웨이브는 설정된 경우에만 실행
        if (useLegacyWaveSystem &&
            !finalBossSpawnRequested &&
            !FinalBossSpawned)
        {
            waveRoutine =
                StartCoroutine(WaveRoutine());
        }
    }


    private bool MapReady => playerTarget != null;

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
            if (wave.announcement == null) wave.announcement = new WaveStartAnnouncement();
            yield return wave.announcement.Show(w + 1);
            Phase = WavePhase.Wave;
            waveStartTime = Time.time;
            List<SpawnEvent> events = BuildSchedule(wave);
            int next = 0;
            bool lastWave = w == waves.Length - 1;
            bool hasBoss = HasBoss(wave);
            float nextRegularSpawn = 0f;
            midBossDefeated = false;
            BossSpawnedThisWave = false;

            while (true)
            {
                float t = Time.time - waveStartTime;
                float bossTime = GetBossStartTime(wave);
                if (!midBossDefeated && (hasBoss || t < wave.maxDuration) && t >= nextRegularSpawn)
                {
                    SpawnWeightedRegular(wave);
                    nextRegularSpawn += Mathf.Max(0.1f, wave.spawnInterval);
                }
                // 예정 시각이 된 생성 처리
                while (next < events.Count && events[next].time <= t)
                {
                    SpawnEvent ev = events[next];
                    next++;
                    if (ev.boss)
                    {
                        yield return SpawnBoss(wave, ev.monster);
                        nextRegularSpawn = Time.time - waveStartTime + Mathf.Max(0.1f, wave.spawnInterval);
                    }
                    else SpawnGroup(wave, ev.monster, ev.count);
                }

                if (midBossDefeated) break;

                bool allSpawned = next >= events.Count;
                if (!hasBoss && !lastWave && wave.maxDuration > 0f && t >= wave.maxDuration) break;
                if (hasBoss && allSpawned && AliveCount == 0 && t >= bossTime) break;
                if (IsCleared) yield break;
                yield return null;
            }

            if (w >= waves.Length - 1) break;
            if (!hasBoss) ClearLivingEnemies();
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
            if (m == null || !m.enabled || m.enemyPrefab == null) continue;
            Enemy e = m.enemyPrefab.GetComponent<Enemy>();
            if (e != null && (e.IsMidBoss || e.IsFinalBoss)) return true;
        }
        return false;
    }

    private static float GetBossStartTime(Wave wave)
    {
        return HasBoss(wave) ? wave.maxDuration : float.PositiveInfinity;
    }

    // 살아 있는 적을 사라지게 함 (체력 소진 후 1초 페이드아웃)
    private void ClearLivingEnemies()
    {
        livingEnemies.RemoveAll(e => e == null);
        foreach (Enemy enemy in livingEnemies.ToArray())
            if (enemy != null) enemy.ClearAtWaveEnd();
        livingEnemies.Clear();
    }

    // 체크된 보스만 지정된 시각에 생성함.
    private List<SpawnEvent> BuildSchedule(Wave wave)
    {
        var list = new List<SpawnEvent>();
        if (wave.monster == null) return list;
        for (int i = 0; i < wave.monster.Length; i++)
        {
            Monster m = wave.monster[i];
            if (m == null || !m.enabled || m.enemyPrefab == null) continue;
            Enemy profile = m.enemyPrefab.GetComponent<Enemy>();
            bool boss = profile != null && (profile.IsMidBoss || profile.IsFinalBoss);
            if (boss)
            {
                list.Add(new SpawnEvent { time = wave.maxDuration, monster = i, count = 1, boss = true });
                continue;
            }
        }
        list.Sort((a, b) => a.time.CompareTo(b.time));
        return list;
    }

    private void SpawnWeightedRegular(Wave wave)
    {
        if (wave.monster == null || !CanSpawnRegular) return;
        float total = 0f;
        foreach (Monster m in wave.monster)
        {
            Enemy profile = m != null && m.enemyPrefab != null ? m.enemyPrefab.GetComponent<Enemy>() : null;
            if (m != null && m.enabled && m.spawnWeight > 0f && profile != null && !profile.IsMidBoss && !profile.IsFinalBoss)
                total += m.spawnWeight;
        }
        if (total <= 0f) return;
        float roll = Random.value * total;
        for (int i = 0; i < wave.monster.Length; i++)
        {
            Monster m = wave.monster[i];
            Enemy profile = m != null && m.enemyPrefab != null ? m.enemyPrefab.GetComponent<Enemy>() : null;
            if (m == null || !m.enabled || m.spawnWeight <= 0f || profile == null || profile.IsMidBoss || profile.IsFinalBoss) continue;
            roll -= m.spawnWeight;
            if (roll <= 0f) { SpawnGroup(wave, i, 1); return; }
        }
    }

    private void SpawnGroup(Wave wave, int index, int count)
    {
        Monster m = wave.monster[index];
        if (!TryGetForwardSpawnPosition(out Vector3 center)) return;
        for (int n = 0; n < count; n++)
        {
            if (!CanSpawnRegular) break;
            Vector3 pos = center;
            if (n > 0)
            {
                Vector3 offset = (Vector3)(Random.insideUnitCircle * 1.2f);
                Vector3 candidate = center + offset;
                Vector2 facing = playerTarget.GetComponent<PlayerMovement>().FacingDirection;
                Vector2 direction = (Vector2)(candidate - playerTarget.position);
                if (Vector2.Angle(facing, direction) <= spawnAngle * 0.5f && IsValidSpawn(candidate)) pos = candidate;
            }
            SpawnEnemy(wave, m, pos);
        }
    }

    // 소환 적 등 다른 생성 경로도 CityMap의 건물 차단 구역을 피하도록 위치를 보정함.
    public Vector3 GetSafeSpawnPosition(Vector3 preferred)
    {
        CityMap map = CityMap.Instance;
        if (map == null || IsValidSpawn(preferred)) return preferred;
        return FindFallbackSpawn(preferred);
    }

    private IEnumerator SpawnBoss(Wave wave, int index)
    {
        while (!MapReady) yield return null;
        Monster m = wave.monster[index];
        Enemy profile = m.enemyPrefab != null ? m.enemyPrefab.GetComponent<Enemy>() : null;
        if (profile != null && profile.IsFinalBoss && FinalBossSpawned) yield break;
        if (profile != null && profile.IsFinalBoss && !finalBossSpawnRequested &&
            SurvivalTimeManager.Instance != null && SurvivalTimeManager.Instance.IsFinalBossPreparing) yield break;
        Vector3 spawnPosition = m.enemyPrefab.TryGetComponent<DemonKingBoss>(out _)
            ? GetMapCenterSpawnPosition()
            : GetScreenEdgePosition();
        Enemy boss = SpawnEnemy(wave, m, spawnPosition);
        if (boss is DemonKingBoss demonKing)
        {
            if (entranceSequence == null) entranceSequence = gameObject.AddComponent<BossEntranceSequence>();
            yield return entranceSequence.Play(demonKing);
            yield break;
        }
        MidBossEffects effects = boss != null ? boss.GetComponent<MidBossEffects>() : null;
        if (boss == null || effects == null || !effects.showEntrance) yield break;
        if (entranceSequence == null) entranceSequence = gameObject.AddComponent<BossEntranceSequence>();
        yield return entranceSequence.Play(boss, effects);
    }

    // 구역 점거 등 외부 조건에서 기존 마왕 등장 연출과 처치 처리를 재사용한다.

    public bool RequestFinalBossSpawn()
    {
        if (FinalBossSpawned ||
            finalBossSpawnRequested ||
            IsGameOver ||
            IsCleared)
            return false;

        // 비활성화 상태에서 호출될 경우 대비
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning(
                "WaveSystem이 비활성화 상태입니다.");
            return false;
        }

        // Start 실행 이전에 호출될 경우 대비
        if (playerTarget == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                playerTarget = player.transform;
        }

        if (playerTarget == null)
        {
            Debug.LogError("플레이어를 찾을 수 없습니다.");
            return false;
        }

        if (waves == null || waves.Length == 0)
        {
            Debug.LogError("Waves 배열이 비어 있습니다.");
            return false;
        }

        for (int i = waves.Length - 1; i >= 0; i--)
        {
            Wave wave = waves[i];

            if (wave == null || wave.monster == null)
                continue;

            for (int j = 0; j < wave.monster.Length; j++)
            {
                Monster monster = wave.monster[j];

                if (monster == null ||
                    monster.enemyPrefab == null)
                    continue;

                Enemy enemy =
                    monster.enemyPrefab.GetComponent<Enemy>();

                if (enemy == null || !enemy.IsFinalBoss)
                    continue;

                finalBossSpawnRequested = true;

                if (waveRoutine != null)
                {
                    StopCoroutine(waveRoutine);
                    waveRoutine = null;
                }

                w = i;

                InBreak = false;
                Phase = WavePhase.Wave;
                waveStartTime = Time.time;

                Debug.Log("기존 마왕 소환 및 등장 연출 시작");

                StartCoroutine(SpawnBoss(wave, j));

                return true;
            }
        }

        Debug.LogError(
            "Waves 배열에서 최종 보스 프리팹을 찾지 못했습니다.");

        return false;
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

        enemy.QuestSourcePrefab = m.enemyPrefab;

        if (!Mathf.Approximately(wave.healthMultiplier, 1f))
        {
            enemy.maxHealth *= wave.healthMultiplier;
            enemy.health = Mathf.Max(1f, enemy.health * wave.healthMultiplier);
        }
        if (!Mathf.Approximately(wave.speedMultiplier, 1f)) enemy.moveSpeed *= wave.speedMultiplier;

        RegisterEnemy(enemy);
        enemy.SetChaseTarget(playerTarget);
        if (enemy is DemonKingBoss demonKing) demonKing.SetBossTarget(playerTarget);
        return enemy;
    }

    // 바라보는 방향을 중심으로 화면 바깥의 생성 위치를 찾는다.
    private bool TryGetForwardSpawnPosition(out Vector3 position)
    {
        position = Vector3.zero;
        Vector2 origin = playerTarget.position;
        Vector2 facing = playerTarget.GetComponent<PlayerMovement>().FacingDirection;
        Camera cam = Camera.main;
        if (cam == null) return false;
        float depth = Mathf.Abs(cam.transform.position.z - playerTarget.position.z);
        Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
        min -= Vector3.one;
        max += Vector3.one;
        for (int attempt = 0; attempt < 32; attempt++)
        {
            float angle = Random.Range(-spawnAngle * 0.5f, spawnAngle * 0.5f);
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * facing;
            float tx = direction.x > 0.0001f ? (max.x - origin.x) / direction.x :
                       direction.x < -0.0001f ? (min.x - origin.x) / direction.x : float.PositiveInfinity;
            float ty = direction.y > 0.0001f ? (max.y - origin.y) / direction.y :
                       direction.y < -0.0001f ? (min.y - origin.y) / direction.y : float.PositiveInfinity;
            float distance = Mathf.Min(tx > 0f ? tx : float.PositiveInfinity, ty > 0f ? ty : float.PositiveInfinity);
            if (float.IsInfinity(distance)) continue;
            position = (Vector3)(origin + direction * distance);
            position.z = playerTarget.position.z;
            if (IsValidSpawn(position)) return true;
        }
        return false;
    }

    // 화면 바깥에서만 적을 생성함.
    private Vector3 GetScreenEdgePosition()
    {
        PlayerMovement movement = playerTarget != null ? playerTarget.GetComponent<PlayerMovement>() : null;
        Vector2 facing = movement != null ? movement.FacingDirection : Vector2.down;
        Camera cam = Camera.main;
        if (cam == null)
        {
            Vector3 fallback = playerTarget != null ? playerTarget.position + (Vector3)(facing * 15f) : Vector3.zero;
            if (CityMap.Instance == null || IsValidSpawn(fallback)) return fallback;
            return FindFallbackSpawn(fallback);
        }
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
            if (playerTarget != null && Vector2.Dot((Vector2)(candidate - playerTarget.position), facing) <= 0f) continue;
            if (map == null || IsValidSpawn(candidate)) return candidate;
        }
        // 화면 가장자리 후보가 모두 막히면 건물 밖의 걸을 수 있는 위치를 찾아 스폰함.
        Vector3 preferred = playerTarget != null ? playerTarget.position + (Vector3)(facing * 8f) : candidate;
        return FindFallbackSpawn(preferred);
    }

    private Vector3 GetMapCenterSpawnPosition()
    {
        CityMap map = CityMap.Instance;
        if (map == null) return Vector3.zero;
        Vector3 center = map.Bounds.center;
        if (IsWalkable(center) && !BuildingLayout.IsInsideAnyWallEnclosedSpace(center)) return center;
        return FindFallbackSpawn(center, preferReachableFromPlayer: false);
    }

    private Vector3 FindFallbackSpawn(Vector3 preferred, bool preferReachableFromPlayer = true)
    {
        CityMap map = CityMap.Instance;
        if (map == null) return preferred;

        var candidates = new List<Vector3>();
        Vector3 nearestOutside = default;
        float nearestOutsideDistance = float.PositiveInfinity;
        Rect bounds = map.Bounds;
        int minX = Mathf.CeilToInt(bounds.xMin + 1f);
        int maxX = Mathf.FloorToInt(bounds.xMax - 1f);
        int minY = Mathf.CeilToInt(bounds.yMin + 1f);
        int maxY = Mathf.FloorToInt(bounds.yMax - 1f);

        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                Vector3 candidate = new Vector3(x + 0.5f, y + 0.5f, 0f);
                if (BuildingLayout.IsInsideAnyWallEnclosedSpace(candidate)) continue;
                float distance = (candidate - preferred).sqrMagnitude;
                if (distance < nearestOutsideDistance)
                {
                    nearestOutsideDistance = distance;
                    nearestOutside = candidate;
                }
                if (IsWalkable(candidate)) candidates.Add(candidate);
            }

        candidates.Sort((a, b) => (a - preferred).sqrMagnitude.CompareTo((b - preferred).sqrMagnitude));
        if (preferReachableFromPlayer && playerTarget != null)
            foreach (Vector3 candidate in candidates)
                if (EnemyNavigator.CanReach(candidate, playerTarget.position)) return candidate;
        if (candidates.Count > 0) return candidates[0];
        if (!float.IsPositiveInfinity(nearestOutsideDistance)) return nearestOutside;

        // 모든 구역이 차단된 비정상적인 맵에서도 스폰 이벤트를 버리지 않음.
        return new Vector3(Mathf.Clamp(preferred.x, bounds.xMin + 1f, bounds.xMax - 1f),
            Mathf.Clamp(preferred.y, bounds.yMin + 1f, bounds.yMax - 1f), 0f);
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
        if (BuildingLayout.IsInsideAnyWallEnclosedSpace(pos)) return false;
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
        if (enemy.IsMidBoss || enemy.IsFinalBoss) BossSpawnedThisWave = true;
        if (enemy.IsFinalBoss) FinalBossSpawned = true;
    }

    public void NotifyEnemyDefeated(Enemy enemy)
    {
        if (IsCleared || enemy == null || enemy.health > 0) return;
        if (enemy.IsMidBoss)
        {
            if (enemy.SummonedByFinalBoss) return;
            defeatedBossPosition = enemy.transform.position;
            midBossDefeated = true;
            if (CurrentWaveData != null && CurrentWaveData.bossDropPrefab != null)
                Instantiate(CurrentWaveData.bossDropPrefab, defeatedBossPosition, Quaternion.identity);
            ClearLivingEnemies();
            return;
        }
        if (!enemy.IsFinalBoss) return;
        ClearLivingEnemies();
        CompleteGame();
    }

    // 플레이어가 쓰러지면 전투를 멈추고 게임 오버 화면을 표시함. (PlayerHealth에서 호출)
    public bool IsGameOver { get; private set; }
    public void GameOver()
    {
        if (IsCleared || IsGameOver) return;
        IsGameOver = true;
        StopGame();
    }

    private void CompleteGame()
    {
        if (IsCleared || IsGameOver) return;
        IsCleared = true;
        Phase = WavePhase.Cleared;
        StopGame();
    }

    // 웨이브·몹·타워 동작을 멈춤.
    private void StopGame()
    {
        if (entranceSequence != null) entranceSequence.Cancel();
        StopAllCoroutines();
        foreach (Enemy living in livingEnemies)
            if (living != null) living.StopCombat();
        foreach (Tower tower in FindObjectsByType<Tower>(FindObjectsSortMode.None)) tower.StopForVictory();
    }
}
