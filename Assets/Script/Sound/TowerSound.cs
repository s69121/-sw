using UnityEngine;

public class TowerSound : MonoBehaviour
{
    [Header("공격 효과음")]
    public AudioClip attackClip;

    [Header("거리 설정")]
    public Transform player;

    public float maxHearDistance = 15f;
    public float fullVolumeDistance = 3f;

    [Header("소리 설정")]
    [Range(0f, 1f)]
    public float volume = 0.7f;

    public float minSoundInterval = 0.08f;

    private AudioSource audioSource;
    private float lastSoundTime = -999f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.loop = false;
    }
    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
    }
    /*
    public void PlayAttackSound()
    {
        if (attackClip == null)
            return;

        if (player == null)
            return;

        if (Time.time - lastSoundTime < minSoundInterval)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance >= maxHearDistance)
            return;

        float distanceVolume = 1f;

        if (distance > fullVolumeDistance)
        {
            distanceVolume = Mathf.InverseLerp(
                maxHearDistance,
                fullVolumeDistance,
                distance
            );
        }

        float globalVolume = AudioManager.Instance != null
            ? AudioManager.Instance.sfxVolume
            : 1f;

        audioSource.PlayOneShot(
            attackClip,
            volume * distanceVolume * globalVolume
        );

        lastSoundTime = Time.time;
    }*/
    public void PlayAttackSound()
    {
        Debug.Log($"[{gameObject.name}] 공격음 재생 요청");

        if (attackClip == null)
        {
            Debug.LogWarning($"[{gameObject.name}] Attack Clip이 비어 있음");
            return;
        }

        if (player == null)
        {
            Debug.LogWarning($"[{gameObject.name}] Player를 찾지 못함");
            return;
        }

        if (audioSource == null)
        {
            Debug.LogWarning($"[{gameObject.name}] AudioSource가 없음");
            return;
        }

        if (Time.time - lastSoundTime < minSoundInterval)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        Debug.Log($"[{gameObject.name}] 플레이어와 거리: {distance}");

        if (distance >= maxHearDistance)
        {
            Debug.Log($"[{gameObject.name}] 청취 범위를 벗어남");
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

        float globalVolume = AudioManager.Instance != null
            ? AudioManager.Instance.sfxVolume
            : 1f;

        audioSource.PlayOneShot(
            attackClip,
            volume * distanceVolume * globalVolume
        );

        lastSoundTime = Time.time;

        Debug.Log($"[{gameObject.name}] 효과음 재생 실행 완료");
    }
}