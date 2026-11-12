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

    // 충돌체(발) 중심의 몸 기준 위치. 충돌체가 발에만 있으므로 벽 검사도 발 기준으로 함
    private Vector2 FeetOffset
    {
        get
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col == null) return Vector2.zero;
            Vector3 s = transform.lossyScale;
            return new Vector2(col.offset.x * s.x, col.offset.y * s.y);
        }
    }

    // 직전 물리 스텝 결과, 플레이어 발 중심이 벽 타일을 가로질렀거나 벽 안에 들어갔으면 마지막 안전 위치로 되돌림
    private void KeepInsideWalls()
    {
        Vector2 pos = body.position;
        Vector2 feet = FeetOffset;
        bool crossed = (pos - lastSafePosition).sqrMagnitude > 0.000001f
                       && Physics2D.Linecast(lastSafePosition + feet, pos + feet, wallMask).collider != null;
        bool insideWall = Physics2D.OverlapPoint(pos + feet, wallMask) != null;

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
