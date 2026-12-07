using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 플레이어 둔화탄 (표적 지시)
//   - 왼쪽 클릭(꾹 누르면 연사) → 마우스 방향으로 짧은 사거리의 둔화탄 발사
//   - 역할: 처치는 타워가. 플레이어는 맞힌 적을 느리게 하고 '먼저 쏠 표적'으로 지시함
//     → 맞은 적(파란 원)을 주변 타워가 먼저 공격 (TowerTargeting 참고)
//     (기본 피해 0. 피해가 0이면 스켈레톤의 '맞은 횟수' 체력도 깎이지 않음)
//   - 둔화는 겹치지 않고 시간만 갱신됨. 보스는 둔화가 약하게 걸림
//   - 맞는 순간 파란 튀김, 둔화 중에는 발밑에 파란 원
//   - 타워를 들고 있을 때, 창이 열려 있을 때, 대화창·연출 중에는 쏘지 않음
//   - 끄려면 Player의 이 컴포넌트를 끄거나 지우면 됨 (다른 스크립트는 이 파일을 모름)
public class PlayerAttack : MonoBehaviour
{
    [Header("둔화")]
    [InspectorName("둔화량 (0.5 = 50% 느려짐)"), Range(0f, 1f)] public float slowAmount = 0.5f;
    [InspectorName("둔화 시간(초)"), Min(0f)] public float slowDuration = 2.5f;
    [InspectorName("보스 둔화 배율 (0.5 = 절반만)"), Range(0f, 1f)] public float bossSlowMultiplier = 0.5f;

    [Header("공격")]
    [InspectorName("한 발 피해 (0 = 처치는 타워만)"), Min(0f)] public float damage = 0f;
    [InspectorName("발사 간격(초)"), Min(0.05f)] public float fireInterval = 0.5f;
    [InspectorName("사거리"), Min(0.5f)] public float range = 4.5f;
    [InspectorName("탄 속도"), Min(1f)] public float projectileSpeed = 14f;
    [InspectorName("명중 판정 반지름"), Min(0.05f)] public float hitRadius = 0.35f;
    [InspectorName("보스 피해 배율"), Range(0f, 1f)] public float bossDamageMultiplier = 0.25f;

    [Header("모양")]
    [InspectorName("탄 크기")] public float projectileSize = 0.22f;
    [InspectorName("탄 색")] public Color projectileColor = new Color(0.55f, 0.85f, 1f);
    [InspectorName("둔화 표시 색")] public Color slowColor = new Color(0.35f, 0.7f, 1f);
    [InspectorName("발밑 원 크기")] public float ringSize = 0.9f;
    [InspectorName("손 위치 (몸 가운데에서 거리)"), Min(0f)] public float handOffset = 0.28f;
    [InspectorName("발사 소리")] public AudioClip fireSound;
    [InspectorName("소리 크기"), Range(0f, 1f)] public float fireVolume = 0.35f;

    private struct Shot { public Transform tr; public Vector2 dir; public float travelled; }
    private struct Spark { public Transform tr; public SpriteRenderer sr; public Vector2 vel; public float age; public Color color; public float size; public float life; public bool grow; }
    private class Ring { public SpriteRenderer sr; public float until; public float duration; }

    private readonly List<Shot> shots = new List<Shot>();
    private readonly List<Spark> sparks = new List<Spark>();
    private readonly Dictionary<Enemy, Ring> rings = new Dictionary<Enemy, Ring>();
    private readonly List<Enemy> ringRemove = new List<Enemy>();
    private readonly Collider2D[] hits = new Collider2D[16];
    private readonly RaycastHit2D[] sweepHits = new RaycastHit2D[16];
    private const float SparkLife = 0.25f;

    private float cooldown;
    private bool needRelease;   // 막혀 있던 동안 누른 클릭이 그대로 발사되지 않게
    private int wallMask;
    private Collider2D body;
    private SpriteRenderer playerSprite;
    private static Sprite dotSprite, ringSprite;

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
        foreach (var r in rings.Values) if (r.sr != null) Destroy(r.sr.gameObject);
        shots.Clear(); sparks.Clear(); rings.Clear();
    }

    private void Update()
    {
        UpdateShots();
        UpdateSparks();
        cooldown -= Time.deltaTime;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        bool held = mouse.leftButton.isPressed;

        if (IsBlocked()) { if (held) needRelease = true; return; }
        if (!held) { needRelease = false; return; }
        if (needRelease || cooldown > 0f) return;

        Camera cam = Camera.main;
        if (cam == null) return;
        Vector2 target = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        Fire(target);
    }

    // 적이 움직인 뒤에 원 위치를 맞춤
    private void LateUpdate() => UpdateRings();

    // 공격을 막아야 하는 상황
    public bool IsBlocked()
    {
        if (Time.timeScale <= 0f || PauseManager.IsPaused) return true;              // 일시정지·팝업·일지·설정
        if (BossEntranceSequence.IsPlaying || StoryPrologue.IsPlaying) return true;    // 연출
        if (FindAnyObjectByType<StoryDialogue>() != null) return true;                 // 클릭으로 넘기는 대화창 (전투 중 자동 자막은 막지 않음)
        if (FindAnyObjectByType<TowerPreview>() != null) return true;                  // 타워를 들고 있음
        if (inventoryUI != null && inventoryUI.IsInventoryOpen) return true;
        if (craftUI != null && craftUI.craftPanel != null && craftUI.craftPanel.activeInHierarchy) return true;
        if (mapUI != null && mapUI.IsMapOpen) return true;
        if (settings != null && settings.IsOpen) return true;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return true;   // 버튼 위
        if (wave != null && wave.IsCleared) return true;
        return false;
    }

    public void Fire(Vector2 target)
    {
        // 탄은 플레이어 몸 가운데에서 나감 (충돌체는 발 부분만 있음)
        // (던지는 동작 중에는 원래 그림이 잠깐 꺼지므로 그때는 겉모습 그림 기준)
        SpriteRenderer shown = playerSprite != null && !playerSprite.enabled ? anim?.ThrowVisual : playerSprite;
        Vector2 origin = shown != null ? (Vector2)shown.bounds.center
            : body != null ? (Vector2)body.bounds.center : (Vector2)transform.position;
        Vector2 dir = target - origin;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        cooldown = fireInterval;

        // 던지는 동작 + 손 위치(몸 가운데에서 겨눈 쪽으로 조금)에서 번쩍
        if (anim == null) anim = GetComponent<PlayerAnimation>();
        if (anim != null) anim.PlayThrow(dir);
        Vector2 hand = origin + dir * handOffset;
        if (Physics2D.Linecast(origin, hand, wallMask).collider != null) hand = origin;   // 벽에 붙어 있으면 몸 가운데에서
        SpawnMuzzleFlash(hand, dir);

        var sr = NewSprite("PlayerShot", DotSprite(), projectileColor, hand, projectileSize, 5);
        shots.Add(new Shot { tr = sr.transform, dir = dir });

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

    // ───────── 탄 ─────────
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
                else if (s.travelled >= range - 0.001f) done = true;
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
            QuestManager.Instance?.RecordSlowShot(enemy);      // '둔화탄으로 적 맞히기' 퀘스트
        }
        SpawnSparks(point, slowColor);
        if (damage > 0f) enemy.TakeDamage(boss ? damage * bossDamageMultiplier : damage);
    }

    // ───────── 맞는 순간: 파란 튀김 ─────────
    private void SpawnSparks(Vector2 point, Color color)
    {
        const int count = 7;
        float baseAngle = Random.value * Mathf.PI * 2f;
        for (int i = 0; i < count; i++)
        {
            float a = baseAngle + i * Mathf.PI * 2f / count;
            float speed = Random.Range(2.2f, 3.4f);
            var sr = NewSprite("SlowSpark", DotSprite(), color, point, projectileSize * 0.6f, 6);
            sparks.Add(new Spark { tr = sr.transform, sr = sr, vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, color = color,
                                   size = projectileSize * 0.6f, life = SparkLife });
        }
    }

    // ───────── 쏘는 순간: 손에서 번쩍 + 앞쪽으로 작은 튀김 ─────────
    private void SpawnMuzzleFlash(Vector2 hand, Vector2 dir)
    {
        Color glow = Color.Lerp(projectileColor, Color.white, 0.5f);
        var flash = NewSprite("ThrowFlash", DotSprite(), glow, hand, projectileSize * 1.1f, 6);
        sparks.Add(new Spark { tr = flash.transform, sr = flash, vel = dir * 0.6f, color = glow,
                               size = projectileSize * 1.1f, life = 0.1f, grow = true });
        float baseAngle = Mathf.Atan2(dir.y, dir.x);
        for (int i = -1; i <= 1; i++)
        {
            float a = baseAngle + i * 0.45f;
            var sr = NewSprite("ThrowSpark", DotSprite(), projectileColor, hand, projectileSize * 0.45f, 6);
            sparks.Add(new Spark { tr = sr.transform, sr = sr, vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(2.5f, 3.5f),
                                   color = projectileColor, size = projectileSize * 0.45f, life = 0.16f });
        }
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
            s.tr.localScale = Vector3.one * s.size * (s.grow ? 1f + t * 0.6f : 1f - t * 0.5f);   // 번쩍임은 커지며 사라짐
            Color c = s.color; c.a = 1f - t; s.sr.color = c;
            sparks[i] = s;
        }
    }

    // ───────── 둔화 중: 발밑 파란 원 ─────────
    private void ShowRing(Enemy enemy)
    {
        if (!rings.TryGetValue(enemy, out Ring ring) || ring.sr == null)
        {
            var sr = NewSprite("SlowRing", RingSprite(), slowColor, enemy.transform.position, ringSize, 0);
            ring = new Ring { sr = sr };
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
                ringRemove.Add(e);
                continue;
            }
            // 적의 발밑 (충돌체 아래쪽) / 정렬은 적 그림 바로 아래
            var col = e.GetComponent<Collider2D>();
            Vector2 feet = col != null && col.enabled ? new Vector2(col.bounds.center.x, col.bounds.min.y) : (Vector2)e.transform.position;
            r.sr.transform.position = feet;
            var esr = e.GetComponentInChildren<SpriteRenderer>();
            if (esr != null) { r.sr.sortingLayerID = esr.sortingLayerID; r.sr.sortingOrder = esr.sortingOrder - 1; }

            // 천천히 깜빡이고, 끝나기 직전에는 흐려짐. 투명해진 유령은 원도 숨김
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 10f);
            float fade = Mathf.Clamp01(left / 0.4f);
            Color c = slowColor; c.a = e.IsTargetable ? pulse * fade : 0f;
            r.sr.color = c;
        }
        foreach (var e in ringRemove) rings.Remove(e);
    }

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

    // ───────── 그림 ─────────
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

    private static Sprite DotSprite()
    {
        if (dotSprite != null) return dotSprite;
        dotSprite = MakeSprite(16, (d, r) => Mathf.Clamp01(r - d));
        return dotSprite;
    }

    // 납작한 타원 고리 (바닥에 깔린 느낌)
    private static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        ringSprite = MakeSprite(64, (d, r) => Mathf.Clamp01(1f - Mathf.Abs(d - r * 0.8f) / (r * 0.2f)), 0.5f);
        return ringSprite;
    }

    private static Sprite MakeSprite(int size, System.Func<float, float, float> alpha, float squashY = 1f)
    {
        int h = Mathf.Max(2, Mathf.RoundToInt(size * squashY));
        var tex = new Texture2D(size, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float r = size / 2f - 0.5f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < size; x++)
            {
                float dy = (y - (h / 2f - 0.5f)) / squashY;
                float d = Mathf.Sqrt((x - r) * (x - r) + dy * dy);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(d, r)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, h), new Vector2(0.5f, 0.5f), size);
    }
}
