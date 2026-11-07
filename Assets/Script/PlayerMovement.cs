using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어 이동 (WASD / 방향키). 카메라가 플레이어를 따라다니고, 도시 맵 밖은 비추지 않음.
// 플레이어 오브젝트에 붙이고 Tag를 "Player", Layer를 "Player"로 설정하세요.
// Rigidbody2D(Dynamic) + Collider2D가 있으면 맵 경계(MapBounds)에 막힘. 건물 벽(BuildingWall)은 통과.
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;

    [Header("카메라 따라가기")]
    public bool cameraFollow = true;
    public float cameraSmooth = 10f;
    [Tooltip("카메라가 도시 맵 바깥을 비추지 않도록 제한")]
    public bool clampCameraToMap = true;

    private Rigidbody2D rb;
    private Vector2 input;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
        }
    }

    private void Update()
    {
        input = Vector2.zero;
        Keyboard kb = Keyboard.current;

        // 레시피 북/인벤토리가 열려 있으면 이동하지 않음
        bool uiOpen = RecipeBook.Instance != null && RecipeBook.Instance.IsOpen;
        if (kb != null && !uiOpen)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);
        }

        if (rb == null) transform.position += (Vector3)(input * moveSpeed * Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (rb != null) rb.linearVelocity = input * moveSpeed;
    }

    private void LateUpdate()
    {
        if (!cameraFollow) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 target = new Vector3(transform.position.x, transform.position.y, cam.transform.position.z);
        Vector3 pos = Vector3.Lerp(cam.transform.position, target, 1f - Mathf.Exp(-cameraSmooth * Time.deltaTime));

        if (clampCameraToMap && CityMap.Instance != null && cam.orthographic)
        {
            Rect b = CityMap.Instance.Bounds;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            pos.x = b.width > halfW * 2f ? Mathf.Clamp(pos.x, b.xMin + halfW, b.xMax - halfW) : b.center.x;
            pos.y = b.height > halfH * 2f ? Mathf.Clamp(pos.y, b.yMin + halfH, b.yMax - halfH) : b.center.y;
        }

        cam.transform.position = pos;
    }
}
