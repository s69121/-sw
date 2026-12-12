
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
    public float FinalBossPreparationProgress => finalBossPreparationDuration > 0f
        ? Mathf.Clamp01(FinalBossPreparationRemaining / finalBossPreparationDuration) : 0f;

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
        if (IsFinished && !IsFinalBossPreparing)
            return;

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
                if (waveSystem == null || !waveSystem.RequestFinalBossSpawn())
                {
                    Debug.LogError("마왕 등장 실패: WaveSystem 또는 마왕 프리팹 설정을 확인하세요.");
                    IsFinalBossPreparing = false;
                    return;
                }
                IsFinalBossPreparing = false;
                IsFinished = true;
                IsNight = false;
                OnDayNightChanged?.Invoke(false);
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

        IsFinished = true;

        TotalRemaining = 0f;
        PhaseRemaining = 0f;

        // 최종 보스전에서는 야간 디버프 해제
        IsNight = false;

        OnDayNightChanged?.Invoke(false);

        Debug.Log("15분 종료 - 최종 보스 등장 요청");

        OnTimeExpired?.Invoke();

        onFinalBossRequested?.Invoke();

        // 인스펙터에 연결된 처리가 없으면 기존 마왕 등장 연출을 바로 사용
        if ((onFinalBossRequested == null || onFinalBossRequested.GetPersistentEventCount() == 0) &&
            waveSystem != null && !waveSystem.FinalBossSpawned)
            waveSystem.RequestFinalBossSpawn();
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
