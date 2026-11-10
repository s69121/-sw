using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 3.5f;

    private Rigidbody2D body;
    private Vector2 moveInput;
    private float stunnedUntil;

    public Vector2 MoveInput => moveInput;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (GetComponent<PlayerHealth>() == null)
            gameObject.AddComponent<PlayerHealth>();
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
