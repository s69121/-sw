
using System;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class SurvivalTimeManager : MonoBehaviour
{
    public static SurvivalTimeManager Instance
    {
        get;
        private set;
    }

    [Header("시간 설정")]

    [Min(1f)]
    public float totalDuration = 900f;

    [Min(1f)]
    public float phaseDuration = 90f;

    [SerializeField, Min(0.1f), Tooltip("낮에 최대 체력인 적이 자연 소멸하기까지 걸리는 시간(초)")]
    private float daylightDrainSeconds = 10f;

    [Header("튜토리얼 종료 후 시간 시작")]
    public bool waitForTutorial = true;

    [Header("점거한 구역 수")]
    [SerializeField, Min(0)]
    private int capturedZoneCount = 0;

    [Header("전 구역 점거 후 준비 시간")]
    [SerializeField, Min(0f), InspectorName("마왕 등장 전 준비 시간(초)")]
    private float finalBossPreparationDuration = 30f;

    [Header("최종 보스 등장 요청")]
    public UnityEvent onFinalBossRequested =
        new UnityEvent();

    [Header("기존 웨이브 시스템")]
    public WaveSystem waveSystem;

    public float TotalRemaining { get; private set; }

    public float PhaseRemaining { get; private set; }

    public bool IsNight { get; private set; }

    public bool HasStarted { get; private set; }

    public bool IsFinished { get; private set; }

    public int CapturedZoneCount => capturedZoneCount;

    public bool IsFinalBossPreparing { get; private set; }
    public float FinalBossPreparationRemaining { get; private set; }
    public float FinalBossPreparationDuration => finalBossPreparationDuration;   // 안내 문구용 (읽기 전용)
    public float FinalBossPreparationProgress => finalBossPreparationDuration > 0f
        ? Mathf.Clamp01(FinalBossPreparationRemaining / finalBossPreparationDuration) : 0f;
    private bool finalBossRequestPending;
    private float nextFinalBossWarningTime;

    private static bool InPortalBattle =>
        PortalSiegeManager.Instance && PortalSiegeManager.Instance.IsBoundaryLocked;

    public bool IsPaused => PauseManager.IsPaused || InPortalBattle;

    public static bool NightEffectsActive => InPortalBattle ||
        (Instance && Instance.HasStarted && Instance.IsNight && !Instance.IsFinished);

    public event Action<bool> OnDayNightChanged;

    public event Action<int> OnCapturedZoneChanged;

    public event Action OnTimeExpired;

    public float TotalProgress =>
        Mathf.Clamp01(TotalRemaining / totalDuration);

    public float PhaseProgress =>
        Mathf.Clamp01(PhaseRemaining / phaseDuration);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        TotalRemaining = totalDuration;
        PhaseRemaining = phaseDuration;

        IsNight = false;
        HasStarted = false;
        IsFinished = false;
    }

    private void Start()
    {
        if (waveSystem == null)
        {
            waveSystem =
                FindAnyObjectByType<WaveSystem>();
        }
    }

    private void Update()
    {
        if (IsFinished)
        {
            TryRequestFinalBoss();
            return;
        }

        if (waveSystem != null &&
            (waveSystem.IsGameOver ||
             waveSystem.IsCleared))
            return;

        if (IsPaused ||
            BossEntranceSequence.IsPlaying)
            return;

        if (!HasStarted)
        {
            if (waitForTutorial &&
                QuestManager.HoldingWaves)
                return;

            HasStarted = true;
        }

        if (waveSystem != null && waveSystem.FinalBossSpawned)
        {
            IsFinalBossPreparing = false;
            FinalBossPreparationRemaining = 0f;
            return;
        }

        // 포탈 경계 전투 중에는 위의 IsPaused 검사에서 낮 피해도 멈춘다.
        if (!IsNight && Time.deltaTime > 0f)
        {
            float fraction = Time.deltaTime / Mathf.Max(0.1f, daylightDrainSeconds);
            for (int i = Enemy.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = Enemy.ActiveEnemies[i];
                if (enemy) enemy.DrainDaylightHealth(fraction);
            }
        }

        if (!IsFinalBossPreparing && !IsFinished && capturedZoneCount >= 3)
        {
            IsFinalBossPreparing = true;
            FinalBossPreparationRemaining = Mathf.Max(0f, finalBossPreparationDuration);
            Debug.Log("전 구역 점거 - 마왕 등장 준비 시작");
        }

        if (IsFinalBossPreparing)
        {
            FinalBossPreparationRemaining = Mathf.Max(0f, FinalBossPreparationRemaining - Time.deltaTime);
            if (FinalBossPreparationRemaining <= 0f)
            {
                BeginFinalBoss();
                return;
            }
        }

        float delta = Mathf.Min(
            Time.deltaTime,
            TotalRemaining);

        TotalRemaining = Mathf.Max(
            0f,
            TotalRemaining - delta);

        PhaseRemaining -= delta;

        // 전체 15분 종료
        if (TotalRemaining <= 0f)
        {
            if (!IsFinalBossPreparing) FinishCountdown();
            return;
        }

        // 낮과 밤 전환
        while (PhaseRemaining <= 0f)
        {
            PhaseRemaining += phaseDuration;

            IsNight = !IsNight;

            OnDayNightChanged?.Invoke(IsNight);

            Debug.Log(
                IsNight
                    ? "밤이 시작되었습니다."
                    : "낮이 시작되었습니다.");
        }
    }

    private void FinishCountdown()
    {
        if (IsFinished)
            return;

        TotalRemaining = 0f;
        PhaseRemaining = 0f;
        BeginFinalBoss();

        OnTimeExpired?.Invoke();

        onFinalBossRequested?.Invoke();

    }

    private void BeginFinalBoss()
    {
        if (IsFinished) return;
        IsFinished = true;
        IsFinalBossPreparing = false;
        FinalBossPreparationRemaining = 0f;
        IsNight = false;
        OnDayNightChanged?.Invoke(false);
        finalBossRequestPending = true;
        TryRequestFinalBoss();
    }

    private void TryRequestFinalBoss()
    {
        if (!finalBossRequestPending) return;
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        if (waveSystem == null)
        {
            WarnFinalBossPending("씬에서 WaveSystem을 찾지 못했습니다.");
            return;
        }
        if (waveSystem.FinalBossSpawned || waveSystem.IsGameOver || waveSystem.IsCleared)
        {
            finalBossRequestPending = false;
            return;
        }
        if (IsPaused || BossEntranceSequence.IsPlaying) return;
        if (waveSystem.RequestFinalBossSpawn(this)) finalBossRequestPending = false;
        else WarnFinalBossPending("플레이어 또는 마왕 프리팹 설정을 확인하세요.");
    }

    private void WarnFinalBossPending(string reason)
    {
        if (Time.unscaledTime < nextFinalBossWarningTime) return;
        nextFinalBossWarningTime = Time.unscaledTime + 5f;
        Debug.LogWarning("마왕 등장 대기 중: " + reason, this);
    }

    // ==========================
    // 구역 점거 시스템 연결
    // ==========================

    public void AddCapturedZone()
    {
        SetCapturedZoneCount(capturedZoneCount + 1);
    }

    public void SetCapturedZoneCount(int count)
    {
        int newCount = Mathf.Max(0, count);

        if (capturedZoneCount == newCount)
            return;

        capturedZoneCount = newCount;

        OnCapturedZoneChanged?.Invoke(
            capturedZoneCount);

        Debug.Log(
            "현재 점거 구역: " + capturedZoneCount);
    }

    // ==========================
    // 기존 PauseManager 연결
    // ==========================

    public void RequestPause(object requester)
    {
        if (requester != null)
            PauseManager.Request(requester);
    }

    public void ReleasePause(object requester)
    {
        if (requester != null)
            PauseManager.Release(requester);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
