using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerMovement : MonoBehaviour
{
    // 플레이어 이동 속도를 설정함.
    [SerializeField, Min(0f)] private float moveSpeed = 3.5f;
    [SerializeField, Range(0f, 1f)] private float waveSpeedMultiplier = 0.5f;

    private Rigidbody2D body;
    private PlayerHealth playerHealth;
    private WaveSystem waveSystem;
    private Vector2 moveInput;
    private float stunnedUntil;
    private float nextCollisionRefresh;
    // 새로 생성된 타워와 몹 콜라이더를 추적함.
    private readonly HashSet<Collider2D> towerColliders = new HashSet<Collider2D>();
    private readonly HashSet<Collider2D> enemyColliders = new HashSet<Collider2D>();

    // 적에게 둘러싸여 밀릴 때 벽을 통과해 튕겨 나가는 것 방지
    private int wallMask;
    private const float WallGap = 0.05f;
    private const float WallTolerance = 0.001f;
    private Collider2D playerCollider;
    private readonly Collider2D[] nearbyWalls = new Collider2D[16];
    private ContactFilter2D wallFilter;
    private Vector2 lastSafePosition;
    private const float ExternalRepositionDistance = 0.2f;

    // 애니메이션에서 이동 입력을 읽음.
    public Vector2 MoveInput => moveInput;
    public Vector2 FacingDirection { get; private set; } = Vector2.down;
    
    // 충돌을 분리하고 Rigidbody와 플레이어 체력을 준비함.
    private void Awake()
    {
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0) gameObject.layer = playerLayer;
        // 플레이어-적 충돌 여부는 WaveSystem.enemiesBlockPlayer 가 Start에서 최종 결정함
        if (playerLayer >= 0 && enemyLayer >= 0) Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer);

        body = GetComponent<Rigidbody2D>();
        playerHealth = GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = gameObject.AddComponent<PlayerHealth>();
        wallMask = LayerMask.GetMask("BuildingWall", "MapBounds");
        playerCollider = GetComponent<Collider2D>();
        wallFilter.SetLayerMask(wallMask);
        wallFilter.useTriggers = false;
        lastSafePosition = body.position;
        RefreshEnemyTowerCollisions();
    }

    // 충돌체(발) 중심의 몸 기준 위치. 충돌체가 발에만 있으므로 벽 검사도 발 기준으로 함
    private Vector2 FeetOffset
    {
        get
        {
            Collider2D col = playerCollider;
            if (col == null) return Vector2.zero;
            Vector3 s = transform.lossyScale;
            return new Vector2(col.offset.x * s.x, col.offset.y * s.y);
        }
    }

    // 직전 물리 스텝 결과, 플레이어 발 중심이 벽 타일을 가로질렀거나 벽 안에 들어갔으면 마지막 안전 위치로 되돌림
    private void KeepInsideWalls()
    {
        Vector2 transformPosition = transform.position;
        if ((transformPosition - body.position).sqrMagnitude > 0.0001f &&
            (transformPosition - lastSafePosition).sqrMagnitude > ExternalRepositionDistance * ExternalRepositionDistance)
        {
            body.position = transformPosition;
            Physics2D.SyncTransforms();
        }

        Vector2 pos = body.position;
        Vector2 feet = FeetOffset;
        bool externallyRepositioned = (pos - lastSafePosition).sqrMagnitude >
                                      ExternalRepositionDistance * ExternalRepositionDistance;
        if (externallyRepositioned)
        {
            // Moving the player in the Scene view while the game is paused is an intentional
            // reposition, not movement through every wall between the old and new locations.
            // Adopt the new point if it is clear; keep wall protection for placements inside a wall.
            if (Physics2D.OverlapPoint(pos + feet, wallMask) != null)
            {
                body.position = lastSafePosition;
                transform.position = new Vector3(lastSafePosition.x, lastSafePosition.y, transform.position.z);
                body.linearVelocity = Vector2.zero;
            }
            else
            {
                lastSafePosition = pos;
                body.linearVelocity = Vector2.zero;
            }
            return;
        }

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

    // 충돌 설정을 갱신하고 키 입력을 읽음.
    private void Update()
    {
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        if (waveSystem != null && (waveSystem.IsGameOver || waveSystem.IsCleared))
        {
            moveInput = Vector2.zero;
            return;
        }
        if (Time.time >= nextCollisionRefresh)
        {
            nextCollisionRefresh = Time.time + 0.1f;
            RefreshEnemyTowerCollisions();
        }

        if (Time.time < stunnedUntil)
        {
            moveInput = Vector2.zero;
            return;
        }
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        if (moveInput.sqrMagnitude > 0f) FacingDirection = moveInput.normalized;
    }

    // 적과 타워 사이의 물리 충돌을 분리함.
    private void RefreshEnemyTowerCollisions()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>();
        foreach (TowerStat tower in FindObjectsByType<TowerStat>())
        {
            foreach (Collider2D towerCollider in tower.GetComponentsInChildren<Collider2D>())
            {
                if (towerColliders.Add(towerCollider))
                {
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
                {
                    if (towerCollider == null)
                        continue;
                    Physics2D.IgnoreCollision(enemyCollider, towerCollider);
                }

            }
        }
    }

    private Vector2 PaddedSize => (Vector2)playerCollider.bounds.size + Vector2.one * (2f * WallGap);

    // 외부 이동이나 물리 충돌로 이미 벽에 밀착한 경우에도 간격을 복구한다.
    private void RestoreWallGap()
    {
        int count = Physics2D.OverlapBox(body.position + FeetOffset, PaddedSize, 0f, wallFilter, nearbyWalls);
        for (int i = 0; i < count; i++)
        {
            ColliderDistance2D gap = playerCollider.Distance(nearbyWalls[i]);
            if (gap.isValid && gap.distance <= WallGap)
                body.position -= gap.normal * (WallGap - gap.distance + WallTolerance);
        }
        lastSafePosition = body.position;
    }

    private float LimitAxis(Vector2 center, Vector2 axis, float delta)
    {
        if (delta == 0f) return 0f;
        Vector2 size = PaddedSize;
        if (Physics2D.OverlapBox(center + axis * delta, size, 0f, wallFilter, nearbyWalls) == 0)
            return delta;

        float safe = 0f, blocked = delta;
        for (int i = 0; i < 8 && Mathf.Abs(blocked - safe) > WallTolerance; i++)
        {
            float mid = (safe + blocked) * 0.5f;
            if (Physics2D.OverlapBox(center + axis * mid, size, 0f, wallFilter, nearbyWalls) == 0)
                safe = mid;
            else
                blocked = mid;
        }
        return safe;
    }

    private Vector2 LimitWallMovement(Vector2 destination)
    {
        Vector2 feet = body.position + FeetOffset;
        Vector2 step = destination - body.position;
        step.x = LimitAxis(feet, Vector2.right, step.x);
        step.y = LimitAxis(feet + Vector2.right * step.x, Vector2.up, step.y);
        return body.position + step;
    }

    // 입력 방향과 속도로 플레이어를 이동함.
    private void FixedUpdate()
    {
        KeepInsideWalls();
        RestoreWallGap();
        body.linearVelocity = Vector2.zero; // 적에게 밀린 반동 속도가 쌓이지 않게

        if (Time.time < stunnedUntil || (waveSystem != null && (waveSystem.IsGameOver || waveSystem.IsCleared)))
        {
            moveInput = Vector2.zero;
            body.linearVelocity = Vector2.zero;
            return;
        }
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        float speedMultiplier = SurvivalTimeManager.NightEffectsActive ? Mathf.Clamp01(waveSpeedMultiplier) : 1f;
        Vector2 step = moveInput * moveSpeed * speedMultiplier * playerHealth.HitSpeedMultiplier * Time.fixedDeltaTime;
        foreach (Enemy enemy in Enemy.ActiveEnemies)
        {
            if (enemy == null || enemy.health <= 0) continue;
            Collider2D col = enemy.GetComponent<Collider2D>();
            if (col == null || !col.enabled) continue;
            ColliderDistance2D distance = playerCollider.Distance(col);
            Vector2 normal = distance.normal;
            Vector2 toward = (Vector2)col.bounds.center - (Vector2)playerCollider.bounds.center;
            if (Vector2.Dot(normal, toward) < 0f) normal = -normal;
            float approach = Vector2.Dot(step, normal);
            float push = approach - Mathf.Max(0f, distance.distance);
            if (push > 0f)
            {
                float moved = Mathf.Max(0f, enemy.PushByPlayer(normal * push));
                step -= normal * Mathf.Max(0f, push - moved);
            }
        }
        Vector2 destination = body.position + step;
        if (PortalSiegeManager.Instance)
            destination = PortalSiegeManager.Instance.Restrict(body.position, destination);
        body.MovePosition(LimitWallMovement(destination));
    }

    public bool TryEnterPortalArea(Vector2 point)
    {
        if (Physics2D.OverlapCircle(point + FeetOffset, 0.5f, wallMask)) return false;
        if (Physics2D.OverlapBox(point + FeetOffset, PaddedSize, 0f, wallMask)) return false;
        body.linearVelocity = Vector2.zero;
        lastSafePosition = body.position = point;
        transform.position = new Vector3(point.x, point.y, transform.position.z);
        return true;
    }

    // 기절 시간 동안 이동 입력을 멈춤.
    public void Stun(float duration)
    {
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        moveInput = Vector2.zero;
    }
}
