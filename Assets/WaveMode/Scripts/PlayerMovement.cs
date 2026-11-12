using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 3.5f;

    private Rigidbody2D body;
    private Vector2 moveInput;
    private float stunnedUntil;

    // 적에게 둘러싸여 밀릴 때 벽을 통과해 튕겨 나가는 것 방지
    private int wallMask;
    private Vector2 lastSafePosition;

    public Vector2 MoveInput => moveInput;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (GetComponent<PlayerHealth>() == null)
            gameObject.AddComponent<PlayerHealth>();
        wallMask = LayerMask.GetMask("BuildingWall", "MapBounds");
        lastSafePosition = body.position;
    }

    // 직전 물리 스텝 결과, 플레이어 중심이 벽 타일을 가로질렀거나 벽 안에 들어갔으면 마지막 안전 위치로 되돌림
    private void KeepInsideWalls()
    {
        Vector2 pos = body.position;
        bool crossed = (pos - lastSafePosition).sqrMagnitude > 0.000001f
                       && Physics2D.Linecast(lastSafePosition, pos, wallMask).collider != null;
        bool insideWall = Physics2D.OverlapPoint(pos, wallMask) != null;

        if (crossed || insideWall)
        {
            body.position = lastSafePosition;
            transform.position = new Vector3(lastSafePosition.x, lastSafePosition.y, transform.position.z);
            body.linearVelocity = Vector2.zero;
        }
        else
        {
            lastSafePosition = pos;
        }
    }

    // 텔레포트 등으로 위치를 직접 옮길 때 호출 (안 하면 이전 위치로 되돌아갈 수 있음)
    public void ResetSafePosition()
    {
        lastSafePosition = body.position;
    }

    private void Update()
    {
        if (Time.time < stunnedUntil)
        {
            moveInput = Vector2.zero;
            return;
        }
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
    }

    private void FixedUpdate()
    {
        KeepInsideWalls();
        body.linearVelocity = Vector2.zero; // 적에게 밀린 반동 속도가 쌓이지 않게

        if (Time.time < stunnedUntil)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }
        body.MovePosition(body.position + moveInput * moveSpeed * Time.fixedDeltaTime);
    }

    public void Stun(float duration)
    {
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        moveInput = Vector2.zero;
    }
}
