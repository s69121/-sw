
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyActionSound : MonoBehaviour
{
    [Header("효과음 파일")]

    public AudioClip approachClip;
    public AudioClip attackClip;
    public AudioClip summonClip;

    [Header("소리가 들리는 거리")]

    [Min(0.1f)]
    public float maxHearDistance = 15f;

    [Min(0f)]
    public float fullVolumeDistance = 3f;

    [Header("효과음 볼륨")]

    [Range(0f, 1f)]
    public float approachVolume = 0.35f;

    [Range(0f, 1f)]
    public float attackVolume = 0.7f;

    [Range(0f, 1f)]
    public float summonVolume = 0.8f;

    [Header("접근 효과음 재생 간격")]

    [Min(0.1f)]
    public float approachInterval = 0.8f;

    private AudioSource approachSource;
    private AudioSource attackSource;
    private AudioSource summonSource;
    public AudioClip shockwaveClip;

    private Transform player;
    private Enemy enemy;

    private float nextApproachTime;
    private bool audioPaused;
    [Header("접근 효과음 중복 방지")]
    public bool shareApproachCooldown = false;

    private static float nextSharedApproachTime;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSharedCooldown()
    {
        nextSharedApproachTime = 0f;
    }

    private void Awake()
    {
        enemy = GetComponent<Enemy>();

        approachSource = CreateSource();
        attackSource = CreateSource();
        summonSource = CreateSource();

        nextApproachTime = Time.time + Random.Range(0f, 0.5f);
    }

    private AudioSource CreateSource()
    {
        AudioSource source =
            gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.priority = 160;

        return source;
    }

    private bool IsBlocked()
    {
        return PauseManager.IsPaused
            || BossEntranceSequence.IsPlaying
            || (enemy != null &&
                (enemy.health <= 0f || enemy.CombatEnded));
    }

    private float GetDistanceVolume()
    {
        if (player == null)
            return 0f;

        float distance = Vector2.Distance(
            transform.position,
            player.position);

        if (distance >= maxHearDistance)
            return 0f;

        float fullDistance = Mathf.Clamp(
            fullVolumeDistance,
            0f,
            maxHearDistance - 0.01f);

        return Mathf.InverseLerp(
            maxHearDistance,
            fullDistance,
            distance);
    }

    private float GetGlobalVolume()
    {
        return AudioManager.Instance != null
            ? AudioManager.Instance.sfxVolume
            : 1f;
    }

    private void Update()
    {
        if (enemy != null &&
            (enemy.health <= 0f || enemy.CombatEnded))
        {
            StopAllSounds();
            return;
        }

        if (IsBlocked())
        {
            if (!audioPaused)
            {
                approachSource.Pause();
                attackSource.Pause();
                summonSource.Pause();

                audioPaused = true;
            }

            return;
        }

        if (audioPaused)
        {
            approachSource.UnPause();
            attackSource.UnPause();
            summonSource.UnPause();

            audioPaused = false;
        }

        float volume =
            GetDistanceVolume() * GetGlobalVolume();

        approachSource.volume =
            volume * approachVolume;

        attackSource.volume =
            volume * attackVolume;

        summonSource.volume =
            volume * summonVolume;
    }

    public void PlayApproachSound(Transform target)
    {
        player = target;

        if (approachClip == null || IsBlocked())
            return;

        if (Time.time < nextApproachTime)
            return;

        // 여러 유령의 효과음 중복 방지
        if (shareApproachCooldown &&
            Time.time < nextSharedApproachTime)
            return;

        float distanceVolume = GetDistanceVolume();

        if (distanceVolume <= 0f)
            return;

        if (approachSource.isPlaying)
            return;

        approachSource.volume =
            approachVolume
            * distanceVolume
            * GetGlobalVolume();

        approachSource.PlayOneShot(approachClip);

        nextApproachTime =
            Time.time + approachInterval;

        // 전체 유령이 재생 간격을 공유
        if (shareApproachCooldown)
        {
            nextSharedApproachTime =
                Time.time + approachInterval;
        }
    }

    public void PlayAttackSound(Transform target)
    {
        player = target;

        if (attackClip == null || IsBlocked())
            return;

        float distanceVolume = GetDistanceVolume();

        if (distanceVolume <= 0f)
            return;

        attackSource.volume =
            attackVolume
            * distanceVolume
            * GetGlobalVolume();

        attackSource.PlayOneShot(attackClip);
    }
    public void PlayShockwaveSound(Transform target)
    {
        player = target;

        if (shockwaveClip == null || IsBlocked())
            return;

        float distanceVolume = GetDistanceVolume();

        if (distanceVolume <= 0f)
            return;

        attackSource.volume =
            attackVolume
            * distanceVolume
            * GetGlobalVolume();

        attackSource.PlayOneShot(shockwaveClip);
    }
    public void PlaySummonSound(Transform target)
    {
        player = target;

        if (summonClip == null || IsBlocked())
            return;

        float distanceVolume = GetDistanceVolume();

        if (distanceVolume <= 0f)
            return;

        summonSource.volume =
            summonVolume
            * distanceVolume
            * GetGlobalVolume();

        summonSource.PlayOneShot(summonClip);
    }

    public void StopApproachSound()
    {
        if (approachSource != null)
            approachSource.Stop();
    }

    public void StopAllSounds()
    {
        if (approachSource != null)
            approachSource.Stop();

        if (attackSource != null)
            attackSource.Stop();

        if (summonSource != null)
            summonSource.Stop();

        audioPaused = false;
    }

    private void OnDisable()
    {
        StopAllSounds();
    }
}
