using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// 맵 장애물(자동차, 컨테이너, 통, 상자, 나무, 가로등, 가구 등)을 벽처럼 막히게 만듦.
//   - Decor 타일맵은 그대로 두고, 같은 칸에 보이지 않는 충돌 타일을 "PropColliders" 타일맵(BuildingWall 레이어)에 깜
//   - 2칸짜리(자동차/컨테이너)는 두 칸 모두, 분수대(3x3)는 9칸 모두 막음
//   - 장애물 하나가 길을 끊어서(문 막기, 구역 고립) 플레이어 시작 지점에서 갈 수 없는 곳이 생기면 그 장애물은 막지 않음
//   - 잔해 더미(rubble), 쓰레기, 종이, 웅덩이, 풀 같은 바닥 장식은 그대로 지나갈 수 있음
// 메뉴: Tools > City Map > Rebuild Prop Colliders (맵 생성 시 자동 실행)
public static class PropColliderBuilder
{
    public const string TilemapName = "PropColliders";
    private const string BlockerTilePath = "Assets/Map/City/Tiles/prop_blocker.asset";

    // 막히는 장애물 (이 목록에 없으면 지나갈 수 있음)
    public static readonly HashSet<string> Solid = new HashSet<string>
    {
        // 차량 / 컨테이너 (2칸)
        "car_burnt", "car_burnt_h", "car_rust_blue", "car_rust_blue_h", "car_rust_red", "car_rust_red_h",
        "police_car", "police_car_h", "container_blue", "container_blue_h", "container_red", "container_red_h",
        // 거리 / 공원
        "barrel", "barrel_fire", "barrel_hazard", "barrel_rust", "crate", "crate_broken",
        "dead_tree", "tree_sick", "lamp", "lamp_broken", "hydrant", "bench", "bench_broken",
        "sandbags", "swing", "fountain_broken", "chimney",
        // 실내 (공장 / 경찰서 / 연구소)
        "cabinet", "chair_metal", "conveyor_h", "cot", "toilet", "table", "police_desk", "machine", "pipe",
        "lab_bench", "lab_console", "server_rack", "specimen_tank",
    };

    [MenuItem("Tools/City Map/Rebuild Prop Colliders")]
    public static void RebuildMenu()
    {
        Debug.Log("[CityMap] " + RebuildInScene());
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    public static string RebuildInScene()
    {
        GameObject decorGo = GameObject.Find("Decor");
        GameObject wallsGo = GameObject.Find("BuildingWalls");
        if (decorGo == null || wallsGo == null) return "Decor / BuildingWalls 타일맵을 찾지 못함";
        GameObject player = GameObject.FindWithTag("Player");
        Vector3 seed = player != null ? player.transform.position : Vector3.zero;
        return Build(decorGo.GetComponent<Tilemap>(), wallsGo.GetComponent<Tilemap>(), wallsGo.layer, seed);
    }

    // 장애물 칸 목록 (Decor 칸 → 실제로 차지하는 칸들)
    private static List<Vector3Int> Footprint(Tile t, Vector3Int p)
    {
        var cells = new List<Vector3Int> { p };
        if (t.sprite == null) return cells;
        int w = Mathf.RoundToInt(t.sprite.rect.width / 32f), h = Mathf.RoundToInt(t.sprite.rect.height / 32f);
        if (w == 1 && h == 2) cells.Add(p + Vector3Int.up);          // 세로 2칸 (아래 칸 + 위 칸)
        else if (w == 2 && h == 1) cells.Add(p + Vector3Int.right);  // 가로 2칸 (왼쪽 + 오른쪽)
        else if (w == 3 && h == 3)                                   // 3x3 (가운데 기준)
        {
            cells.Clear();
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++) cells.Add(p + new Vector3Int(dx, dy, 0));
        }
        return cells;
    }

    public static string Build(Tilemap decor, Tilemap walls, int wallLayer, Vector3 seedWorld)
    {
        Tile blocker = EnsureBlockerTile();
        Tilemap props = EnsurePropTilemap(walls.transform.parent, wallLayer);
        props.ClearAllTiles();

        // 걸을 수 있는 칸 격자 (Ground 범위 기준)
        BoundsInt bounds = walls.cellBounds;
        GameObject groundGo = GameObject.Find("Ground");
        if (groundGo != null) bounds = groundGo.GetComponent<Tilemap>().cellBounds;
        int w = bounds.size.x, h = bounds.size.y;
        bool[] blocked = new bool[w * h];
        int Idx(Vector3Int c) => (c.x < bounds.xMin || c.y < bounds.yMin || c.x >= bounds.xMax || c.y >= bounds.yMax)
            ? -1 : (c.x - bounds.xMin) + (c.y - bounds.yMin) * w;

        foreach (var p in bounds.allPositionsWithin)
        {
            var t = walls.GetTile<Tile>(p);
            if (t != null && t.colliderType != Tile.ColliderType.None) blocked[Idx(p)] = true;
        }
        var doors = new HashSet<int>();
        foreach (var p in bounds.allPositionsWithin)
        {
            var t = walls.GetTile<Tile>(p);
            if (t != null && t.colliderType == Tile.ColliderType.None) doors.Add(Idx(p));
        }

        int seed = Idx(walls.WorldToCell(seedWorld));
        if (seed < 0 || blocked[seed]) return "시작 지점이 맵 밖/벽이라 계산 불가";

        int[] queue = new int[w * h];
        int[] mark = new int[w * h];
        int stamp = 0;
        int Flood()
        {
            stamp++;
            int head = 0, tail = 0, count = 0;
            queue[tail++] = seed; mark[seed] = stamp;
            while (head < tail)
            {
                int c = queue[head++]; count++;
                int cx = c % w, cy = c / w;
                if (cx > 0) Visit(c - 1);
                if (cx < w - 1) Visit(c + 1);
                if (cy > 0) Visit(c - w);
                if (cy < h - 1) Visit(c + w);
            }
            return count;
            void Visit(int n) { if (!blocked[n] && mark[n] != stamp) { mark[n] = stamp; queue[tail++] = n; } }
        }

        int mainSize = Flood();
        int accepted = 0, skipped = 0, cellsBlocked = 0;
        var skippedNames = new Dictionary<string, int>();

        foreach (var p in decor.cellBounds.allPositionsWithin)
        {
            var t = decor.GetTile<Tile>(p);
            if (t == null || !Solid.Contains(t.name)) continue;

            var cells = new List<int>();
            foreach (var c in Footprint(t, p))
            {
                int i = Idx(c);
                if (i < 0 || blocked[i] || doors.Contains(i) || i == seed) continue;
                cells.Add(i);
            }
            if (cells.Count == 0) continue;

            // 막았을 때 시작 지점 기준 도달 가능 칸이 장애물 칸 수보다 더 줄면 길을 끊는 것 → 막지 않음
            int reachableInProp = 0;
            Flood();
            int before = stamp;
            foreach (int i in cells) if (mark[i] == before) reachableInProp++;
            foreach (int i in cells) blocked[i] = true;
            int after = Flood();
            if (after < mainSize - reachableInProp)
            {
                foreach (int i in cells) blocked[i] = false;
                skipped++;
                skippedNames.TryGetValue(t.name, out int n); skippedNames[t.name] = n + 1;
                continue;
            }
            mainSize = after;
            accepted++;
            foreach (int i in cells)
            {
                props.SetTile(new Vector3Int(bounds.xMin + i % w, bounds.yMin + i / w, 0), blocker);
                cellsBlocked++;
            }
        }

        props.CompressBounds();
        var col = props.GetComponent<TilemapCollider2D>();
        col.ProcessTilemapChanges();
        EditorUtility.SetDirty(props);

        string skipInfo = "";
        foreach (var kv in skippedNames) skipInfo += $"{kv.Key} x{kv.Value} ";
        return $"장애물 {accepted}개 막음 ({cellsBlocked}칸), 길을 끊어서 건너뜀 {skipped}개 {skipInfo}/ 충돌 모양 {col.shapeCount}";
    }

    private static Tile EnsureBlockerTile()
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(BlockerTilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, BlockerTilePath);
        }
        tile.sprite = null; // 보이지 않음
        tile.colliderType = Tile.ColliderType.Grid;
        tile.color = Color.white;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssetIfDirty(tile);
        return tile;
    }

    private static Tilemap EnsurePropTilemap(Transform grid, int wallLayer)
    {
        Transform existing = grid.Find(TilemapName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(TilemapName, typeof(Tilemap));
        go.transform.SetParent(grid, false);
        go.layer = wallLayer;
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb == null) rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var col = go.GetComponent<TilemapCollider2D>();
        if (col == null) col = go.AddComponent<TilemapCollider2D>();
        col.compositeOperation = Collider2D.CompositeOperation.None;
        return go.GetComponent<Tilemap>();
    }
}
