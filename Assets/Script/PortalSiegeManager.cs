using System.Collections.Generic;
using UnityEngine;

public sealed class PortalSiegeManager : MonoBehaviour
{
    [System.Serializable]
    public class Group
    {
        [InspectorName("일반 적 또는 중간보스")] public Enemy prefab;
        [InspectorName("수량"), Min(1)] public int count = 1;
    }

    [System.Serializable]
    public class Area
    {
        [InspectorName("경계 범위")] public Rect bounds;
        [InspectorName("클리어 보상 설계도"), Tooltip("경계 해제 시 포탈 위치에 떨어질 청사진 프리팹입니다. 비워 두면 드롭하지 않습니다.")]
        public ItemPickup blueprintDrop;
        [InspectorName("2단계 출현 순서")] public Group[] groups = new Group[0];
        [InspectorName("출현 간격 (초)"), Min(0.1f)] public float interval = 1.5f;
        [InspectorName("출현 반경"), Min(3)] public float radius = 9;
        [InspectorName("재료 생성 배율"), Min(1)] public float materialRate = 3;
        [InspectorName("재료 생성 반경"), Min(1)] public float materialRadius = 6;

        [System.NonSerialized] public string zone;
        [System.NonSerialized] public PortalManager.Portal spawner;
        public Enemy portal => spawner?.Target;
        [System.NonSerialized] public LineRenderer edge;
        [System.NonSerialized] public bool cleared;

        public Area(float x, float y) => bounds = new Rect(x, y, 28, 28);

        public Vector2 Clamp(Vector2 p, float inset) => new Vector2(
            Mathf.Clamp(p.x, bounds.xMin + inset, bounds.xMax - inset),
            Mathf.Clamp(p.y, bounds.yMin + inset, bounds.yMax - inset));
    }

    public static PortalSiegeManager Instance { get; private set; }
    public bool IsBoundaryLocked => current != null;
    public bool IsSecondStage => second;
    // maybeFinal: 들어간 포탈은 파괴 전까지 웨이브와 상관없이 적을 내보냄 (PortalManager가 사용)
    public bool IsDefending(Enemy portal) => current != null && !second && current.portal == portal;

    // ── 퀘스트(QuestManager 포탈 안정화)·대사 연결용 ──
    // 구역 진입(경계 잠김) / 포탈 파괴(2단계 시작) / 습격 종료(안정화 완료, 경계 해제). 인자 = 구역 이름
    public static event System.Action<string> AreaEntered, PortalDestroyed, AreaStabilized;
    public string ActiveZone => current?.zone;
    public int RemainingAttackers => upcoming.Count + attackers.Count;
    public int TotalPortals { get; private set; }
    public int DestroyedPortals { get; private set; }

    private Area Find(string zone)
    {
        if (areas == null) return null;
        foreach (Area area in areas) if (area.zone == zone) return area;
        return null;
    }

    public bool HasArea(string zone) => Find(zone) != null;
    public bool IsAreaCleared(string zone) => Find(zone)?.cleared ?? false;
    public Transform PortalOf(string zone) => Find(zone)?.portal ? Find(zone).portal.transform : null;
    public bool IsPortalAlive(string zone)
    {
        Enemy portal = Find(zone)?.portal;
        return portal && portal.health > 0 && !portal.CombatEnded;
    }

    // 2단계 습격에 나오는 중간보스 (설정 순서대로, 같은 보스가 여러 마리면 그만큼)
    public List<Enemy> BossesOf(string zone)
    {
        var list = new List<Enemy>();
        Area area = Find(zone);
        if (area?.groups == null) return list;
        foreach (Group group in area.groups)
            if (group != null && group.prefab && group.prefab.IsMidBoss)
                for (int i = 0; i < group.count; i++) list.Add(group.prefab);
        return list;
    }

    // Only block approaches from outside the active boundary. Use the enemy's
    // existing clearance if the boundary closes while it is already touching it.
    public static bool BlocksEnemyEntry(Vector2 from, Vector2 to, float radius)
    {
        var area = Instance ? Instance.current : null;
        if (area == null || area.bounds.Contains(from)) return false;
        if (area.bounds.Contains(to)) return true;

        float before = (from - area.Clamp(from, 0)).sqrMagnitude;
        float after = (to - area.Clamp(to, 0)).sqrMagnitude;
        return after < radius * radius && after < before;
    }
    public PortalManager portals;
    // maybeFinal의 퀘스트 연결 스위치. 지금은 AreaEntered/AreaStabilized 이벤트로 QuestManager가 직접 처리하므로
    // 값만 남겨 둠 (켜도 중복으로 세지 않음)
    [SerializeField] private bool trackZoneProgress;
    public bool TracksZone(string zone) => trackZoneProgress && current != null && current.zone == zone;
    [InspectorName("경찰서")] public Area police = new Area(34, -62);
    [InspectorName("공장")] public Area factory = new Area(-62, 2);
    [InspectorName("연구소")] public Area lab = new Area(34, 34);

    private Area[] areas;
    private Area nearby, current;
    private Material lineMaterial;
    private readonly Queue<Enemy> upcoming = new Queue<Enemy>();
    private readonly List<Enemy> attackers = new List<Enemy>();
    private float nextSpawn, messageUntil;
    private bool second;
    private float defenseProgress;
    private WaveSystem waves;
    private Transform siegePlayer;

    public string Status => current == null
        ? (Time.time < messageUntil ? "전투 완료 · 경계 해제" : null)
        : second ? $"{current.zone} 2단계 · 남은 적 {upcoming.Count + attackers.Count} · 재료 ×{current.materialRate}"
                 : $"{current.zone} 1단계 · 포탈을 파괴하세요";

    private void Start()
    {
        if (!portals) return;
        waves = FindFirstObjectByType<WaveSystem>(FindObjectsInactive.Include);
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        areas = new[] { police, factory, lab };
        Setup(police, "경찰서", portals.police);
        Setup(factory, "공장", portals.factory);
        Setup(lab, "연구소", portals.lab);
        Instance = this;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEvents() => AreaEntered = PortalDestroyed = AreaStabilized = null;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (lineMaterial) Destroy(lineMaterial);
    }

    private void Setup(Area area, string zone, PortalManager.Portal spawner)
    {
        area.zone = zone;
        area.spawner = spawner;
        Enemy portal = area.portal;
        if (!portal) { area.cleared = true; return; }
        TotalPortals++;
        portal.enabled = false;
        portal.GetComponent<Collider2D>().enabled = false;
        portal.PortalBroken += BeginSiege;
        var edge = new GameObject(zone + " 경계").AddComponent<LineRenderer>();
        edge.transform.SetParent(transform, false);
        edge.sharedMaterial = lineMaterial;
        edge.sortingOrder = 3000;
        edge.widthMultiplier = 0.14f;
        edge.startColor = edge.endColor = new Color(1, 0.3f, 0.12f, 0.9f);
        edge.loop = true;
        edge.positionCount = 4;
        Rect b = area.bounds;
        edge.SetPositions(new Vector3[] { b.min, new Vector2(b.xMax,b.yMin), b.max, new Vector2(b.xMin,b.yMax) });
        area.edge = edge;
    }

    private bool CanStartSiege => current == null &&
        !(SurvivalTimeManager.Instance && SurvivalTimeManager.Instance.IsFinished) &&
        !(waves && waves.FinalBossSpawned);

    public bool TryGetBoundary(Vector2 p, out string zone)
    {
        zone = null;
        nearby = null;
        if (!CanStartSiege) return false;
        foreach (Area area in areas)
        {
            if (area.cleared || Vector2.Distance(p, area.Clamp(p, 0)) > 1.5f) continue;
            nearby = area;
            zone = area.zone;
            return true;
        }
        return false;
    }

    public bool Enter(PlayerMovement player)
    {
        if (!CanStartSiege || nearby == null || nearby.cleared) return false;
        Vector2 point = nearby.Clamp(player.transform.position, 1);
        if (!player.TryEnterPortalArea(point)) return false;
        current = nearby;
        siegePlayer = player.transform;
        current.portal.enabled = true;
        current.portal.GetComponent<Collider2D>().enabled = true;
        current.edge.startColor = current.edge.endColor = Color.red;
        AreaEntered?.Invoke(current.zone);
        return true;
    }

    public Vector2 Restrict(Vector2 from, Vector2 to)
    {
        const float margin = 0.4f;
        if (current != null) return current.Clamp(to, margin);
        foreach (Area area in areas)
        {
            if (area.cleared) continue;
            Rect b = area.bounds;
            b.min -= Vector2.one * margin;
            b.max += Vector2.one * margin;
            if (!b.Contains(to)) continue;
            if (from.x <= b.xMin) to.x = b.xMin;
            else if (from.x >= b.xMax) to.x = b.xMax;
            else if (from.y <= b.yMin) to.y = b.yMin;
            else if (from.y >= b.yMax) to.y = b.yMax;
            else
            {
                // Recover even if contact with another body pushed the player past the margin.
                float dx = Mathf.Min(from.x - b.xMin, b.xMax - from.x);
                float dy = Mathf.Min(from.y - b.yMin, b.yMax - from.y);
                if (dx < dy) to.x = from.x < b.center.x ? b.xMin : b.xMax;
                else to.y = from.y < b.center.y ? b.yMin : b.yMax;
            }
        }
        return to;
    }

    private void BeginSiege()
    {
        DestroyedPortals++;
        second = true;
        defenseProgress = 0f;
        current.portal.BeginPortalDefense();
        foreach (Group group in current.groups)
        {
            if (group == null || !group.prefab || group.prefab.IsFinalBoss ||
                !group.prefab.gameObject.activeSelf || group.prefab.gameObject.scene.IsValid()) continue;
            for (int i = 0; i < group.count; i++) upcoming.Enqueue(group.prefab);
        }
        nextSpawn = Time.time;
        if (current.materialRate > 1 && upcoming.Count > 0 && MaterialSpawner.Instance)
            MaterialSpawner.Instance.SpawnPortalBonus(current.zone, current.portal.transform.position, current.materialRadius);
        PortalDestroyed?.Invoke(current.zone);
    }

    public bool TryGetBonus(string zone, out Vector2 center, out float radius, out float rate)
    {
        center = default;
        radius = rate = 0;
        if (!second || current.zone != zone) return false;
        center = current.portal.transform.position;
        radius = current.materialRadius;
        rate = current.materialRate;
        return true;
    }

    private void Update()
    {
        if (current == null || !siegePlayer || Time.deltaTime <= 0 || BossEntranceSequence.IsPlaying ||
            (waves && (waves.IsGameOver || waves.IsCleared))) return;
        if (!second)
        {
            current.spawner.Tick(siegePlayer);
            return;
        }
        int remaining = upcoming.Count + attackers.Count;
        int defeated = attackers.RemoveAll(e => !e || e.health <= 0);
        if (defeated > 0)
        {
            // 추가 소환 시에도 이미 채운 게이지는 유지하고 남은 부분만 나눈다.
            defenseProgress += (1f - defenseProgress) * defeated / remaining;
            current.portal.SetPortalProgress(defenseProgress);
        }
        if (upcoming.Count > 0)
        {
            if (Time.time < nextSpawn) return;
            Enemy prefab = upcoming.Dequeue();
            Enemy unit = Instantiate(prefab, SpawnPoint(), Quaternion.identity);
            unit.QuestSourcePrefab = prefab.gameObject;
            unit.SetChaseTarget(siegePlayer);
            unit.RallyPoint = current.portal.transform;
            // Keep this force independent of the normal wave's end-of-night cleanup.
            unit.TrackSummon = attackers.Add;
            attackers.Add(unit);
            nextSpawn = Time.time + current.interval;

            if (unit.IsMidBoss && unit.TryGetComponent(out MidBossEffects effects) && effects.showEntrance)
            {
                BossEntranceSequence sequence = GetComponent<BossEntranceSequence>();
                if (sequence == null) sequence = gameObject.AddComponent<BossEntranceSequence>();
                StartCoroutine(sequence.Play(unit, effects));
            }
        }
        else if (attackers.Count == 0)
        {
            second = false;
            current.cleared = true;
            current.portal.StabilizePortal();
            current.edge.enabled = false;
            if (current.blueprintDrop)
                Instantiate(current.blueprintDrop, current.portal.transform.position, Quaternion.identity);
            string zone = current.zone;
            current = null;
            siegePlayer = null;
            messageUntil = Time.time + 3;
            AreaStabilized?.Invoke(zone);
        }
    }

    private Vector2 SpawnPoint()
    {
        Vector2 center = current.portal.transform.position;
        int walls = LayerMask.GetMask("BuildingWall", "MapBounds");
        for (int i = 0; i < 40; i++)
        {
            Vector2 p = center + Random.insideUnitCircle.normalized * Random.Range(3f, current.radius);
            if (current.Clamp(p, 1) != p || Physics2D.OverlapCircle(p, 0.65f, walls)) continue;
            if (EnemyNavigator.CanReach(p, center)) return p;
        }
        return center;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        foreach (var area in new[] { police, factory, lab })
            Gizmos.DrawWireCube(area.bounds.center, area.bounds.size);
    }
}
