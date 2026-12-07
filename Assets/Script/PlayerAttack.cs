using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 플레이어 냉각 캡슐 (표적 지시)
//   - 왼쪽 클릭(꾹 누르면 연사) → 마우스 방향으로 짧은 사거리의 냉각 캡슐을 던짐
//     (설정: 연구소의 액화질소 캡슐 + 추적 신호기. 맞으면 얼어서 느려지고, 주인공이 만든 타워가 그 신호를 추적함)
//   - 역할: 처치는 타워가. 플레이어는 맞힌 적을 느리게 하고 '먼저 쏠 표적'으로 지시함
//     → 맞은 적(발밑 원 + 머리 위 표적 표시)을 주변 타워가 먼저 공격 (TowerTargeting 참고)
//     (기본 피해 0. 피해가 0이면 스켈레톤의 '맞은 횟수' 체력도 깎이지 않음)
//   - 둔화는 겹치지 않고 시간만 갱신됨. 보스는 둔화가 약하게 걸림
//   - 연출: 짧은 준비 동작 → 팔 휘두름 잔상 + 손에서 번쩍 → 빙글 도는 냉각 캡슐 + 서리 꼬리 → 맞으면 깨지며 얼음 결정 튀김
//   - 그림은 모두 게임과 같은 픽셀 스타일 (코드로 생성, 점 필터)
//   - 게임 중 마우스 커서는 픽셀 조준점 (사거리 밖이면 흐림).
//   - 타워를 들고 있을 때, 창이 열려 있을 때, 대화창·연출 중에는 쏘지 않음 (커서도 기본으로)
//   - 끄려면 Player의 이 컴포넌트를 끄거나 지우면 됨
public class PlayerAttack : MonoBehaviour
{
    [Header("둔화")]
    [InspectorName("둔화량 (0.5 = 50% 느려짐)"), Range(0f, 1f)] public float slowAmount = 0.5f;
    [InspectorName("둔화 시간(초)"), Min(0f)] public float slowDuration = 2.5f;
    [InspectorName("보스 둔화 배율 (0.5 = 절반만)"), Range(0f, 1f)] public float bossSlowMultiplier = 0.5f;

    [Header("공격")]
    [InspectorName("한 발 피해 (0 = 처치는 타워만)"), Min(0f)] public float damage = 0f;
    [InspectorName("발사 간격(초)"), Min(0.05f)] public float fireInterval = 0.5f;
    [InspectorName("던지기 준비 시간(초)"), Range(0f, 0.15f)] public float windup = 0.06f;
    [InspectorName("사거리"), Min(0.5f)] public float range = 4.5f;
    [InspectorName("탄 속도"), Min(1f)] public float projectileSpeed = 14f;
    [InspectorName("명중 판정 반지름"), Min(0.05f)] public float hitRadius = 0.35f;
    [InspectorName("보스 피해 배율"), Range(0f, 1f)] public float bossDamageMultiplier = 0.25f;

    [Header("모양")]
    [InspectorName("탄 크기 (배율)")] public float projectileScale = 1f;
    [InspectorName("탄 색")] public Color projectileColor = new Color(0.5f, 0.86f, 1f);
    [InspectorName("둔화 표시 색")] public Color slowColor = new Color(0.5f, 0.86f, 1f);
    [InspectorName("발밑 원 크기 (배율)")] public float ringScale = 1f;
    [InspectorName("손 위치 (몸 가운데에서 거리)"), Min(0f)] public float handOffset = 0.28f;
    [InspectorName("조준 커서 사용")] public bool useCrosshair = true;
    [InspectorName("발사 소리")] public AudioClip fireSound;
    [InspectorName("소리 크기"), Range(0f, 1f)] public float fireVolume = 0.35f;

    // 픽셀 그림 한 칸 = 1/40 월드 칸 (플레이어 그림의 픽셀 덩어리 크기와 비슷하게)
    private const float PixelsPerUnit = 40f;

    private struct Shot { public Transform tr; public Vector2 dir; public float travelled; public float spin; public float trailTimer; }
    private struct Spark
    {
        public Transform tr; public SpriteRenderer sr; public Vector2 vel; public float age; public Color color;
        public float size; public float life; public bool grow; public float spin;
    }
    private class Ring { public SpriteRenderer sr; public SpriteRenderer marker; public float until; public float duration; }
    private struct Smear { public Transform tr; public SpriteRenderer sr; public float age; public float baseAngle; public float side; }

    private readonly List<Shot> shots = new List<Shot>();
    private readonly List<Spark> sparks = new List<Spark>();
    private readonly List<Smear> smears = new List<Smear>();
    private readonly Dictionary<Enemy, Ring> rings = new Dictionary<Enemy, Ring>();
    private readonly List<Enemy> ringRemove = new List<Enemy>();
    private readonly Collider2D[] hits = new Collider2D[16];
    private readonly RaycastHit2D[] sweepHits = new RaycastHit2D[16];
    private const float SparkLife = 0.28f;
    private const float SmearLife = 0.11f;

    private float cooldown;
    private bool needRelease;   // 막혀 있던 동안 누른 클릭이 그대로 발사되지 않게
    private bool pendingRelease;
    private float releaseAt;
    private Vector2 pendingDir;
    private int wallMask;
    private Collider2D body;
    private SpriteRenderer playerSprite;
    private static Sprite frostSprite, crystalSprite, capsuleSprite, ringSprite, markerSprite, smearSprite, glowSprite;

    private InventoryUI inventoryUI;
    private TowerCraftUI craftUI;
    private MapUIManager mapUI;
    private SettingsWindow settings;
    private WaveSystem wave;
    private AudioSource audioSource;
    private PlayerAnimation anim;

    private void Start()
    {
        wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        body = GetComponent<Collider2D>();
        playerSprite = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponent<PlayerAnimation>();
        inventoryUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        craftUI = FindAnyObjectByType<TowerCraftUI>(FindObjectsInactive.Include);
        mapUI = FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        settings = FindAnyObjectByType<SettingsWindow>(FindObjectsInactive.Include);
        wave = FindAnyObjectByType<WaveSystem>();
    }

    private void OnDisable()
    {
        foreach (var s in shots) if (s.tr != null) Destroy(s.tr.gameObject);
        foreach (var s in sparks) if (s.tr != null) Destroy(s.tr.gameObject);
        foreach (var s in smears) if (s.tr != null) Destroy(s.tr.gameObject);
        foreach (var r in rings.Values)
        {
            if (r.sr != null) Destroy(r.sr.gameObject);
            if (r.marker != null) Destroy(r.marker.gameObject);
        }
        shots.Clear(); sparks.Clear(); smears.Clear(); rings.Clear();
        pendingRelease = false;
        SetCursorMode(CursorMode2.Default);
    }

    private void OnDestroy()
    {
        SetCursorMode(CursorMode2.Default);
    }

    private void Update()
    {
        UpdateShots();
        UpdateSparks();
        UpdateSmears();
        cooldown -= Time.deltaTime;

        // 준비 동작이 끝나는 순간 실제로 던짐
        if (pendingRelease && Time.time >= releaseAt) Release();

        bool blocked = IsBlocked();

        Mouse mouse = Mouse.current;
        Camera cam = Camera.main;
        if (mouse == null || cam == null) { SetCursorMode(CursorMode2.Default); return; }
        Vector2 target = cam.ScreenToWorldPoint(mouse.position.ReadValue());

        if (blocked) SetCursorMode(CursorMode2.Default);
        else SetCursorMode(Vector2.Distance(BodyCenter(), target) <= range ? CursorMode2.Aim : CursorMode2.AimFar);

        bool held = mouse.leftButton.isPressed;
        if (blocked) { if (held) needRelease = true; return; }
        if (!held) { needRelease = false; return; }
        if (needRelease || cooldown > 0f || pendingRelease) return;

        Fire(target);
    }

    // 적이 움직인 뒤에 원·표적 표시 위치를 맞춤
    private void LateUpdate() => UpdateRings();

    // 공격을 막아야 하는 상황
    public bool IsBlocked()
    {
        if (IsWindowBlocked()) return true;
        if (FindAnyObjectByType<TowerPreview>() != null) return true;                  // 타워를 들고 있음
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return true;   // 버튼 위
        return false;
    }

    // 창·연출 때문에 막힌 상황 (아이콘을 숨길지 판단할 때도 사용)
    private bool IsWindowBlocked()
    {
        if (Time.timeScale <= 0f || PauseManager.IsPaused) return true;              // 일시정지·팝업·일지·설정
        if (BossEntranceSequence.IsPlaying || StoryPrologue.IsPlaying) return true;    // 연출
        if (FindAnyObjectByType<StoryDialogue>() != null) return true;                 // 클릭으로 넘기는 대화창 (전투 중 자동 자막은 막지 않음)
        if (inventoryUI != null && inventoryUI.IsInventoryOpen) return true;
        if (craftUI != null && craftUI.craftPanel != null && craftUI.craftPanel.activeInHierarchy) return true;
        if (mapUI != null && mapUI.IsMapOpen) return true;
        if (settings != null && settings.IsOpen) return true;
        if (wave != null && wave.IsCleared) return true;
        return false;
    }

    private Vector2 BodyCenter()
    {
        // (던지는 동작 중에는 원래 그림이 잠깐 꺼지므로 그때는 겉모습 그림 기준)
        SpriteRenderer shown = playerSprite;
        if (playerSprite != null && !playerSprite.enabled && anim != null && anim.ThrowVisual != null) shown = anim.ThrowVisual;
        if (shown != null && shown.enabled) return shown.bounds.center;
        return body != null ? (Vector2)body.bounds.center : (Vector2)transform.position;
    }

    // 클릭 → 준비 동작 시작. windup 뒤에 Release()에서 실제로 던짐
    public void Fire(Vector2 target)
    {
        Vector2 dir = target - BodyCenter();
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        cooldown = fireInterval;
        pendingDir = dir;
        if (anim == null) anim = GetComponent<PlayerAnimation>();
        if (anim != null) anim.PlayThrow(dir, windup);
        if (windup <= 0f) Release();
        else { pendingRelease = true; releaseAt = Time.time + windup; }
    }

    private void Release()
    {
        pendingRelease = false;
        Vector2 dir = pendingDir;
        Vector2 origin = BodyCenter();
        Vector2 hand = origin + dir * handOffset;
        if (Physics2D.Linecast(origin, hand, wallMask).collider != null) hand = origin;   // 벽에 붙어 있으면 몸 가운데에서

        SpawnSmear(origin, dir);
        SpawnMuzzleFlash(hand, dir);

        var sr = NewSprite("PlayerShot", CapsuleSprite(), Color.white, hand, projectileScale, 5);
        shots.Add(new Shot { tr = sr.transform, dir = dir, spin = Random.value * 360f });

        if (fireSound != null)
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            audioSource.PlayOneShot(fireSound, fireVolume);
        }
    }

    // ───────── 탄: 빙글 도는 냉각 캡슐 + 서리 꼬리 ─────────
    private void UpdateShots()
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot s = shots[i];
            if (s.tr == null) { shots.RemoveAt(i); continue; }
            Vector2 from = s.tr.position;
            float step = projectileSpeed * Time.deltaTime;
            float left = range - s.travelled;                       // 사거리 끝을 넘지 않게
            if (step > left) step = Mathf.Max(0f, left);
            Vector2 to = from + s.dir * step;

            bool done = Physics2D.Linecast(from, to, wallMask).collider != null;   // 벽에 막힘
            if (!done)
            {
                // 이번 프레임에 지나간 길 전체를 검사 (렉으로 한 번에 많이 움직여도 적을 뚫고 지나가지 않게)
                Enemy enemy = FindHitAlong(from, s.dir, step);
                s.tr.position = to;
                s.travelled += step;
                if (enemy != null) { Hit(enemy, to); done = true; }
                else if (s.travelled >= range - 0.001f) { SpawnFizzle(to); done = true; }
            }
            else SpawnFizzle(from);

            if (!done)
            {
                // 45도씩 끊어서 돌림 (픽셀 그림이 뭉개지지 않게)
                s.spin += 900f * Time.deltaTime;
                s.tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Round(s.spin / 45f) * 45f);
                s.trailTimer -= Time.deltaTime;
                if (s.trailTimer <= 0f)
                {
                    s.trailTimer = 0.022f;
                    Vector2 jitter = Random.insideUnitCircle * 0.04f;
                    AddSpark("Frost", FrostSprite(), Color.Lerp(projectileColor, Color.white, Random.value * 0.5f),
                             to - s.dir * 0.08f + jitter, -s.dir * 0.4f, 1f, 0.2f, false, 0f, 4);
                }
            }

            if (done) { Destroy(s.tr.gameObject); shots.RemoveAt(i); }
            else shots[i] = s;
        }
    }

    private void Hit(Enemy enemy, Vector2 point)
    {
        bool boss = enemy.IsMidBoss || enemy.IsFinalBoss;
        float slow = slowAmount * (boss ? bossSlowMultiplier : 1f);
        if (slow > 0f && slowDuration > 0f)
        {
            enemy.ApplySlow(slow, slowDuration);
            TowerTargeting.MarkTarget(enemy, slowDuration);   // 타워에게 '이 적 먼저' 지시
            ShowRing(enemy);
            QuestManager.Instance?.RecordSlowShot(enemy);      // '냉각 캡슐로 적 맞히기' 퀘스트
        }
        SpawnImpact(point);
        if (damage > 0f) enemy.TakeDamage(boss ? damage * bossDamageMultiplier : damage);
    }

    // ───────── 맞는 순간: 얼음 결정 튀김 + 작은 서리 ─────────
    private void SpawnImpact(Vector2 point)
    {
        float baseAngle = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < 6; i++)
        {
            float a = baseAngle + i * Mathf.PI * 2f / 6f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            AddSpark("IceCrystal", CrystalSprite(), Color.Lerp(slowColor, Color.white, 0.35f), point,
                     dir * Random.Range(2.2f, 3.2f), 1f, SparkLife, false, Random.Range(-1, 2) * 90f, 6);
        }
        // 캡슐 금속 마개 조각
        for (int i = 0; i < 3; i++)
            AddSpark("CapsuleBit", FrostSprite(), new Color(0.7f, 0.74f, 0.8f), point,
                     Random.insideUnitCircle.normalized * Random.Range(1.5f, 2.4f), 1f, 0.3f, false, 0f, 6);
        for (int i = 0; i < 5; i++)
            AddSpark("Frost", FrostSprite(), slowColor, point + Random.insideUnitCircle * 0.1f,
                     Random.insideUnitCircle * 1.2f, 1f, 0.35f, false, 0f, 5);
        AddSpark("ImpactGlow", GlowSprite(), new Color(slowColor.r, slowColor.g, slowColor.b, 0.8f), point, Vector2.zero, 0.9f, 0.14f, true, 0f, 5);
    }

    // 사거리 끝·벽: 작게 부서짐
    private void SpawnFizzle(Vector2 point)
    {
        for (int i = 0; i < 3; i++)
            AddSpark("Frost", FrostSprite(), projectileColor, point, Random.insideUnitCircle * 1.4f, 1f, 0.22f, false, 0f, 4);
    }

    // ───────── 던지는 순간: 팔 휘두름 잔상 + 손에서 번쩍 ─────────
    private void SpawnSmear(Vector2 center, Vector2 dir)
    {
        var sr = NewSprite("ThrowSmear", SmearSprite(), new Color(0.85f, 0.97f, 1f, 0.9f), center, 1f, 4);
        float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        // 오른쪽으로 던지면 위에서 아래로, 왼쪽이면 반대로 휘두름 (위아래로 던질 때는 오른손 기준)
        float side = dir.x >= -0.05f ? 1f : -1f;
        if (side < 0f) sr.flipY = true;
        smears.Add(new Smear { tr = sr.transform, sr = sr, baseAngle = baseAngle, side = side });
        UpdateSmear(smears[smears.Count - 1]);
    }

    private void UpdateSmears()
    {
        for (int i = smears.Count - 1; i >= 0; i--)
        {
            Smear s = smears[i];
            if (s.tr == null) { smears.RemoveAt(i); continue; }
            s.age += Time.deltaTime;
            if (s.age >= SmearLife) { Destroy(s.tr.gameObject); smears.RemoveAt(i); continue; }
            UpdateSmear(s);
            smears[i] = s;
        }
    }

    private void UpdateSmear(Smear s)
    {
        float t = s.age / SmearLife;
        // 뒤에서 앞으로 쓸고 지나가며 흐려짐 (플레이어를 따라다님)
        s.tr.position = BodyCenter();
        s.tr.rotation = Quaternion.Euler(0f, 0f, s.baseAngle + s.side * Mathf.Lerp(55f, -10f, t));
        Color c = s.sr.color; c.a = 0.9f * (1f - t * t); s.sr.color = c;
    }

    private void SpawnMuzzleFlash(Vector2 hand, Vector2 dir)
    {
        AddSpark("ThrowFlash", GlowSprite(), Color.Lerp(projectileColor, Color.white, 0.6f), hand, dir * 0.6f, 0.55f, 0.1f, true, 0f, 6);
        float baseAngle = Mathf.Atan2(dir.y, dir.x);
        for (int i = -1; i <= 1; i++)
        {
            float a = baseAngle + i * 0.5f;
            AddSpark("ThrowSpark", FrostSprite(), Color.white, hand,
                     new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(2.5f, 3.5f), 1f, 0.16f, false, 0f, 6);
        }
    }

    private void AddSpark(string name, Sprite sprite, Color color, Vector2 pos, Vector2 vel, float size, float life, bool grow, float spin, int order)
    {
        var sr = NewSprite(name, sprite, color, pos, size, order);
        if (spin != 0f) sr.transform.rotation = Quaternion.Euler(0f, 0f, spin);
        sparks.Add(new Spark { tr = sr.transform, sr = sr, vel = vel, color = color, size = size, life = life, grow = grow, spin = spin });
    }

    private void UpdateSparks()
    {
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Spark s = sparks[i];
            if (s.tr == null) { sparks.RemoveAt(i); continue; }
            s.age += Time.deltaTime;
            float t = s.age / Mathf.Max(0.01f, s.life);
            if (t >= 1f) { Destroy(s.tr.gameObject); sparks.RemoveAt(i); continue; }
            s.tr.position += (Vector3)(s.vel * Time.deltaTime * (1f - t));
            if (s.grow) s.tr.localScale = Vector3.one * s.size * (1f + t * 0.8f);   // 번쩍임은 커지며 사라짐
            // 픽셀 조각은 크기를 바꾸지 않고 끝에서 깜빡이며 사라짐
            Color c = s.color;
            c.a = s.color.a * (s.grow ? 1f - t : (t < 0.6f ? 1f : (Mathf.Repeat(s.age * 30f, 2f) < 1f ? 1f - t : 0.2f)));
            s.sr.color = c;
            sparks[i] = s;
        }
    }

    // ───────── 둔화 중: 발밑 픽셀 원 + 머리 위 표적 표시 ─────────
    private void ShowRing(Enemy enemy)
    {
        if (!rings.TryGetValue(enemy, out Ring ring) || ring.sr == null)
        {
            var sr = NewSprite("SlowRing", RingSprite(), slowColor, enemy.transform.position, ringScale, 0);
            var mk = NewSprite("TargetMark", MarkerSprite(), slowColor, enemy.transform.position, 1f, 0);
            ring = new Ring { sr = sr, marker = mk };
            rings[enemy] = ring;
        }
        ring.duration = slowDuration;
        ring.until = Time.time + slowDuration;   // 다시 맞으면 시간만 갱신
    }

    private void UpdateRings()
    {
        ringRemove.Clear();
        foreach (var kv in rings)
        {
            Enemy e = kv.Key; Ring r = kv.Value;
            float left = r.until - Time.time;
            if (e == null || e.health <= 0 || r.sr == null || left <= 0f)
            {
                if (r.sr != null) Destroy(r.sr.gameObject);
                if (r.marker != null) Destroy(r.marker.gameObject);
                ringRemove.Add(e);
                continue;
            }
            // 적의 발밑 (충돌체 아래쪽) / 정렬은 적 그림 바로 아래
            var col = e.GetComponent<Collider2D>();
            Vector2 feet = col != null && col.enabled ? new Vector2(col.bounds.center.x, col.bounds.min.y) : (Vector2)e.transform.position;
            r.sr.transform.position = Snap(feet);
            var esr = e.GetComponentInChildren<SpriteRenderer>();
            if (esr != null) { r.sr.sortingLayerID = esr.sortingLayerID; r.sr.sortingOrder = esr.sortingOrder - 1; }

            // 머리 위 표적 표시: 통통 튀며 (픽셀 단위로 끊어서) 적을 따라감
            float top = esr != null ? esr.bounds.max.y : feet.y + 1f;
            float bob = Mathf.Round(Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 3f) / PixelsPerUnit;
            r.marker.transform.position = Snap(new Vector2(esr != null ? esr.bounds.center.x : feet.x, top + 0.14f + bob));
            if (esr != null) { r.marker.sortingLayerID = esr.sortingLayerID; r.marker.sortingOrder = esr.sortingOrder + 10; }

            // 끝나기 직전에는 깜빡이며 사라짐. 투명해진 유령은 표시도 숨김
            bool visible = e.IsTargetable && (left > 0.5f || Mathf.Repeat(left * 12f, 2f) < 1f);
            Color c = slowColor; c.a = visible ? 1f : 0f;
            r.sr.color = c;
            r.marker.color = c;
        }
        foreach (var e in ringRemove) rings.Remove(e);
    }

    private static Vector2 Snap(Vector2 p) =>
        new Vector2(Mathf.Round(p.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(p.y * PixelsPerUnit) / PixelsPerUnit);

    // ───────── 판정 ─────────
    // from에서 dir로 distance만큼 지나가며 처음 닿는 적
    private Enemy FindHitAlong(Vector2 from, Vector2 dir, float distance)
    {
        Enemy atStart = FindHit(from);   // 출발점에 이미 겹쳐 있는 적 (바로 붙은 적)
        if (atStart != null || distance <= 0f) return atStart;
        int n = Physics2D.CircleCastNonAlloc(from, hitRadius, dir, sweepHits, distance);
        Enemy best = null;
        float bestD = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            Enemy e = sweepHits[i].collider.GetComponentInParent<Enemy>();
            if (e == null || !e.IsTargetable) continue;
            if (sweepHits[i].distance < bestD) { bestD = sweepHits[i].distance; best = e; }
        }
        return best;
    }

    private Enemy FindHit(Vector2 pos)
    {
        int n = Physics2D.OverlapCircleNonAlloc(pos, hitRadius, hits);
        Enemy best = null;
        float bestD = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            Enemy e = hits[i].GetComponentInParent<Enemy>();
            if (e == null || !e.IsTargetable) continue;   // 투명해진 유령 등은 통과
            float d = ((Vector2)e.transform.position - pos).sqrMagnitude;
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    // ───────── 조준 커서 ─────────
    private enum CursorMode2 { Default, Aim, AimFar }
    private CursorMode2 cursorMode = CursorMode2.Default;
    private static Texture2D cursorAim, cursorFar;

    private void SetCursorMode(CursorMode2 mode)
    {
        if (!useCrosshair) mode = CursorMode2.Default;
        if (mode == cursorMode) return;
        cursorMode = mode;
        if (mode == CursorMode2.Default) { Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto); return; }
        Texture2D tex = mode == CursorMode2.Aim ? AimTexture() : FarTexture();
        Cursor.SetCursor(tex, new Vector2(tex.width / 2, tex.height / 2), CursorMode.Auto);
    }

    private static Texture2D AimTexture() { if (cursorAim == null) cursorAim = MakeCrosshair(false); return cursorAim; }
    private static Texture2D FarTexture() { if (cursorFar == null) cursorFar = MakeCrosshair(true); return cursorFar; }

    // 32x32 픽셀 조준점: 가운데 점 + 네 방향 눈금 (어두운 테두리). far = 사거리 밖(흐림)
    private static Texture2D MakeCrosshair(bool far)
    {
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[s * s];
        Color main = far ? new Color(0.62f, 0.7f, 0.78f, 0.55f) : new Color(0.5f, 0.86f, 1f, 1f);
        Color edge = far ? new Color(0.05f, 0.08f, 0.12f, 0.35f) : new Color(0.04f, 0.1f, 0.16f, 0.9f);
        bool[,] on = new bool[s, s];
        // 눈금: 가운데에서 5~11칸, 두께 2
        for (int d = 5; d <= 11; d++)
            for (int w = 15; w <= 16; w++)
            {
                on[w, 15 - d + 1] = on[w, 16 + d - 1] = true;   // 아래·위
                on[15 - d + 1, w] = on[16 + d - 1, w] = true;   // 왼쪽·오른쪽
            }
        for (int x = 15; x <= 16; x++) for (int y = 15; y <= 16; y++) on[x, y] = true;   // 가운데 점
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Color c = Color.clear;
                if (on[x, y]) c = main;
                else
                    for (int oy = -1; oy <= 1 && c.a == 0f; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (nx >= 0 && ny >= 0 && nx < s && ny < s && on[nx, ny]) { c = edge; break; }
                        }
                px[y * s + x] = c;
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // ───────── 그림 (모두 픽셀 스타일) ─────────
    private SpriteRenderer NewSprite(string name, Sprite sprite, Color color, Vector2 pos, float size, int orderOffset)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * size;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        if (playerSprite != null) { sr.sortingLayerID = playerSprite.sortingLayerID; sr.sortingOrder = playerSprite.sortingOrder + orderOffset; }
        return sr;
    }

    // 문자 그림으로 픽셀 스프라이트 만들기. 글자 → 색 (palette), '.' = 투명. 첫 줄이 맨 위
    private static Sprite FromRows(string[] rows, Dictionary<char, Color> palette)
    {
        int h = rows.Length, w = rows[0].Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char ch = rows[h - 1 - y][x];
                tex.SetPixel(x, y, palette.TryGetValue(ch, out Color c) ? c : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    private static readonly Dictionary<char, Color> Capsule = new Dictionary<char, Color>
    {
        { 'o', new Color(0.06f, 0.09f, 0.13f) },   // 테두리
        { 's', new Color(0.86f, 0.89f, 0.92f) },   // 금속 마개 (밝은 면)
        { 'g', new Color(0.6f, 0.64f, 0.7f) },     // 금속 마개 (중간)
        { 'k', new Color(0.38f, 0.41f, 0.47f) },   // 금속 마개 (어두운 면)
        { 'd', new Color(0.16f, 0.5f, 0.75f) },    // 냉각액 (어두운 면)
        { 'm', new Color(0.5f, 0.86f, 1f) },       // 냉각액 (중간)
        { 'l', new Color(0.86f, 0.97f, 1f) },      // 냉각액 (밝은 면)
        { 'w', Color.white },                      // 유리 반사광
    };
    private static readonly Dictionary<char, Color> White = new Dictionary<char, Color> { { 'w', Color.white }, { 'g', new Color(1f, 1f, 1f, 0.5f) } };

    // 냉각 캡슐 (탄): 왼쪽 금속 마개 + 오른쪽 유리 안에 빛나는 냉각액
    private static Sprite CapsuleSprite() => capsuleSprite != null ? capsuleSprite : capsuleSprite = FromRows(new[]
    {
        "..oooooooo..",
        ".ossgowlllo.",
        "ossggomllmmo",
        "ogggkommmddo",
        ".okkkoddddo.",
        "..oooooooo..",
    }, Capsule);

    // 서리 가루 (꼬리, 작은 튀김): 2x2
    private static Sprite FrostSprite() => frostSprite != null ? frostSprite : frostSprite = FromRows(new[] { "ww", "ww" }, White);

    // 얼음 결정 (맞을 때 튀김): 작은 + 모양
    private static Sprite CrystalSprite() => crystalSprite != null ? crystalSprite : crystalSprite = FromRows(new[]
    {
        ".w.",
        "www",
        ".w.",
    }, White);

    // 번쩍임: 각진 픽셀 원
    private static Sprite GlowSprite() => glowSprite != null ? glowSprite : glowSprite = FromRows(new[]
    {
        "..ggg..",
        ".gwwwg.",
        "gwwwwwg",
        "gwwwwwg",
        "gwwwwwg",
        ".gwwwg.",
        "..ggg..",
    }, White);

    // 발밑 원: 납작한 점선 타원 (1픽셀 두께)
    private static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int w = 34, h = 14;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        float rx = w / 2f - 1f, ry = h / 2f - 1f;
        for (int i = 0; i < 120; i++)
        {
            float a = i / 120f * Mathf.PI * 2f;
            int seg = Mathf.FloorToInt(i / 120f * 16f);
            if (seg % 2 == 1) continue;                       // 점선: 16칸 중 8칸만
            int x = Mathf.RoundToInt(w / 2f - 0.5f + Mathf.Cos(a) * rx);
            int y = Mathf.RoundToInt(h / 2f - 0.5f + Mathf.Sin(a) * ry);
            if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = Color.white;
        }
        tex.SetPixels(px);
        tex.Apply();
        return ringSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    // 머리 위 표적 표시: 아래를 가리키는 마름모 조준
    private static Sprite MarkerSprite() => markerSprite != null ? markerSprite : markerSprite = FromRows(new[]
    {
        "...w...",
        "..w.w..",
        ".w...w.",
        "w..w..w",
        ".w...w.",
        "..w.w..",
        "...w...",
        ".......",
        "..www..",
        "...w...",
    }, White);

    // 팔 휘두름 잔상: 오른쪽(+x)을 향한 초승달 (끝으로 갈수록 가늘고 흐림)
    private static Sprite SmearSprite()
    {
        if (smearSprite != null) return smearSprite;
        const int s = 28;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[s * s];
        float c = s / 2f - 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;          // -180~180, 0 = 오른쪽
                if (ang < -10f || ang > 110f) continue;                    // 위쪽에서 앞쪽으로 휘두른 호
                float along = Mathf.InverseLerp(110f, -10f, ang);          // 0 = 시작(뒤), 1 = 끝(앞)
                float thick = Mathf.Lerp(1f, 3.2f, along);                  // 앞쪽이 굵음
                if (d < 10.5f - thick || d > 10.5f) continue;
                float a = Mathf.Lerp(0.25f, 1f, along);
                px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Round(a * 3f) / 3f);   // 알파도 3단계로 (픽셀 느낌)
            }
        tex.SetPixels(px);
        tex.Apply();
        return smearSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

}
