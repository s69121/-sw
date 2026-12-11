using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main Camera 시야 감소: 플레이어 주변만 밝게 보이고 화면 가장자리는 어둡게 함.
// 씬에서 Main Camera에 붙여두면 그 설정을 쓰고, 없으면 게임 시작 시 Main Camera에 자동으로 붙음.
[RequireComponent(typeof(Camera))]
public sealed class PlayerVignette : MonoBehaviour
{
    private const string ShaderName = "WaveMode/Player Vignette";

    // 비네팅 중심으로 사용할 플레이어를 지정함. 비우면 자동으로 찾음.
    [SerializeField]
    private Transform player;
    // 밝게 보일 시야 반경을 설정함.
    [SerializeField, Range(0.1f, 1f)]
    private float radius = 0.42f;
    // 화면 가장자리의 어두운 정도를 설정함.
    [SerializeField, Range(0f, 1f)]
    private float strength = 0.95f;
    // 밝은 영역에서 어두운 영역으로 바뀌는 폭을 설정함.
    [SerializeField, Range(0.01f, 0.5f)]
    private float softness = 0.18f;
    // 화면 가장자리를 어둡게 그리는 셰이더를 지정함. 비우면 이름으로 찾음.
    [SerializeField]
    private Shader vignetteShader;

    private Camera sceneCamera;
    private Material vignetteMaterial;
    private Canvas canvas;
    private WaveSystem waveSystem;

    // 씬에 비네팅이 없으면 Main Camera에 자동으로 붙임.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoAttach()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToMainCamera();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachToMainCamera();

    private static void AttachToMainCamera()
    {
        Camera cam = Camera.main;
        if (cam == null || cam.GetComponent<PlayerVignette>() != null) return;
        if (FindPlayer() == null) return; // 플레이어가 없는 씬(메뉴 등)에는 붙이지 않음
        cam.gameObject.AddComponent<PlayerVignette>();
    }

    private static Transform FindPlayer()
    {
        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null) return movement.transform;
        WaveSystem wave = FindAnyObjectByType<WaveSystem>();
        return wave != null ? wave.playerTarget : null;
    }

    // 화면 전체에 비네팅 UI를 만들고 셰이더를 연결함.
    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
        if (player == null) player = FindPlayer();
        if (vignetteShader == null) vignetteShader = Shader.Find(ShaderName);
        if (vignetteShader == null)
        {
            Debug.LogWarning("PlayerVignette: 셰이더 '" + ShaderName + "'를 찾지 못해 시야 감소를 끕니다.");
            enabled = false;
            return;
        }

        canvas = new GameObject("플레이어 시야 비네팅").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = -1000;
        canvas.enabled = false;
        Image overlay = new GameObject("비네팅 화면").AddComponent<Image>();
        overlay.transform.SetParent(canvas.transform, false);
        RectTransform rect = overlay.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        overlay.raycastTarget = false;

        vignetteMaterial = new Material(vignetteShader);
        overlay.material = vignetteMaterial;
    }

    // 플레이어 화면 위치와 인스펙터 설정을 셰이더에 전달함.

    private void LateUpdate()
    {
        if (vignetteMaterial == null || canvas == null)
            return;

        if (waveSystem == null)
            waveSystem = FindAnyObjectByType<WaveSystem>();

        SurvivalTimeManager timeManager =    SurvivalTimeManager.Instance;

        // 밤에만 시야 감소 효과 적용
        canvas.enabled = timeManager != null && timeManager.HasStarted && timeManager.IsNight && !timeManager.IsFinished &&
            (waveSystem == null ||  (!waveSystem.FinalBossSpawned &&  !waveSystem.IsGameOver &&   !waveSystem.IsCleared));

        if (!canvas.enabled)
            return;

        if (player == null)
        {
            player = FindPlayer();

            if (player == null)
            {
                canvas.enabled = false;
                return;
            }
        }

        Vector3 center =  sceneCamera.WorldToViewportPoint(player.position);

        vignetteMaterial.SetVector(  "_Center", new Vector4(center.x, center.y, 0f, 0f));
        vignetteMaterial.SetFloat(  "_Aspect",  (float)Screen.width / Mathf.Max(1, Screen.height));
        vignetteMaterial.SetFloat("_Radius", radius);
        vignetteMaterial.SetFloat("_Strength", strength);
        vignetteMaterial.SetFloat("_Softness", softness);
    }


    // 런타임에 만든 머티리얼과 캔버스를 해제함.
    private void OnDisable()
    {
        if (canvas != null) canvas.enabled = false;
    }

    private void OnDestroy()
    {
        if (vignetteMaterial != null) Destroy(vignetteMaterial);
        if (canvas != null) Destroy(canvas.gameObject);
    }
}
