using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어 이동 (WASD / 방향키). 카메라가 플레이어를 따라다니게 할 수 있음.
// 플레이어 오브젝트에 붙이고 Tag를 "Player"로 설정하세요.
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;

    [Header("카메라 따라가기")]
    public bool cameraFollow = true;
    public float cameraSmooth = 10f;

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
        if (kb == null) return;

        // 레시피 북/인벤토리가 열려 있으면 이동하지 않음
        if (RecipeBook.Instance != null && RecipeBook.Instance.IsOpen) return;

        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        if (rb == null) transform.position += (Vector3)(input * moveSpeed * Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (rb != null) rb.MovePosition(rb.position + input * moveSpeed * Time.fixedDeltaTime);
    }

    private void LateUpdate()
    {
        if (!cameraFollow) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 target = new Vector3(transform.position.x, transform.position.y, cam.transform.position.z);
        cam.transform.position = Vector3.Lerp(cam.transform.position, target, 1f - Mathf.Exp(-cameraSmooth * Time.deltaTime));
    }
}
