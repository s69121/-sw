using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    [Header("BGM")]
    public AudioClip preparationBGM;
    public AudioClip waveBGM;

    [Header("공통 효과음")]
    public AudioClip bossAppearSFX;
    public AudioClip playerHitSFX;
    public AudioClip itemPickupSFX;
    public AudioClip buttonClickSFX;

    [Header("볼륨")]
    [Range(0f, 1f)]
    public float bgmVolume = 0.5f;

    [Range(0f, 1f)]
    public float sfxVolume = 1f;
    [Header("폭발 효과음")]
    public AudioClip bombExplosionSFX;

    [Header("거리 기반 효과음")]
    public Transform player;
    [Header("플레이어 피격음 설정")]
    public float playerHitSoundInterval = 0.15f;

    private float lastPlayerHitSoundTime = -999f;
    [Header("몬스터 사망 효과음")]
    public AudioClip enemyDeathSFX;

    public float enemyDeathHearDistance = 12f;

    [Range(0f, 1f)]
    public float enemyDeathVolume = 0.6f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 씬을 이동해도 유지하려면 아래 주석을 해제
        // DontDestroyOnLoad(gameObject);

        if (bgmSource != null)
        {
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
        }

        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.ignoreListenerPause = true;
        }
    }

    public void PlayBGM(AudioClip clip)
    {
        if (clip == null || bgmSource == null)
            return;

        if (bgmSource.clip == clip && bgmSource.isPlaying)
            return;

        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.volume = SoundSettings.BGMVolume;
        bgmSource.Play();
    }

    public void PlayPreparationBGM()
    {
        PlayBGM(preparationBGM);
    }

    public void PlayWaveBGM()
    {
        PlayBGM(waveBGM);
    }

    public void StopBGM()
    {
        if (bgmSource != null)
            bgmSource.Stop();
    }

    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSource == null)
            return;

        sfxSource.PlayOneShot(
            clip,
            Mathf.Clamp01(volume) * sfxVolume
        );
    }

    public void PlayBossAppear()
    {
        PlaySFX(bossAppearSFX);
    }

    public void PlayPlayerHit()
    {
        if (Time.unscaledTime - lastPlayerHitSoundTime
        < playerHitSoundInterval)
            return;

        PlaySFX(playerHitSFX);

        lastPlayerHitSoundTime = Time.unscaledTime;
    }

    public void PlayItemPickup()
    {
        PlaySFX(itemPickupSFX);
    }

    public void PlayButtonClick()
    {
        PlaySFX(buttonClickSFX);
    }
    public void PlaySFXAtPosition(
    AudioClip clip,
    Vector3 position,
    float maxDistance = 15f,
    float volume = 1f)
    {
        if (clip == null || maxDistance <= 0f)
            return;

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null)
            return;

        float distance = Vector2.Distance(
            player.position,
            position
        );

        if (distance >= maxDistance)
            return;

        float fullVolumeDistance = maxDistance * 0.2f;

        float distanceVolume = Mathf.InverseLerp(
            maxDistance,
            fullVolumeDistance,
            distance
        );

        PlaySFX(clip, volume * distanceVolume);
    }

    public void PlayBombExplosion(Vector3 position)
    {
        PlaySFXAtPosition( bombExplosionSFX, position, 15f, 0.8f * SoundSettings.TowerVolume);
    }
    public void PlayEnemyDeath(Vector3 position)
    {
        PlaySFXAtPosition(
            enemyDeathSFX,
            position,
            enemyDeathHearDistance,
            enemyDeathVolume
        );
    }
    private void ApplyBGMVolume()
    {
        if (bgmSource != null)
        {
            bgmSource.volume = SoundSettings.BGMVolume;
        }
    }
    private void OnEnable()
    {
        SoundSettings.OnVolumeChanged += ApplyBGMVolume;

        ApplyBGMVolume();
    }

    private void OnDisable()
    {
        SoundSettings.OnVolumeChanged -= ApplyBGMVolume;
    }
}