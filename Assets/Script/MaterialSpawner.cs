using System.Collections.Generic;
using UnityEngine;

// 재료 자동 생성
// - 구역별 생성 규칙(rules)이 있으면: 재료마다 지정한 CityMap 구역(공원/공장/경찰서/연구소 등) 안에서 생성.
//   구역 이름을 비우면 맵 전체 어디서나 생성. 등장 비율(weight)대로 무작위 선택.
// - 규칙이 비어 있으면 예전 방식: materialPrefabs를 Spawner 위치 기준 spawnAreaSize 범위에 생성.
// - 벽/울타리/맵 경계 위와 닫힌 감옥 안에는 생성하지 않음.
public class MaterialSpawner : MonoBehaviour
{
    [System.Serializable]
    public class MaterialSpawnRule
    {
        public GameObject prefab;
        [Tooltip("생성 구역 이름 (CityMap 구역: 공원, 공장, 경찰서, 연구소, 주차장, 야적장). 비우면 맵 전체 어디서나")]
        public string zoneName;
        [Min(0f), Tooltip("등장 비율. 클수록 자주 나옴")]
        public float weight = 1f;
    }

    [Header("구역별 생성 규칙 (비어 있으면 아래 예전 방식 사용)")]
    public List<MaterialSpawnRule> rules = new List<MaterialSpawnRule>();

    [Header("생성할 재료 프리팹 (예전 방식)")]
    public GameObject[] materialPrefabs;

    [Header("생성 범위 (예전 방식, Spawner 위치 기준)")]
    public Vector2 spawnAreaSize = new Vector2(20f, 15f);

    [Header("생성 설정")]
    public float spawnInterval = 3f;
    public int maxMaterials = 30;
    public int startSpawnCount = 10;

    [Tooltip("재료가 벽에 겹치는지 검사할 반지름")]
    [Min(0.05f)] public float clearRadius = 0.35f;

    private const string JailZone = "감옥";
    private const int PositionTries = 20;

    private readonly List<GameObject> spawnedMaterials = new List<GameObject>();
    private readonly HashSet<string> warnedZones = new HashSet<string>();
    private float spawnTimer;
    private int wallMask = -1;

    void Start()
    {
        // 게임 시작 시 재료 생성
        for (int i = 0; i < startSpawnCount; i++)
        {
            SpawnMaterial();
        }
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;

            SpawnMaterial();
        }
    }

    void SpawnMaterial()
    {
        // 획득하거나 파괴된 재료 제거
        spawnedMaterials.RemoveAll(item => item == null);

        if (spawnedMaterials.Count >= maxMaterials)
            return;

        GameObject prefab;
        Vector3 spawnPosition;
        bool found = HasRules() ? PickByRule(out prefab, out spawnPosition) : PickLegacy(out prefab, out spawnPosition);
        if (!found || prefab == null)
            return;

        // 재료 생성
        GameObject material = Instantiate(prefab, spawnPosition, Quaternion.identity);

        spawnedMaterials.Add(material);
    }

    private bool HasRules()
    {
        foreach (MaterialSpawnRule rule in rules)
            if (rule != null && rule.prefab != null && rule.weight > 0f) return true;
        return false;
    }

    // 구역별 규칙: 등장 비율로 재료를 고르고, 그 재료의 구역 안에서 빈 자리를 찾음
    private bool PickByRule(out GameObject prefab, out Vector3 position)
    {
        prefab = null;
        position = Vector3.zero;

        float total = 0f;
        foreach (MaterialSpawnRule rule in rules)
            if (rule != null && rule.prefab != null && rule.weight > 0f) total += rule.weight;

        float roll = Random.Range(0f, total);
        MaterialSpawnRule chosen = null;
        foreach (MaterialSpawnRule rule in rules)
        {
            if (rule == null || rule.prefab == null || rule.weight <= 0f) continue;
            chosen = rule;
            if (roll < rule.weight) break;
            roll -= rule.weight;
        }
        if (chosen == null) return false;

        if (!TryGetArea(chosen.zoneName, out Rect area)) return false;
        if (!TryFindFreeSpot(area, chosen.zoneName, out position)) return false;
        prefab = chosen.prefab;
        return true;
    }

    // 생성 범위: 구역 이름이 있으면 그 구역(테두리 1칸 안쪽), 없으면 맵 전체(테두리 1칸 안쪽)
    private bool TryGetArea(string zoneName, out Rect area)
    {
        area = default;
        CityMap map = CityMap.Instance;
        if (map == null)
        {
            // 도시 맵이 없으면 예전 범위 사용
            area = new Rect((Vector2)transform.position - spawnAreaSize / 2f, spawnAreaSize);
            return true;
        }

        if (string.IsNullOrEmpty(zoneName))
        {
            area = Shrink(map.Bounds, 1f);
            return true;
        }

        foreach (CityMap.Zone zone in map.zones)
        {
            if (zone.name != zoneName) continue;
            area = Shrink(zone.rect, 1f);
            return true;
        }

        if (warnedZones.Add(zoneName))
            Debug.LogWarning($"[MaterialSpawner] '{zoneName}' 구역이 맵에 없습니다. 이 구역의 재료는 생성되지 않습니다.");
        return false;
    }

    private bool TryFindFreeSpot(Rect area, string zoneName, out Vector3 position)
    {
        if (wallMask < 0) wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        CityMap map = CityMap.Instance;
        for (int i = 0; i < PositionTries; i++)
        {
            Vector2 p = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
            if (wallMask != 0 && Physics2D.OverlapCircle(p, clearRadius, wallMask) != null) continue;
            if (map != null && zoneName != JailZone && InZone(map, JailZone, p)) continue; // 닫힌 감옥 안 제외
            position = new Vector3(p.x, p.y, 0f);
            return true;
        }
        position = Vector3.zero;
        return false;
    }

    private static bool InZone(CityMap map, string zoneName, Vector2 p)
    {
        foreach (CityMap.Zone zone in map.zones)
            if (zone.name == zoneName && zone.rect.Contains(p)) return true;
        return false;
    }

    private static Rect Shrink(Rect r, float margin)
    {
        return Rect.MinMaxRect(r.xMin + margin, r.yMin + margin, r.xMax - margin, r.yMax - margin);
    }

    // 예전 방식: Spawner 위치 기준 사각형 범위에 랜덤 재료
    private bool PickLegacy(out GameObject prefab, out Vector3 position)
    {
        prefab = null;
        position = Vector3.zero;
        if (materialPrefabs == null || materialPrefabs.Length == 0)
            return false;

        // 랜덤 재료 선택
        prefab = materialPrefabs[Random.Range(0, materialPrefabs.Length)];

        // 랜덤 좌표 계산
        float randomX = Random.Range(-spawnAreaSize.x / 2f, spawnAreaSize.x / 2f);
        float randomY = Random.Range(-spawnAreaSize.y / 2f, spawnAreaSize.y / 2f);
        position = transform.position + new Vector3(randomX, randomY, 0f);
        return prefab != null;
    }

    // Scene 뷰에서 생성 범위 표시
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        CityMap map = CityMap.Instance != null ? CityMap.Instance : FindAnyObjectByType<CityMap>();
        if (!HasRules() || map == null)
        {
            Gizmos.DrawWireCube(transform.position, new Vector3(spawnAreaSize.x, spawnAreaSize.y, 0f));
            return;
        }
        foreach (MaterialSpawnRule rule in rules)
        {
            if (rule == null || string.IsNullOrEmpty(rule.zoneName)) continue;
            foreach (CityMap.Zone zone in map.zones)
                if (zone.name == rule.zoneName)
                    Gizmos.DrawWireCube(zone.rect.center, zone.rect.size);
        }
    }
}
