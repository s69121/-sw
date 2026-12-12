
using UnityEngine;

[DisallowMultipleComponent]
public class WaveAudioController : MonoBehaviour
{
    [Header("시스템 연결")]
    public WaveSystem waveSystem;
    public PortalSiegeManager portalSiegeManager;

    private enum MusicState
    {
        None,
        Exploration,
        Combat,
        Stopped
    }

    private MusicState lastState = MusicState.None;

    private AudioManager lastAudioManager;

    private void Start()
    {
        FindReferences();
    }

    private void FindReferences()
    {
        // 비활성화된 WaveSystem도 검색
        if (waveSystem == null)
        {
            waveSystem =
                FindAnyObjectByType<WaveSystem>(
                    FindObjectsInactive.Include);
        }

        if (portalSiegeManager == null)
        {
            portalSiegeManager =
                PortalSiegeManager.Instance;

            if (portalSiegeManager == null)
            {
                portalSiegeManager =
                    FindAnyObjectByType<PortalSiegeManager>();
            }
        }
    }

    private void Update()
    {
        FindReferences();

        AudioManager audio = AudioManager.Instance;

        if (audio == null)
            return;

        // AudioManager가 변경되었을 경우 재설정
        if (lastAudioManager != audio)
        {
            lastAudioManager = audio;
            lastState = MusicState.None;
        }

        // 게임 클리어 또는 게임 오버
        if (waveSystem != null &&
            (waveSystem.IsCleared ||
             waveSystem.IsGameOver))
        {
            ChangeMusic(MusicState.Stopped);
            return;
        }

        // 마왕 등장 및 최종 보스 전투
        bool finalBossBattle =
            waveSystem != null &&
            waveSystem.FinalBossSpawned;

        // 포탈 구역 진입 및 1, 2단계 전투
        bool portalBattle =
            portalSiegeManager != null &&
            portalSiegeManager.IsBoundaryLocked;

        if (finalBossBattle || portalBattle)
        {
            ChangeMusic(MusicState.Combat);
        }
        else
        {
            ChangeMusic(MusicState.Exploration);
        }
    }

    private void ChangeMusic(MusicState newState)
    {
        // 같은 BGM을 반복해서 재생하지 않음
        if (lastState == newState)
            return;

        AudioManager audio = AudioManager.Instance;

        if (audio == null)
            return;

        lastState = newState;

        switch (newState)
        {
            case MusicState.Exploration:

                audio.PlayPreparationBGM();

                Debug.Log("BGM 전환 : 평상시 탐색");

                break;

            case MusicState.Combat:

                audio.PlayWaveBGM();

                Debug.Log("BGM 전환 : 전투");

                break;

            case MusicState.Stopped:

                audio.StopBGM();

                Debug.Log("BGM 재생 종료");

                break;
        }
    }

    private void OnEnable()
    {
        lastState = MusicState.None;
    }
}
