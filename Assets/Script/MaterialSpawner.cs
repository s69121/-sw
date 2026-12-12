using System.Collections.Generic;
using UnityEngine;

// 재료 스폰 매니저
//   - 재료마다 "어느 구역에 스폰되는지"를 지정 (CityMap 구역 이름: 공장 / 공원 / 경찰서 / 연구소 ...)
//   - 구역 이름이 비어 있으면 맵 전체(공통)에 스폰
//   - 기본값: 모든 재료가 spawnInterval(60초)마다 spawnCount(2개)씩 생성
//   - 재료별로 overrideSettings를 켜면 그 재료만 쿨타임/개수를 따로 지정 가능
//   - 런타임에서도 MaterialSpawner.Instance.SetSpawnInterval(...) / SetSpawnCount(...) 로 변경 가능
//   - 벽(BuildingWall) / 맵 경계(MapBounds) 위나 감옥 안에는 스폰하지 않음
public class MaterialSpawner : MonoBehaviour
{
    public static MaterialSpawner Instance { get; private set; }

    [System.Serializable]
    public class SpawnRule
    {
        [Tooltip("인스펙터 표시용 이름")]
        public string label;
        public GameObject prefab;

        [Tooltip("CityMap 구역 이름 (공장 / 공원 / 경찰서 / 연구소). 비우면 맵 전체(공통)")]
        public string zoneName;

        [Tooltip("같은 이름의 구역이 여러 개일 때 사용할 순서 (0부터 시작)")]
        [Min(0)] public int zoneIndex;

        [Tooltip("체크하면 건물 안에서 출입구로부터 가장 먼 안쪽(위험한 곳)에만 스폰")]
        public bool dangerousOnly = true;

        [Tooltip("체크하면 아래 쿨타임/개수를 이 재료에만 사용 (해제 시 매니저 공통값 사용)")]
        public bool overrideSettings;
        [Min(0.1f)] public float interval = 60f;
        [Min(0)] public int count = 2;

        [Tooltip("이 재료가 맵에 동시에 존재할 수 있는 최대 개수 (0 = 제한 없음)")]
        [Min(0)] public int maxAlive = 0;

        [System.NonSerialized] public float timer;
        [System.NonSerialized] public float bonusTimer;
        [System.NonSerialized] public readonly List<GameObject> alive = new List<GameObject>();
    }

    [Header("공통 스폰 설정 (모든 재료 기본값)")]
    [Tooltip("몇 초마다 생성할지 (기본 60초 = 1분)")]
    [Min(0.1f)] public float spawnInterval = 60f;
    [Tooltip("한 번에 재료당 몇 개 생성할지")]
    [Min(0)] public int spawnCount = 2;
    [Tooltip("게임 시작 시 즉시 한 번 생성할지")]
    public bool spawnOnStart = true;
    [Tooltip("맵 전체 재료 최대 개수 (0 = 제한 없음)")]
    [Min(0)] public int maxTotalMaterials = 0;

    [Header("재료별 스폰 구역")]
    public List<SpawnRule> rules = new List<SpawnRule>();

    [Header("위험한 곳 스폰")]
    [Tooltip("건물 내부 칸 중 출입구에서 먼 순서로 상위 몇 %를 '위험한 곳'으로 볼지 (0.3 = 가장 깊은 30%)")]
    [Range(0.05f, 1f)] public float dangerTopPercent = 0.3f;

    [Header("위치 검사")]
    [Tooltip("이 레이어 충돌체 위에는 스폰하지 않음")]
    public LayerMask blockedLayers;
    [Tooltip("이 구역 안에는 스폰하지 않음")]
    public string[] excludedZones = { "감옥" };
    public float clearanceRadius = 0.35f;
    public int maxPositionTries = 30;

    [Header("CityMap이 없을 때 사용할 스폰 범위 (Spawner 위치 기준)")]
    public Vector2 fallbackAreaSize = new Vector2(30f, 30f);

    private void Awake()
    {
        Instance = this;
        if (blockedLayers.value == 0)
            blockedLayers = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (spawnOnStart)
            foreach (SpawnRule rule in rules) SpawnBatch(rule);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        foreach (SpawnRule rule in rules)
        {
            rule.timer += dt;
            float interval = GetInterval(rule);
            var siege = PortalSiegeManager.Instance;
            if (siege && siege.TryGetBonus(rule.zoneName, out Vector2 center, out float radius, out float rate))
            {
                rule.bonusTimer += dt * (rate - 1f);
                if (rule.bonusTimer >= interval)
                {
                    rule.bonusTimer -= interval;
                    SpawnBatch(rule, center, radius);
                }
            }
            else rule.bonusTimer = 0f;
            if (rule.timer >= interval)
            {
                rule.timer -= interval;
                SpawnBatch(rule);
            }
        }
    }

    // ----- 개발자용 API -----
    public float GetInterval(SpawnRule rule) => rule.overrideSettings ? rule.interval : spawnInterval;
    public int GetCount(SpawnRule rule) => rule.overrideSettings ? rule.count : spawnCount;

    // 모든 재료 공통 쿨타임 변경
    public void SetSpawnInterval(float seconds) => spawnInterval = Mathf.Max(0.1f, seconds);
    // 모든 재료 공통 생성 개수 변경
    public void SetSpawnCount(int count) => spawnCount = Mathf.Max(0, count);

    // 특정 재료(프리팹 이름 또는 label)만 쿨타임/개수 변경
    public bool SetRuleSettings(string materialName, float seconds, int count)
    {
        SpawnRule rule = FindRule(materialName);
        if (rule == null) return false;
        rule.overrideSettings = true;
        rule.interval = Mathf.Max(0.1f, seconds);
        rule.count = Mathf.Max(0, count);
        return true;
    }

    // 특정 재료를 다시 공통값 사용으로 되돌림
    public bool ClearRuleOverride(string materialName)
    {
        SpawnRule rule = FindRule(materialName);
        if (rule == null) return false;
        rule.overrideSettings = false;
        return true;
    }

    // 모든 재료를 지금 즉시 한 번 생성 (타이머 초기화)
    public void SpawnAllNow()
    {
        foreach (SpawnRule rule in rules)
        {
            rule.timer = 0f;
            SpawnBatch(rule);
        }
    }

    public SpawnRule FindRule(string materialName)
    {
        foreach (SpawnRule rule in rules)
        {
            if (rule.label == materialName) return rule;
            if (rule.prefab != null && rule.prefab.name == materialName) return rule;
        }
        return null;
    }

    // ----- 스폰 -----
    private void SpawnBatch(SpawnRule rule, Vector2? center = null, float radius = 0f)
    {
        if (rule.prefab == null) return;
        rule.alive.RemoveAll(go => go == null);

        int count = GetCount(rule);
        for (int i = 0; i < count; i++)
        {
            if (rule.maxAlive > 0 && rule.alive.Count >= rule.maxAlive) return;
            if (maxTotalMaterials > 0 && TotalAlive() >= maxTotalMaterials) return;

            Vector2 pos;
            bool found = center.HasValue ? TryNearPortal(rule, center.Value, radius, out pos)
                : rule.dangerousOnly && rule.zoneIndex == 0 && !string.IsNullOrEmpty(rule.zoneName)
                ? TryFindDangerousPosition(rule.zoneName, out pos) || TryFindPosition(rule, out pos)
                : TryFindPosition(rule, out pos);
            if (!found) continue;
            GameObject go = Instantiate(rule.prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity);
            rule.alive.Add(go);
        }
    }

    public void SpawnPortalBonus(string zone, Vector2 center, float radius)
    {
        foreach (SpawnRule rule in rules)
            if (rule.zoneName == zone) SpawnBatch(rule, center, radius);
    }

    private bool TryNearPortal(SpawnRule rule, Vector2 center, float radius, out Vector2 pos)
    {
        var map = CityMap.Instance;
        Rect? area = GetArea(map, rule.zoneName, rule.zoneIndex);
        pos = center;
        for (int i = 0; i < maxPositionTries; i++)
        {
            pos = center + Random.insideUnitCircle * radius;
            if (area.HasValue && area.Value.Contains(pos) && IsValidPosition(map, pos) &&
                EnemyNavigator.CanReach(pos, center)) return true;
        }
        return false;
    }

    private int TotalAlive()
    {
        int total = 0;
        foreach (SpawnRule rule in rules)
        {
            rule.alive.RemoveAll(go => go == null);
            total += rule.alive.Count;
        }
        return total;
    }

    private bool TryFindPosition(SpawnRule rule, out Vector2 pos)
    {
        Rect? area = GetArea(CityMap.Instance, rule.zoneName, rule.zoneIndex);
        if (area.HasValue) return TryFindPosition(area.Value, out pos);
        pos = default;
        return false;
    }

    private bool TryFindPosition(Rect area, out Vector2 pos)
    {
        CityMap map = CityMap.Instance;
        for (int t = 0; t < maxPositionTries; t++)
        {
            pos = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
            if (IsValidPosition(map, pos)) return true;
        }
        pos = default;
        return false;
    }

    // 건물 내부에서 출입구로부터 가장 먼 칸들(상위 dangerTopPercent) 중 하나
    private bool TryFindDangerousPosition(string zoneName, out Vector2 pos)
    {
        pos = default;
        BuildingLayout.Building b = BuildingLayout.Get(zoneName);
        if (b == null || b.cellsByDepth.Count == 0) return false;

        int pool = Mathf.Clamp(Mathf.CeilToInt(b.cellsByDepth.Count * dangerTopPercent), 1, b.cellsByDepth.Count);
        CityMap map = CityMap.Instance;
        for (int t = 0; t < maxPositionTries; t++)
        {
            Vector2 c = BuildingLayout.CenterOf(b.cellsByDepth[Random.Range(0, pool)]);
            pos = c + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f));
            if (IsValidPosition(map, pos)) return true;
        }
        return false;
    }

    private Rect? GetArea(CityMap map, string zoneName, int zoneIndex)
    {
        if (map == null)
        {
            if (zoneIndex > 0) return null;
            return new Rect((Vector2)transform.position - fallbackAreaSize * 0.5f, fallbackAreaSize);
        }

        if (!string.IsNullOrEmpty(zoneName))
        {
            int index = 0;
            foreach (CityMap.Zone z in map.zones)
                if (z.name == zoneName && index++ == zoneIndex) return z.rect;
            if (zoneIndex > 0) return null;
            Debug.LogWarning($"[MaterialSpawner] 구역 '{zoneName}' 을 CityMap에서 찾지 못해 맵 전체에 스폰합니다.");
        }
        return map.Bounds;
    }

    private bool IsValidPosition(CityMap map, Vector2 pos)
    {
        if (Physics2D.OverlapCircle(pos, clearanceRadius, blockedLayers) != null) return false;

        if (map != null && excludedZones != null)
        {
            foreach (CityMap.Zone z in map.zones)
            {
                if (!z.rect.Contains(pos)) continue;
                foreach (string ex in excludedZones)
                    if (z.name == ex) return false;
            }
        }
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (CityMap.Instance != null || FindAnyObjectByType<CityMap>() != null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, new Vector3(fallbackAreaSize.x, fallbackAreaSize.y, 0f));
    }
}
