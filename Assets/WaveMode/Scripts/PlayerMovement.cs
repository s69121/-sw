using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerMovement : MonoBehaviour
{
    // 플레이어 이동 속도를 설정함.
    [SerializeField, Min(0f)] private float moveSpeed = 3.5f;

    private Rigidbody2D body;
    private Vector2 moveInput;
    private float stunnedUntil;
    private float nextCollisionRefresh;
    // 새로 생성된 타워와 몹 콜라이더를 추적함.
    private readonly HashSet<Collider2D> towerColliders = new HashSet<Collider2D>();
    private readonly HashSet<Collider2D> enemyColliders = new HashSet<Collider2D>();

    // 애니메이션에서 이동 입력을 읽음.
    public Vector2 MoveInput => moveInput;

    // 충돌을 분리하고 Rigidbody와 플레이어 체력을 준비함.
    private void Awake()
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        gameObject.layer = playerLayer;
        Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer);
        RefreshTowerCollisions();

        body = GetComponent<Rigidbody2D>();
        if (GetComponent<PlayerHealth>() == null)
            gameObject.AddComponent<PlayerHealth>();
    }

    // 충돌 설정을 갱신하고 키 입력을 읽음.
    private void Update()
    {
        if (Time.time >= nextCollisionRefresh)
        {
            nextCollisionRefresh = Time.time + 0.1f;
            RefreshTowerCollisions();
        }

        if (Time.time < stunnedUntil)
        {
            moveInput = Vector2.zero;
            return;
        }
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
    }

    // 플레이어·몹·타워가 서로 밀지 않도록 충돌을 분리함.
    private void RefreshTowerCollisions()
    {
        Collider2D[] playerColliders = GetComponentsInChildren<Collider2D>();
        Enemy[] enemies = FindObjectsByType<Enemy>();
        foreach (TowerStat tower in FindObjectsByType<TowerStat>())
        {
            foreach (Collider2D towerCollider in tower.GetComponentsInChildren<Collider2D>())
            {
                if (towerColliders.Add(towerCollider))
                {
                    foreach (Collider2D playerCollider in playerColliders)
                        Physics2D.IgnoreCollision(playerCollider, towerCollider);
                    foreach (Enemy enemy in enemies)
                        foreach (Collider2D enemyCollider in enemy.GetComponentsInChildren<Collider2D>())
                            Physics2D.IgnoreCollision(enemyCollider, towerCollider);
                }
            }
        }

        foreach (Enemy enemy in enemies)
        {
            foreach (Collider2D enemyCollider in enemy.GetComponentsInChildren<Collider2D>())
            {
                if (!enemyColliders.Add(enemyCollider)) continue;
                foreach (Collider2D towerCollider in towerColliders)
                    Physics2D.IgnoreCollision(enemyCollider, towerCollider);
            }
        }
    }

    // 입력 방향과 속도로 플레이어를 이동함.
    private void FixedUpdate()
    {
        if (Time.time < stunnedUntil)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }
        body.MovePosition(body.position + moveInput * moveSpeed * Time.fixedDeltaTime);
    }

    // 기절 시간 동안 이동 입력을 멈춤.
    public void Stun(float duration)
    {
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        moveInput = Vector2.zero;
    }
}
