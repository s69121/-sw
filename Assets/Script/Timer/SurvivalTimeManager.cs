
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
    [Header("마왕 등장에 필요한 점거 구역 수")]
    [Min(1)]
    public int requiredCapturedZones = 3;

    public bool IsFinalBossPreparing => !IsFinished;

    private bool finalBossRequestPending;

    public int CapturedZoneCount => capturedZoneCount;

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
                FindAnyObjectByType<WaveSystem>(
                    FindObjectsInactive.Include);
        }

        if (waveSystem == null)
        {
            Debug.LogError(
                "WaveSystem을 찾을 수 없습니다.");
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
            FinishCountdown();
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
        // 중복 실행 방지
        if (IsFinished)
            return;

        IsFinished = true;

        TotalRemaining = 0f;
        PhaseRemaining = 0f;

        // 야간 디버프 해제
        IsNight = false;

        OnDayNightChanged?.Invoke(false);

        Debug.Log("최종 보스 등장 조건 충족");

        // 마왕 소환 요청
        finalBossRequestPending = true;

        TryRequestFinalBoss();

        // 기존 이벤트 유지
        OnTimeExpired?.Invoke();
        onFinalBossRequested?.Invoke();
    }


    private void TryRequestFinalBoss()
    {
        if (!finalBossRequestPending)
            return;

        // 비활성화된 WaveSystem까지 검색
        if (waveSystem == null)
        {
            waveSystem =
                FindAnyObjectByType<WaveSystem>(
                    FindObjectsInactive.Include);
        }

        if (waveSystem == null)
            return;

        if (waveSystem.IsGameOver ||
            waveSystem.IsCleared)
        {
            finalBossRequestPending = false;
            return;
        }

        if (waveSystem.FinalBossSpawned)
        {
            finalBossRequestPending = false;
            return;
        }

        if (IsPaused ||
            BossEntranceSequence.IsPlaying)
            return;

        // 기존 웨이브 자동 실행 방지
        waveSystem.useLegacyWaveSystem = false;

        // 마왕 등장 시에만 WaveSystem 활성화
        if (!waveSystem.gameObject.activeSelf)
        {
            waveSystem.gameObject.SetActive(true);

            Debug.Log("WaveSystem 활성화 완료");
        }

        // 컴포넌트가 꺼져 있는 경우도 대비
        if (!waveSystem.enabled)
        {
            waveSystem.enabled = true;
        }

        // 기존 마왕 소환 및 등장 연출 실행
        if (waveSystem.RequestFinalBossSpawn())
        {
            finalBossRequestPending = false;

            Debug.Log("마왕 소환 요청 성공");
        }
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
            "현재 점거 구역: " +
            capturedZoneCount + "/" +
            requiredCapturedZones);

        // 모든 구역 점거 완료
        if (!IsFinished &&
            capturedZoneCount >= requiredCapturedZones)
        {
            Debug.Log(
                "모든 구역 점거 완료 - 마왕 등장");

            FinishCountdown();
        }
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
