using System.Collections.Generic;
using System.Text;
using UnityEngine;

// 밸런스 테스트용 자동 플레이 봇 (개발 전용. 씬에 넣지 말고 테스트 스크립트에서 붙여서 사용)
//   - 재료를 주우러 다니고(가까운 순, 걸어서 가는 거리 기준), 적이 가까우면 도망치고,
//     적이 몰리거나 타워를 지을 재료가 모이면 거점(home)으로 돌아가 타워를 짓고 버팀
//   - 웨이브별 소요 시간 / 받은 피해 / 최대 적 수 / 지은 타워를 기록 (Report())
public class AutoPlayBot : MonoBehaviour
{
    public ItemData[] towerBlueprints;
    // 거점: 광장 분수대 주변. 분수대를 반지름 kiteRadius로 돌면서 적을 타워 사거리로 끌고 다님
    public Vector2 home = new Vector2(-15.5f, -15.5f);
    public float kiteRadius = 4.2f;
    public Vector2[] towerSlots;
    private float kiteAngle;
    private HashSet<ItemData> useful;
    public float kiteSeconds = 8f;
    private float kiteUntil, kiteCooldownUntil;
    public float dangerRadius = 2.6f;
    public int crowdToRetreat = 4;
    public float realMaxHealth = 100f;
    public float desiredTimeScale = 1f;

    private Rigidbody2D rb;
    private Collider2D col;
    private Vector2 Feet => col != null ? (Vector2)col.bounds.center : rb.position;
    private Vector2 FeetOffset => Feet - rb.position;
    private PlayerHealth hp;
    private float speed = 3.5f;
    private WaveSystem waves;

    // 격자
    private Vector2 origin;
    private int gw, gh;
    private bool[] walk;
    private int[] dist, parent, queue;
    private int wallMask;

    // 상태
    private Vector2 goal;
    private List<Vector2> path = new List<Vector2>();
    private float nextReplan, nextCraft;
    private string mode = "collect";
    private float lastHp;

    // 기록
    private readonly StringBuilder log = new StringBuilder();
    private int curWave = -1;
    private float waveStart, waveDamage, totalDamage, deathTime = -1f;
    private int peakAlive, towersBuilt, itemsBefore;
    private readonly Dictionary<string, int> built = new Dictionary<string, int>();
    private readonly Dictionary<string, float> damageBy = new Dictionary<string, float>();
    private float virtualHp, lastHitTime = -999f, waveMinHp = float.MaxValue;
    private int deaths;
    private readonly List<GameObject> myTowers = new List<GameObject>();

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        var mv = GetComponent<PlayerMovement>();
        if (mv != null)
        {
            var f = typeof(PlayerMovement).GetField("moveSpeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) speed = (float)f.GetValue(mv);
            mv.enabled = false;
        }
        hp = GetComponent<PlayerHealth>();
        // 실제 체력(realMaxHealth)을 넘는 피해도 계산하려고 체력을 크게 잡음
        var mf = typeof(PlayerHealth).GetField("maxHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var cf = typeof(PlayerHealth).GetField("currentHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (hp != null && mf != null && cf != null) { realMaxHealth = (float)mf.GetValue(hp); mf.SetValue(hp, 100000f); cf.SetValue(hp, 100000f); }
        lastHp = hp != null ? hp.CurrentHealth : 0f;
        virtualHp = realMaxHealth;
        waves = FindAnyObjectByType<WaveSystem>();
        wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        BuildGrid();
        if (towerSlots == null || towerSlots.Length == 0) towerSlots = DefaultSlots();
        Enemy.PlayerHit += OnHit;
        log.AppendLine($"[Bot] start t={Time.time:F0} speed={speed} realHP={realMaxHealth}");
    }

    // 분수대(3x3) 바로 옆 링(반지름 2.3)에 타워 → 분수대를 도는 플레이어(반지름 4.2)를 쫓는 적이 사거리 안을 지나감
    private void OnDestroy() { Enemy.PlayerHit -= OnHit; }

    private void OnHit(Enemy e, float dmg)
    {
        string key = e != null ? e.name.Replace("(Clone)", "") : "?";
        damageBy.TryGetValue(key, out float v); damageBy[key] = v + dmg;
    }

    private Vector2[] DefaultSlots()
    {
        var list = new List<Vector2>();
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f + Mathf.PI / 8f;
            list.Add(home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.4f);
        }
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            list.Add(home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.2f);
        }
        return list.ToArray();
    }

    // ===================== 격자 / 길찾기 =====================
    private void BuildGrid()
    {
        CityMap map = CityMap.Instance;
        origin = map.min;
        gw = Mathf.CeilToInt(map.max.x - map.min.x);
        gh = Mathf.CeilToInt(map.max.y - map.min.y);
        walk = new bool[gw * gh]; dist = new int[gw * gh]; parent = new int[gw * gh]; queue = new int[gw * gh];
        for (int y = 0; y < gh; y++)
            for (int x = 0; x < gw; x++)
                walk[x + y * gw] = Physics2D.OverlapBox(new Vector2(origin.x + x + 0.5f, origin.y + y + 0.5f), new Vector2(0.9f, 0.9f), 0f, wallMask) == null;
    }

    private int Cell(Vector2 p)
    {
        int x = Mathf.FloorToInt(p.x - origin.x), y = Mathf.FloorToInt(p.y - origin.y);
        if (x < 0 || y < 0 || x >= gw || y >= gh) return -1;
        return x + y * gw;
    }

    private Vector2 Center(int c) => new Vector2(origin.x + c % gw + 0.5f, origin.y + c / gw + 0.5f);

    private void Flood(Vector2 from)
    {
        for (int i = 0; i < dist.Length; i++) dist[i] = -1;
        int s = Cell(from);
        if (s < 0) return;
        if (!walk[s])
        {
            // 근처 열린 칸에서 시작
            int sx = s % gw, sy = s / gw;
            for (int r = 1; r < 3 && !walk[s]; r++)
                for (int oy = -r; oy <= r; oy++)
                    for (int ox = -r; ox <= r; ox++)
                    {
                        int x = sx + ox, y = sy + oy;
                        if (x >= 0 && y >= 0 && x < gw && y < gh && walk[x + y * gw]) { s = x + y * gw; goto found; }
                    }
            return;
        }
    found:
        int head = 0, tail = 0;
        dist[s] = 0; parent[s] = -1; queue[tail++] = s;
        while (head < tail)
        {
            int c = queue[head++];
            int cx = c % gw, cy = c / gw;
            for (int d = 0; d < 4; d++)
            {
                int nx = cx + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = cy + (d == 2 ? 1 : d == 3 ? -1 : 0);
                if (nx < 0 || ny < 0 || nx >= gw || ny >= gh) continue;
                int n = nx + ny * gw;
                if (!walk[n] || dist[n] >= 0) continue;
                dist[n] = dist[c] + 1; parent[n] = c; queue[tail++] = n;
            }
        }
    }

    private void PathTo(int target)
    {
        path.Clear();
        if (target < 0 || dist[target] < 0) return;
        for (int c = target; c >= 0; c = parent[c]) path.Add(Center(c));
        path.Reverse();
    }

    // ===================== 판단 =====================
    private void Update()
    {
        Record();
        // PauseManager가 일시정지 해제 때 timeScale을 1로 되돌리므로 다시 적용
        if (!PauseManager.IsPaused && !Mathf.Approximately(Time.timeScale, desiredTimeScale)) Time.timeScale = desiredTimeScale;
        if (waves != null && waves.IsCleared) return;

        if (Time.time >= nextCraft) { nextCraft = Time.time + 0.5f; TryCraft(); }
        if (Time.time >= nextReplan) { nextReplan = Time.time + 0.4f; Replan(); }
    }

    private int TowersAlive() { myTowers.RemoveAll(t => t == null); return myTowers.Count; }

    private void Replan()
    {
        Vector2 me = Feet;
        int crowd = 0;
        float nearest = float.MaxValue;
        foreach (var e in FindObjectsByType<Enemy>())
        {
            if (e.health <= 0) continue;
            float d = Vector2.Distance(e.transform.position, me);
            nearest = Mathf.Min(nearest, d);
            if (d < 9f) crowd++;
        }

        bool canAfford = NextAffordable() != null;
        bool haveTowers = TowersAlive() > 0;
        bool atHome = Vector2.Distance(me, home) < kiteRadius + 2f;
        // 사람처럼 플레이: 평소엔 쫓기면서 재료를 줍고, 타워 재료가 모이면 거점으로 돌아와 설치.
        // 거점에 적을 끌고 왔으면 잠깐(kiteSeconds) 분수대를 돌며 타워로 잡고, 다시 주우러 나감
        if (canAfford) mode = "home";
        else if (haveTowers && atHome && nearest < 7f && Time.time >= kiteCooldownUntil)
        {
            if (mode != "kite") kiteUntil = Time.time + kiteSeconds;
            mode = Time.time < kiteUntil ? "kite" : "collect";
            if (mode == "collect") kiteCooldownUntil = Time.time + 12f;
        }
        else mode = "collect";

        Flood(me);
        if (mode == "home") { PathTo(Cell(home + Vector2.down * kiteRadius)); return; }
        if (mode == "kite")
        {
            if (!atHome) { PathTo(Cell(home + (me - home).normalized * kiteRadius)); return; }
            path.Clear();
            return;
        }

        // 가장 가까운 재료 (걸어서)
        int best = -1, bestD = int.MaxValue;
        if (useful == null)
        {
            useful = new HashSet<ItemData>();
            foreach (var bp in towerBlueprints)
                if (bp != null && bp.requiredMaterials != null)
                    foreach (var m in bp.requiredMaterials) if (m.item != null) useful.Add(m.item);
        }
        foreach (var item in FindObjectsByType<ItemPickup>())
        {
            if (item.itemData != null && !useful.Contains(item.itemData)) continue;   // 레시피에 안 쓰는 재료는 무시
            int c = Cell(item.transform.position);
            if (c < 0 || dist[c] < 0) continue;
            // 적이 몰려 있는 재료는 피함
            int near = 0;
            foreach (var e in FindObjectsByType<Enemy>())
                if (e.health > 0 && Vector2.Distance(e.transform.position, item.transform.position) < 4f) near++;
            int d = dist[c] + near * 25 + Mathf.RoundToInt(Vector2.Distance(item.transform.position, home) * 0.5f);
            if (d < bestD) { bestD = d; best = c; }
        }
        if (best >= 0) PathTo(best); else PathTo(Cell(home));
    }

    private void FixedUpdate()
    {
        if (waves != null && waves.IsCleared) { rb.linearVelocity = Vector2.zero; return; }
        Vector2 me = Feet;

        // 위협: 가까운 적에게서 도망 (집 방향 약간 선호)
        Vector2 flee = Vector2.zero;
        int threats = 0;
        foreach (var e in FindObjectsByType<Enemy>())
        {
            if (e.health <= 0) continue;
            Vector2 d = me - (Vector2)e.transform.position;
            float m = d.magnitude;
            if (m < dangerRadius && m > 0.01f) { flee += d / (m * m); threats++; }
        }

        Vector2 dir;
        if (mode == "kite" && path.Count == 0)
        {
            // 분수대 주위를 반시계로 돌기: 목표 = 현재 각도 + 35도 지점 (반지름 유지)
            Vector2 rel = me - home;
            kiteAngle = Mathf.Atan2(rel.y, rel.x) + 0.6f;
            Vector2 target = home + new Vector2(Mathf.Cos(kiteAngle), Mathf.Sin(kiteAngle)) * kiteRadius;
            Vector2 want = (target - me).normalized;
            if (threats > 0) want = (want * 1.5f + flee.normalized).normalized;   // 앞을 막은 적은 비켜감
            dir = BestOpenDirection(want);
        }
        else
        {
            // 적은 몸으로 막지 못하므로 목표로 계속 가되, 앞을 가로막는 적만 옆으로 비켜감 (플레이어가 모든 적보다 빠름)
            Vector2 goalDir = FollowPath(me);
            if (goalDir == Vector2.zero) dir = threats > 0 ? BestOpenDirection(flee.normalized) : Vector2.zero;
            else
            {
                Vector2 avoid = Vector2.zero;
                foreach (var e in FindObjectsByType<Enemy>())
                {
                    if (e.health <= 0) continue;
                    Vector2 d = (Vector2)e.transform.position - me;
                    float m = d.magnitude;
                    if (m > 2.5f || m < 0.01f || Vector2.Dot(d / m, goalDir) < 0.3f) continue;
                    Vector2 side = new Vector2(-goalDir.y, goalDir.x);
                    avoid += (Vector2.Dot(side, d) > 0 ? -side : side) / m;
                }
                Vector2 want = avoid == Vector2.zero ? goalDir : (goalDir * 1.5f + avoid.normalized * 0.8f).normalized;
                dir = avoid == Vector2.zero ? goalDir : BestOpenDirection(want);
            }
        }
        rb.MovePosition(rb.position + Slide(dir * speed * Time.fixedDeltaTime));
    }

    // 벽에 막히면 x만 / y만 움직여서 모서리를 미끄러지듯 돌아감
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[4];
    private ContactFilter2D wallFilter;
    private bool filterReady;

    private bool Blocked(Vector2 step)
    {
        if (step.sqrMagnitude < 1e-8f) return false;
        if (!filterReady) { wallFilter = new ContactFilter2D(); wallFilter.SetLayerMask(wallMask); wallFilter.useTriggers = false; filterReady = true; }
        return rb.Cast(step.normalized, wallFilter, castHits, step.magnitude + 0.02f) > 0;
    }

    private Vector2 Slide(Vector2 step)
    {
        if (!Blocked(step)) return step;
        Vector2 sx = new Vector2(step.x, 0f), sy = new Vector2(0f, step.y);
        bool bx = Mathf.Abs(step.x) < 1e-5f || Blocked(sx), by = Mathf.Abs(step.y) < 1e-5f || Blocked(sy);
        if (!bx && (by || Mathf.Abs(step.x) >= Mathf.Abs(step.y))) return sx.normalized * step.magnitude;
        if (!by) return sy.normalized * step.magnitude;
        // 양쪽 다 막히면 수직 방향으로 비켜봄
        Vector2 perp = new Vector2(-step.y, step.x);
        if (!Blocked(perp)) return perp;
        if (!Blocked(-perp)) return -perp;
        return Vector2.zero;
    }

    private Vector2 lastProgressPos;
    private float lastProgressTime;

    private Vector2 FollowPath(Vector2 me)
    {
        // 도착한 점은 버림 (벽에 붙어 정확히 못 닿는 경우가 있어 넉넉하게)
        while (path.Count > 0 && Vector2.Distance(me, path[0]) < 0.4f) path.RemoveAt(0);
        if (path.Count == 0) return Vector2.zero;

        // 0.6초 동안 거의 못 움직였으면 첫 점을 건너뜀
        if ((me - lastProgressPos).sqrMagnitude > 0.04f) { lastProgressPos = me; lastProgressTime = Time.time; }
        else if (Time.time - lastProgressTime > 0.6f)
        {
            lastProgressTime = Time.time;
            path.RemoveAt(0);
            if (path.Count == 0) return Vector2.zero;
        }

        // 직선으로 보이는 가장 먼 경로 점
        int pick = 0;
        for (int i = Mathf.Min(path.Count - 1, 12); i > 0; i--)
        {
            Vector2 d = path[i] - me;
            if (Physics2D.CircleCast(me, 0.36f, d.normalized, d.magnitude, wallMask).collider == null) { pick = i; break; }
        }
        return (path[pick] - me).normalized;
    }

    private Vector2 BestOpenDirection(Vector2 want)
    {
        Vector2 best = want; float bestScore = float.MinValue;
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            if (Physics2D.CircleCast(Feet, 0.36f, d, 0.8f, wallMask).collider != null) continue;
            float s = Vector2.Dot(d, want);
            if (s > bestScore) { bestScore = s; best = d; }
        }
        return bestScore == float.MinValue ? Vector2.zero : best;
    }

    // ===================== 제작 / 설치 =====================
    private static readonly string[] Priority = { "GalaxyTower", "DiaTower", "GoldTower", "minigun", "BladeTower", "IronTower", "CopperTower" };

    private ItemData NextAffordable()
    {
        if (towerBlueprints == null || InventoryManager.Instance == null) return null;
        bool bossAlive = false;
        foreach (var e in FindObjectsByType<Enemy>()) if (e.IsMidBoss || e.IsFinalBoss) bossAlive = true;
        foreach (string name in Priority)
        {
            ItemData bp = System.Array.Find(towerBlueprints, b => b != null && b.itemName == name);
            if (bp == null || bp.towerPrefab == null) continue;
            if (name == "GalaxyTower" && !bossAlive) continue;               // 은하 타워는 보스용으로 아낌
            if (name == "CopperTower" && TowersAlive() >= 2) continue;       // 구리 타워(시간 지나면 사라짐)는 초반에만
            if (CanAfford(bp)) return bp;
        }
        return null;
    }

    private bool CanAfford(ItemData bp)
    {
        if (bp.requiredMaterials == null) return false;
        foreach (var m in bp.requiredMaterials)
            if (m.item == null || InventoryManager.Instance.GetItemCount(m.item) < m.amount) return false;
        return true;
    }

    private void TryCraft()
    {
        if (Vector2.Distance(Feet, home) > kiteRadius + 3f) return;   // 거점 근처에서만 설치
        ItemData bp = NextAffordable();
        if (bp == null) return;
        Vector2? slot = FreeSlot();
        if (slot == null) return;
        foreach (var m in bp.requiredMaterials) InventoryManager.Instance.RemoveItem(m.item, m.amount);
        GameObject t = Instantiate(bp.towerPrefab, slot.Value, Quaternion.identity);
        myTowers.Add(t);
        towersBuilt++;
        built.TryGetValue(bp.itemName, out int n); built[bp.itemName] = n + 1;
        log.AppendLine($"  t={Time.time:F0} W{(waves ? waves.CurrentWave : 0)} build {bp.itemName} (alive towers {TowersAlive()})");
    }

    private Vector2? FreeSlot()
    {
        foreach (var s in towerSlots)
        {
            bool taken = false;
            foreach (var t in myTowers) if (t != null && Vector2.Distance(t.transform.position, s) < 0.8f) taken = true;
            if (!taken) return s;
        }
        return null;
    }

    // ===================== 기록 =====================
    private void Record()
    {
        if (hp != null)
        {
            float cur = hp.CurrentHealth;
            if (cur < lastHp)
            {
                float dmg = lastHp - cur;
                waveDamage += dmg; totalDamage += dmg;
                virtualHp -= dmg;
                lastHitTime = Time.time;
            }
            else if (Time.time - lastHitTime >= hp.RegenDelay)
                virtualHp = Mathf.Min(realMaxHealth, virtualHp + hp.RegenPerSecond * Time.deltaTime);
            lastHp = cur;
            waveMinHp = Mathf.Min(waveMinHp, virtualHp);
            if (virtualHp <= 0f)
            {
                deaths++;
                if (deathTime < 0f) deathTime = Time.time;
                log.AppendLine($"  !! DIED t={Time.time:F0} W{(waves ? waves.CurrentWave : 0)}");
                virtualHp = realMaxHealth;   // 측정을 계속하려고 가상으로 부활
            }
        }
        if (waves == null) return;
        peakAlive = Mathf.Max(peakAlive, waves.AliveCount);
        int wv = waves.CurrentWave;
        if (wv != curWave)
        {
            if (curWave >= 0) FlushWave();
            curWave = wv; waveStart = Time.time; waveDamage = 0f; peakAlive = 0;
        }
    }

    private void FlushWave()
    {
        log.AppendLine($"[W{curWave}] {waveStart:F0}s→{Time.time:F0}s ({Time.time - waveStart:F0}s) damage={waveDamage:F0} minHP={waveMinHp:F0}/{realMaxHealth:F0} deaths={deaths} peakAlive={peakAlive}");
        waveMinHp = virtualHp;
        log.Append($"     ");
        log.AppendLine($"[W{curWave}] towersAlive={TowersAlive()} totalDamage={totalDamage:F0} by: " +
            string.Join(", ", System.Linq.Enumerable.Select(damageBy, kv => kv.Key + "=" + kv.Value.ToString("F0"))));
        damageBy.Clear();
    }

    public string Report()
    {
        var sb = new StringBuilder(log.ToString());
        sb.AppendLine("  current wave damage by: " + string.Join(", ", System.Linq.Enumerable.Select(damageBy, kv => kv.Key + "=" + kv.Value.ToString("F0"))));
        sb.AppendLine($"[now] t={Time.time:F0} wave={(waves ? waves.CurrentWave : 0)} waveElapsed={(waves ? waves.WaveElapsed : 0):F0} inBreak={(waves ? waves.InBreak : false)} alive={(waves ? waves.AliveCount : 0)} waveDamage={waveDamage:F0} totalDamage={totalDamage:F0} cleared={(waves ? waves.IsCleared : false)}");
        sb.AppendLine($"  virtualHP now={virtualHp:F0} waveMin={waveMinHp:F0} deaths={deaths}");
        sb.AppendLine($"  first death(realHP {realMaxHealth}, regen {hp.RegenPerSecond}/s after {hp.RegenDelay}s) at {(deathTime < 0 ? "-" : deathTime.ToString("F0") + "s")}, towers built {towersBuilt}: " + string.Join(", ", System.Linq.Enumerable.Select(built, kv => kv.Key + "x" + kv.Value)) + $", alive {TowersAlive()}, mode={mode}");
        return sb.ToString();
    }
}
