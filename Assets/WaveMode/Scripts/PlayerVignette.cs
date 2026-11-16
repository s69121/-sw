using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerVignette : MonoBehaviour
{
    // 비네팅 중심으로 사용할 플레이어를 지정함.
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
    // 화면 가장자리를 어둡게 그리는 셰이더를 지정함.
    [SerializeField]
    private Shader vignetteShader;

    private Camera sceneCamera;
    private Material vignetteMaterial;

    // 화면 전체에 비네팅 UI를 만들고 셰이더를 연결함.
    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();

        Canvas canvas = new GameObject("플레이어 시야 비네팅").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = -1000;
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
        Vector3 center = sceneCamera.WorldToViewportPoint(player.position);
        vignetteMaterial.SetVector("_Center", new Vector4(center.x, center.y, 0f, 0f));
        vignetteMaterial.SetFloat("_Aspect", (float)Screen.width / Screen.height);
        vignetteMaterial.SetFloat("_Radius", radius);
        vignetteMaterial.SetFloat("_Strength", strength);
        vignetteMaterial.SetFloat("_Softness", softness);
    }

    // 런타임에 만든 머티리얼을 해제함.
    private void OnDestroy()
    {
        Destroy(vignetteMaterial);
    }
}
