
using UnityEngine;

public class TowerLoopSound : MonoBehaviour
{
    [Header("효과음")]
    public AudioClip attackClip;

    [Header("거리 설정")]
    public Transform player;
    public float maxHearDistance = 15f;
    public float fullVolumeDistance = 3f;

    [Header("볼륨")]
    [Range(0f, 1f)]
    public float volume = 0.5f;

    private AudioSource audioSource;
    private bool attacking;

    private void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0f;
    }

    private void FindPlayer()
    {
        if (player != null) return;

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    public void SetAttacking(bool value)
    {
        attacking = value;

        if (!attacking)
        {
            StopSound();
        }
    }

    private void Update()
    {
        if (!attacking ||
            PauseManager.IsPaused ||
            BossEntranceSequence.IsPlaying ||
            attackClip == null)
        {
            StopSound();
            return;
        }

        FindPlayer();

        if (player == null)
        {
            StopSound();
            return;
        }

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance >= maxHearDistance)
        {
            StopSound();
            return;
        }

        float distanceVolume = 1f;

        if (distance > fullVolumeDistance)
        {
            distanceVolume = Mathf.InverseLerp(
                maxHearDistance,
                fullVolumeDistance,
                distance
            );
        }

        float globalVolume =
            AudioManager.Instance != null
            ? AudioManager.Instance.sfxVolume
            : 1f;

        audioSource.volume = Mathf.Clamp01(
    volume *
    distanceVolume *
    globalVolume *
    SoundSettings.TowerVolume
);

        if (audioSource.clip != attackClip)
        {
            audioSource.clip = attackClip;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void StopSound()
    {
        if (audioSource != null &&
            audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }

    private void OnDisable()
    {
        attacking = false;
        StopSound();
    }
}
