using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// 건물(공장 / 공원 / 경찰서 / 연구소) 구조 분석 (런타임에 한 번 계산해서 캐시)
//   - 출입구: BuildingWalls 타일맵에서 충돌체가 없는 타일(문/게이트)들을 이웃끼리 묶은 것
//   - 내부 칸: 구역 안에서 벽/문을 지나지 않고는 바깥과 이어지지 않는 칸
//   - 깊이: 가장 가까운 출입구에서 걸어서 몇 칸인지 (클수록 위험한 곳 = 막다른 안쪽)
public static class BuildingLayout
{
    public class Entrance
    {
        public Vector2 center;        // 문 칸들의 중앙 (월드)
        public Vector2 outward;       // 바깥쪽 방향 (단위 벡터)
        public Vector2 size;          // 문 칸들을 덮는 크기 (월드)
        public List<Vector2Int> cells = new List<Vector2Int>();
    }

    public class Building
    {
        public string name;
        public Rect rect;
        public List<Entrance> entrances = new List<Entrance>();
        public HashSet<Vector2Int> interior = new HashSet<Vector2Int>();
        public Dictionary<Vector2Int, int> depth = new Dictionary<Vector2Int, int>();
        public int maxDepth;
        // 깊이 내림차순 정렬된 내부 칸 (위험한 곳 고르기용)
        public List<Vector2Int> cellsByDepth = new List<Vector2Int>();
    }

    private static CityMap cachedMap;
    private static Vector2 origin;
    private static readonly Dictionary<string, Building> buildings = new Dictionary<string, Building>();
    private static Tilemap wallTilemap;
    private static Tilemap groundTilemap;
    private static int wallMask;
    private static readonly HashSet<Vector2Int> wallEnclosedCells = new HashSet<Vector2Int>();
    private static bool wallEnclosedCellsBuilt;

    // 플레이 시작마다 초기화 (도메인 리로드를 꺼둔 프로젝트라 이전 플레이의 캐시가 남음)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        cachedMap = null;
        wallTilemap = null;
        groundTilemap = null;
        buildings.Clear();
        wallEnclosedCells.Clear();
        wallEnclosedCellsBuilt = false;
    }

    public static Building Get(string zoneName)
    {
        if (!Ensure() || string.IsNullOrEmpty(zoneName)) return null;
        if (buildings.TryGetValue(zoneName, out Building b)) return b;
        b = Build(zoneName);
        buildings[zoneName] = b;
        return b;
    }

    public static Vector2Int CellOf(Vector2 world)
    {
        Ensure();
        return new Vector2Int(Mathf.FloorToInt(world.x - origin.x), Mathf.FloorToInt(world.y - origin.y));
    }

    public static Vector2 CenterOf(Vector2Int cell)
    {
        Ensure();
        return new Vector2(origin.x + cell.x + 0.5f, origin.y + cell.y + 0.5f);
    }

    // 이 위치가 건물 내부(문 안쪽)인지
    public static bool IsInside(Building b, Vector2 world)
    {
        return b != null && b.interior.Contains(CellOf(world));
    }

    // 전용 건물 바닥 타일과 벽으로 완전히 둘러싸인 공간을 모두 스폰 금지로 취급함.
    public static bool IsInsideAnyWallEnclosedSpace(Vector2 world)
    {
        if (!Ensure()) return false;
        Vector3Int groundCell = groundTilemap != null
            ? groundTilemap.WorldToCell(world)
            : Vector3Int.zero;
        TileBase floor = groundTilemap != null ? groundTilemap.GetTile(groundCell) : null;
        if (floor != null && floor.name.StartsWith("floor_")) return true;

        BuildWallEnclosedCells();
        Vector2Int cell = CellOf(world);
        return wallEnclosedCells.Contains(cell) || IsWallTile(cell);
    }

    private static bool Ensure()
    {
        CityMap map = CityMap.Instance;
        if (map == null) return false;
        // ReferenceEquals: 이전 플레이의 파괴된 CityMap과 새 CityMap은 InstanceID가 같아 == 로는 구분이 안 됨
        if (ReferenceEquals(map, cachedMap) && wallTilemap != null) return true;

        cachedMap = map;
        origin = map.min;
        buildings.Clear();
        wallEnclosedCells.Clear();
        wallEnclosedCellsBuilt = false;
        wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        int wallLayer = LayerMask.NameToLayer(CityMap.BuildingWallLayer);
        wallTilemap = null;
        // 문 타일이 있는 건물 벽 타일맵 (장애물 충돌용 PropColliders 타일맵은 제외)
        GameObject wallsGo = GameObject.Find("BuildingWalls");
        if (wallsGo != null) wallTilemap = wallsGo.GetComponent<Tilemap>();
        GameObject groundGo = GameObject.Find("Ground");
        if (groundGo != null) groundTilemap = groundGo.GetComponent<Tilemap>();
        if (wallTilemap == null)
            foreach (Tilemap tm in Object.FindObjectsByType<Tilemap>())
                if (tm.gameObject.layer == wallLayer && tm.GetComponent<TilemapCollider2D>() != null && tm.name != "PropColliders")
                {
                    wallTilemap = tm;
                    break;
                }
        return wallTilemap != null;
    }

    private static bool IsWall(Vector2Int cell)
    {
        return Physics2D.OverlapBox(CenterOf(cell), new Vector2(0.8f, 0.8f), 0f, wallMask) != null;
    }

    private static bool IsWallTile(Vector2Int cell)
    {
        if (wallTilemap == null) return false;
        return wallTilemap.GetTile(wallTilemap.WorldToCell(CenterOf(cell))) != null;
    }

    // 맵 외곽에서 벽 타일을 통과하지 않고 닿을 수 없는 칸을 실내로 계산함.
    private static void BuildWallEnclosedCells()
    {
        if (wallEnclosedCellsBuilt || cachedMap == null || wallTilemap == null) return;
        wallEnclosedCellsBuilt = true;

        int width = Mathf.Max(1, Mathf.CeilToInt(cachedMap.max.x - cachedMap.min.x));
        int height = Mathf.Max(1, Mathf.CeilToInt(cachedMap.max.y - cachedMap.min.y));
        bool[,] walls = new bool[width, height];
        bool[,] outside = new bool[width, height];
        var queue = new Queue<Vector2Int>();

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                walls[x, y] = IsWallTile(new Vector2Int(x, y));

        void AddOutside(int x, int y)
        {
            if (x < 0 || x >= width || y < 0 || y >= height || walls[x, y] || outside[x, y]) return;
            outside[x, y] = true;
            queue.Enqueue(new Vector2Int(x, y));
        }

        for (int x = 0; x < width; x++)
        {
            AddOutside(x, 0);
            AddOutside(x, height - 1);
        }
        for (int y = 0; y < height; y++)
        {
            AddOutside(0, y);
            AddOutside(width - 1, y);
        }

        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            foreach (Vector2Int direction in Dir4)
                AddOutside(cell.x + direction.x, cell.y + direction.y);
        }

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (!walls[x, y] && !outside[x, y])
                    wallEnclosedCells.Add(new Vector2Int(x, y));
    }

    private static bool IsDoor(Vector2Int cell)
    {
        Vector3Int c = wallTilemap.WorldToCell(CenterOf(cell));
        return wallTilemap.GetTile(c) != null && wallTilemap.GetColliderType(c) == Tile.ColliderType.None;
    }

    private static readonly Vector2Int[] Dir4 = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    private static Building Build(string zoneName)
    {
        CityMap.Zone zone = null;
        foreach (CityMap.Zone z in cachedMap.zones)
            if (z.name == zoneName) { zone = z; break; }
        if (zone == null) return null;

        var b = new Building { name = zoneName, rect = zone.rect };
        Vector2Int min = CellOf(zone.rect.min + new Vector2(0.01f, 0.01f));
        Vector2Int max = CellOf(zone.rect.max - new Vector2(0.01f, 0.01f));

        // 0 = 열림, 1 = 벽, 2 = 문
        var kind = new Dictionary<Vector2Int, int>();
        for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                var c = new Vector2Int(x, y);
                kind[c] = IsDoor(c) ? 2 : IsWall(c) ? 1 : 0;
            }

        // 구역 바깥에서 벽/문을 지나지 않고 닿는 칸 = 바깥
        var outside = new HashSet<Vector2Int>();
        var q = new Queue<Vector2Int>();
        foreach (var kv in kind)
        {
            if (kv.Value != 0) continue;
            var c = kv.Key;
            if (c.x == min.x || c.x == max.x || c.y == min.y || c.y == max.y)
            {
                outside.Add(c);
                q.Enqueue(c);
            }
        }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var d in Dir4)
            {
                var n = c + d;
                if (!kind.TryGetValue(n, out int k) || k != 0 || outside.Contains(n)) continue;
                outside.Add(n);
                q.Enqueue(n);
            }
        }
        foreach (var kv in kind)
            if (kv.Value == 0 && !outside.Contains(kv.Key)) b.interior.Add(kv.Key);

        // 출입구: 이웃한 문 칸끼리 묶기
        var seen = new HashSet<Vector2Int>();
        foreach (var kv in kind)
        {
            if (kv.Value != 2 || seen.Contains(kv.Key)) continue;
            var e = new Entrance();
            var stack = new Stack<Vector2Int>();
            stack.Push(kv.Key);
            seen.Add(kv.Key);
            while (stack.Count > 0)
            {
                var c = stack.Pop();
                e.cells.Add(c);
                for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        var n = c + new Vector2Int(ox, oy);
                        if (kind.TryGetValue(n, out int k) && k == 2 && seen.Add(n)) stack.Push(n);
                    }
            }

            Vector2 sum = Vector2.zero, outSum = Vector2.zero;
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = -lo;
            bool touchesInside = false;
            foreach (var c in e.cells)
            {
                Vector2 w = CenterOf(c);
                sum += w;
                lo = Vector2.Min(lo, w);
                hi = Vector2.Max(hi, w);
                foreach (var d in Dir4)
                {
                    var n = c + d;
                    bool nInside = b.interior.Contains(n);
                    bool nOutside = outside.Contains(n) || !kind.ContainsKey(n);
                    if (nInside) { touchesInside = true; outSum -= (Vector2)d; }
                    if (nOutside) outSum += (Vector2)d;
                }
            }
            if (!touchesInside) continue; // 건물 안쪽으로 이어지지 않는 문은 출입구가 아님
            e.center = sum / e.cells.Count;
            e.size = hi - lo + Vector2.one;
            e.outward = outSum.sqrMagnitude > 0.0001f ? outSum.normalized : Vector2.down;
            // 축 정렬 (가로문이면 위/아래, 세로문이면 좌/우)
            e.outward = Mathf.Abs(e.outward.x) > Mathf.Abs(e.outward.y)
                ? new Vector2(Mathf.Sign(e.outward.x), 0f)
                : new Vector2(0f, Mathf.Sign(e.outward.y));
            b.entrances.Add(e);
        }

        // 깊이: 출입구에서 내부로 BFS
        foreach (var e in b.entrances)
            foreach (var c in e.cells)
            {
                foreach (var d in Dir4)
                {
                    var n = c + d;
                    if (b.interior.Contains(n) && !b.depth.ContainsKey(n))
                    {
                        b.depth[n] = 1;
                        q.Enqueue(n);
                    }
                }
            }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            int dc = b.depth[c];
            b.maxDepth = Mathf.Max(b.maxDepth, dc);
            foreach (var d in Dir4)
            {
                var n = c + d;
                if (!b.interior.Contains(n) || b.depth.ContainsKey(n)) continue;
                b.depth[n] = dc + 1;
                q.Enqueue(n);
            }
        }
        b.cellsByDepth.AddRange(b.depth.Keys);
        b.cellsByDepth.Sort((a, c) => b.depth[c].CompareTo(b.depth[a]));
        return b;
    }
}
