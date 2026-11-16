using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
// 몹의 등장 여부와 출현 비율을 설정함.
public class Monster
{
    [Tooltip("체크하면 이 웨이브에서 몹이 등장합니다.")]
    [InspectorName("등장 여부")]
    public bool enabled = true;
    [Tooltip("웨이브 내 출현 비율 가중치")]
    [InspectorName("출현 비율")]
    public int EnemyCount;
    [InspectorName("몹 프리팹")]
    public GameObject enemyPrefab;
}
[System.Serializable]
// 웨이브의 몹 목록, 진행 시간과 휴식 시간을 설정함.
public class Wave
{
    [Tooltip("이 웨이브에 등장할 몹을 선택합니다.")]
    [InspectorName("등장 몹")]
    public Monster[] monster;
    [Min(1f), Tooltip("이 시간 동안 일반 몹을 생성한 뒤 보스를 생성합니다.")]
    [InspectorName("진행 시간(초)")]
    public float durationSeconds = 120f;
    [Min(0f), Tooltip("이 웨이브를 마친 뒤 다음 웨이브까지 쉬는 시간")]
    [InspectorName("다음 웨이브까지 휴식(초)")]
    public float restAfterSeconds;
}

public class WaveSystem : MonoBehaviour
{
    // 웨이브별 몹 구성과 시작 대기·생성 간격을 설정함.
    [Header("웨이브 구성")]
    [Tooltip("웨이브별 몹 구성과 진행 시간을 설정합니다.")]
    [InspectorName("웨이브 목록")]
    public Wave[] waves;
    [Min(0f), Tooltip("첫 웨이브 시작 전 대기 시간")]
    [InspectorName("첫 웨이브 전 대기(초)")]
    public float initialDelaySeconds = 30f;
    [Min(0.1f), Tooltip("몹 생성 간격(초)")]
    [InspectorName("몹 생성 간격(초)")]
    public float spawnIntervalSeconds = 1f;

    [Header("웨이브 시작 알림 공통 설정")]
    [InspectorName("공통 표시 설정")]
    public WaveAnnouncementSettings announcementSettings = new WaveAnnouncementSettings();

    [Header("웨이브별 타이틀 이미지")]
    public WaveStartAnnouncement firstWaveAnnouncement = new WaveStartAnnouncement();
    public WaveStartAnnouncement secondWaveAnnouncement = new WaveStartAnnouncement();
    public WaveStartAnnouncement thirdWaveAnnouncement = new WaveStartAnnouncement();
    public WaveStartAnnouncement fourthWaveAnnouncement = new WaveStartAnnouncement();
    public WaveStartAnnouncement fifthWaveAnnouncement = new WaveStartAnnouncement();
    // 현재 웨이브에서 살아 있는 적을 추적함.
    private readonly List<Enemy> livingEnemies = new List<Enemy>();
    private int w = 0;
    public bool IsCleared { get; private set; }
    private bool gameEnded;
    private FinalBossPresentation bossPresentation;
    private BossEntranceSequence entranceSequence;

    // 오브젝트가 꺼질 때 보스 연출과 웨이브 진행을 멈춤.
    private void OnDisable()
    {
        entranceSequence?.Cancel();
        StopAllCoroutines();
    }

    // 플레이어 추적 대상을 연결함.
    [Header("연결 설정")]
    [InspectorName("플레이어 대상")]
    public Transform playerTarget;
    // 웨이브 진행을 시작함.
    void Start()
    {
        StartCoroutine(WaveRoutine());
    }

    // 웨이브 대기·몹 생성·보스 등장·처치 대기·휴식을 순서대로 처리함.
    IEnumerator WaveRoutine()
    {
        SetPhase(WavePhase.Prepare, 0, initialDelaySeconds);
        if (initialDelaySeconds > 0f) yield return new WaitForSeconds(initialDelaySeconds);
        SetPhase(WavePhase.Announcing, 0, 0f);
        yield return ShowAnnouncement(0);

        while (w < waves.Length)
        {
            float spawnEndsAt = Time.time + waves[w].durationSeconds;
            SetPhase(WavePhase.Wave, w, waves[w].durationSeconds);
            var bosses = new List<int>();
            List<int> spawnOrder = BuildSpawnOrder(waves[w], bosses);
            int spawnIndex = 0;
            while (Time.time < spawnEndsAt)
            {
                if (spawnIndex == spawnOrder.Count)
                {
                    spawnOrder = BuildSpawnOrder(waves[w]);
                    spawnIndex = 0;
                }
                if (spawnOrder.Count == 0)
                {
                    yield return new WaitForSeconds(spawnEndsAt - Time.time);
                    break;
                }
                int i = spawnOrder[spawnIndex++];
                SpawnEnemy(w, i);
                float delay = spawnIntervalSeconds;
                yield return new WaitForSeconds(Mathf.Min(delay, Mathf.Max(0f, spawnEndsAt - Time.time)));
            }

            if (bosses.Count == 0)
            {
                foreach (Enemy enemy in livingEnemies)
                    if (enemy != null) enemy.ClearAtWaveEnd();
            }
            else
            {
                foreach (int bossIndex in bosses)
                    yield return SpawnBoss(bossIndex);
            }

            // 현재 웨이브의 적이 모두 처치될 때까지 기다림.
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

            float rest = waves[w - 1].restAfterSeconds;
            SetPhase(WavePhase.Break, w - 1, rest);
            if (rest > 0f) yield return new WaitForSeconds(rest);
            SetPhase(WavePhase.Announcing, w, 0f);
            yield return ShowAnnouncement(w);
        }

    }

    // 선택된 일반 몹의 출현 순서를 만들고 보스는 따로 모음.
    private List<int> BuildSpawnOrder(Wave wave, List<int> bosses = null)
    {
        var order = new List<int>();
        var extras = new List<int>();
        for (int i = 0; i < wave.monster.Length; i++)
        {
            Monster monster = wave.monster[i];
            if (!monster.enabled || monster.enemyPrefab == null || monster.EnemyCount <= 0) continue;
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

    // 웨이브 번호에 맞는 시작 알림을 표시함.
    private IEnumerator ShowAnnouncement(int waveIndex)
    {
        WaveStartAnnouncement announcement = null;
        switch (waveIndex)
        {
            case 0: announcement = firstWaveAnnouncement; break;
            case 1: announcement = secondWaveAnnouncement; break;
            case 2: announcement = thirdWaveAnnouncement; break;
            case 3: announcement = fourthWaveAnnouncement; break;
            case 4: announcement = fifthWaveAnnouncement; break;
        }
        if (announcement != null)
            yield return announcementSettings.Show(announcement.artwork, waveIndex + 1);
    }

    // 몹 출현 순서를 무작위로 섞음.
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

    // 보스를 생성하고 설정된 등장 연출을 재생함.
    private IEnumerator SpawnBoss(int index)
    {
        Enemy boss = SpawnEnemy(w, index);
        MidBossEffects effects = boss != null ? boss.GetComponent<MidBossEffects>() : null;
        if (effects == null || !effects.showEntrance) yield break;
        if (entranceSequence == null) entranceSequence = gameObject.AddComponent<BossEntranceSequence>();
        yield return entranceSequence.Play(boss, effects);
    }

    // 몹 프리팹을 생성하고 웨이브·플레이어 추적 대상을 연결함.
    Enemy SpawnEnemy(int w, int i)
    {
        Vector3 spawnPosition = GetSpawnPosition();

        GameObject zombie = Instantiate(
            waves[w].monster[i].enemyPrefab,
            spawnPosition,
            Quaternion.identity
        );

        Enemy enemy = zombie.GetComponent<Enemy>();

        RegisterEnemy(enemy);

        enemy.SetChaseTarget(playerTarget);

        return enemy;
    }

    // 화면 바깥 네 방향 중 몹 생성 위치를 정함.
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

    // 소환 몹도 생존 목록에 등록함.
    public void RegisterEnemy(Enemy enemy)
    {
        livingEnemies.Add(enemy);
        enemy.SetWaveSystem(this);
        if (enemy.IsFinalBoss)
        {
            if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
            bossPresentation.ShowBoss(enemy);
        }
    }

    public void NotifyEnemyDefeated(Enemy enemy)
    {
        // 최종 보스 처치 시에만 클리어 판정을 진행함.
        if (gameEnded || enemy == null || !enemy.IsFinalBoss || enemy.health > 0) return;
        CompleteGame();
    }

    // 플레이어가 쓰러지면 전투를 멈추고 게임 오버 화면을 표시함.
    public void GameOver()
    {
        if (gameEnded) return;
        gameEnded = true;
        StopGame();
        if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
        bossPresentation.ShowGameOver();
    }

    // 전투를 멈추고 승리 화면을 표시함.
    private void CompleteGame()
    {
        if (gameEnded) return;
        gameEnded = true;
        IsCleared = true;
        StopGame();
        if (bossPresentation == null) bossPresentation = gameObject.AddComponent<FinalBossPresentation>();
        bossPresentation.ShowVictory();
    }

    // 웨이브·몹·타워 동작을 멈춤.
    private void StopGame()
    {
        StopAllCoroutines();
        foreach (Enemy living in livingEnemies)
            if (living != null) living.StopCombat();
        foreach (Tower tower in FindObjectsByType<Tower>()) tower.StopForVictory();
    }

    // ===================== UI용 진행 상황 (읽기 전용, 웨이브 진행에는 영향 없음) =====================
    // WaveTimerUI / AutoPlayBot에서 사용함.
    public enum WavePhase { NotStarted, Prepare, Announcing, Wave, Break, Cleared }
    private WavePhase phase = WavePhase.NotStarted;
    private int phaseWave;
    private float phaseStartTime, phaseEndTime;

    private void SetPhase(WavePhase value, int waveIndex, float duration)
    {
        phase = value;
        phaseWave = waveIndex;
        phaseStartTime = Time.time;
        phaseEndTime = Time.time + Mathf.Max(0f, duration);
    }

    public WavePhase Phase => IsCleared ? WavePhase.Cleared : phase;
    public bool InBreak => Phase == WavePhase.Break;
    public int TotalWaves => waves != null ? waves.Length : 0;
    public int CurrentWave => phaseWave + 1;                 // 1부터
    public float WaveElapsed => phase == WavePhase.Wave ? Time.time - phaseStartTime : 0f;
    public int AliveCount { get { livingEnemies.RemoveAll(e => e == null); int n = 0; foreach (Enemy e in livingEnemies) if (e.health > 0) n++; return n; } }
    public Wave CurrentWaveData => waves != null && phaseWave >= 0 && phaseWave < waves.Length ? waves[phaseWave] : null;
    public Wave NextWaveData => waves != null && phaseWave + 1 < waves.Length ? waves[phaseWave + 1] : null;

    // 준비 / 몹 생성 / 휴식 단계의 남은 시간. 생성이 끝나고 보스·남은 적 처치를 기다리는 중이면 -1
    public float PhaseRemaining
    {
        get
        {
            if (phase == WavePhase.Prepare || phase == WavePhase.Break || phase == WavePhase.Wave)
            {
                float left = phaseEndTime - Time.time;
                return left > 0f ? left : (phase == WavePhase.Wave ? -1f : 0f);
            }
            return -1f;
        }
    }

    public bool FinalBossSpawned
    {
        get
        {
            if (IsCleared) return true;
            foreach (Enemy e in livingEnemies) if (e != null && e.IsFinalBoss) return true;
            return false;
        }
    }

    private bool WaveHasFinalBoss(int i)
    {
        if (waves == null || i < 0 || i >= waves.Length || waves[i].monster == null) return false;
        foreach (Monster m in waves[i].monster)
        {
            if (m == null || !m.enabled || m.enemyPrefab == null || m.EnemyCount <= 0) continue;
            Enemy e = m.enemyPrefab.GetComponent<Enemy>();
            if (e != null && e.IsFinalBoss) return true;
        }
        return false;
    }

    // 웨이브 i가 타임라인에서 차지하는 예정 시간 (생성 시간 + 휴식). 마왕 웨이브는 마왕 등장(생성 시간 끝)까지
    public float PlannedWaveLength(int i)
    {
        if (waves == null || i < 0 || i >= waves.Length) return 0f;
        if (WaveHasFinalBoss(i) || i == waves.Length - 1) return waves[i].durationSeconds;
        return waves[i].durationSeconds + waves[i].restAfterSeconds;
    }

    // 마왕 등장까지 남은 예정 시간 (보스 처치 대기 시간은 제외). 이미 나왔거나 알 수 없으면 -1
    public float FinalBossCountdown
    {
        get
        {
            if (TotalWaves == 0 || FinalBossSpawned) return -1f;
            int last = waves.Length - 1;
            float t;
            switch (phase)
            {
                case WavePhase.NotStarted: t = initialDelaySeconds + SumPlanned(0, last); break;
                case WavePhase.Prepare: t = Mathf.Max(0f, phaseEndTime - Time.time) + SumPlanned(0, last); break;
                case WavePhase.Announcing: t = SumPlanned(phaseWave, last); break;
                case WavePhase.Wave:
                    t = Mathf.Max(0f, phaseEndTime - Time.time) + (phaseWave < last ? waves[phaseWave].restAfterSeconds : 0f) + SumPlanned(phaseWave + 1, last);
                    break;
                case WavePhase.Break: t = Mathf.Max(0f, phaseEndTime - Time.time) + SumPlanned(phaseWave + 1, last); break;
                default: return -1f;
            }
            return Mathf.Max(0f, t);
        }
    }

    private float SumPlanned(int from, int lastIndex)
    {
        float s = 0f;
        for (int i = Mathf.Max(0, from); i <= lastIndex; i++) s += PlannedWaveLength(i);
        return s;
    }
}
