using UnityEngine;

public class WaveAudioController : MonoBehaviour
{
    public WaveSystem waveSystem;

    private WaveSystem.WavePhase lastPhase =
        WaveSystem.WavePhase.NotStarted;

    private bool initialized = false;
    private bool musicStopped = false;

    private void Update()
    {
        if (waveSystem == null)
        {
            waveSystem = GetComponent<WaveSystem>();
        }

        if (waveSystem == null ||
            AudioManager.Instance == null)
            return;

        // 게임 클리어 또는 게임 오버
        if (waveSystem.IsCleared || waveSystem.IsGameOver)
        {
            if (!musicStopped)
            {
                AudioManager.Instance.StopBGM();
                musicStopped = true;
            }

            return;
        }

        musicStopped = false;

        // 웨이브 상태가 바뀌었을 때만 실행
        if (initialized && lastPhase == waveSystem.Phase)
            return;

        initialized = true;
        lastPhase = waveSystem.Phase;

        switch (waveSystem.Phase)
        {
            case WaveSystem.WavePhase.Prepare:
            case WaveSystem.WavePhase.Break:

                AudioManager.Instance.PlayPreparationBGM();
                break;

            case WaveSystem.WavePhase.Announcing:
            case WaveSystem.WavePhase.Wave:

                AudioManager.Instance.PlayWaveBGM();
                break;

            case WaveSystem.WavePhase.Cleared:

                AudioManager.Instance.StopBGM();
                break;
        }
    }
}