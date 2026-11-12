using UnityEngine;

// 플레이어 추적 모드 길찾기.
// 도시 맵(CityMap)을 1칸 격자로 나눠 벽(BuildingWall/MapBounds) 칸을 표시하고,
// 목표 칸에서 BFS로 "목표까지 남은 칸 수"를 채운 흐름장(flow field)을 모든 적이 공유합니다.
// 적은 흐름장을 따라 내려가되, 벽에 안 막히고 직선으로 보이는 가장 먼 칸을 향해 움직여서 경로가 부드럽습니다.
// 문/게이트 타일은 충돌체가 없어서 자동으로 통로로 인식됩니다.
//
// 포위(flank): 벽에 막힌 적 무리가 오는 방향 기준으로 플레이어의 왼쪽/오른쪽 옆 지점을 잡고,
// 왼쪽조/오른쪽조 적은 그 지점까지 가는 흐름장을 따라가서 벽 양쪽 끝으로 나뉘어 돌아옵니다.
public static class EnemyNavigator
{
    private const float CellSize = 1f;
    private const float CellProbeSize = 0.8f; // 이 크기 박스가 벽에 닿으면 막힌 칸
    private const int LookAheadCells = 12;

    private const int FlankOffsetCells = 5;       // 플레이어 옆 지점까지의 거리(칸)
    private const float FlankRefreshInterval = 0.25f;
    private const int FlankArriveCells = 2;       // 옆 지점에 이만큼 가까워지면 플레이어 직행
    private const int FlankNearPlayerCells = 5;   // 플레이어까지 이만큼 남으면 플레이어 직행
    private const float FlankMaxDetourRatio = 2f; // 옆길이 정면 길의 2배(+10칸)보다 길면 정면으로

    private class Field
    {
        public int[] dist;
        public int targetCell = -1;
        public bool valid;
    }

    private static CityMap map;
    private static Vector2 origin;
    private static int width, height;
    private static bool[] blocked;
    private static int[] queue;
    private static int wallMask;

    private static Field playerField, leftField, rightField;

    // 벽에 막혀 길찾기를 쓰는 적들의 평균 위치 (포위 방향 계산용)
    private static Vector2 crowdSum;
    private static int crowdCount;
    private static float nextFlankRefresh;

    private static readonly int[] DX4 = { 1, -1, 0, 0 };
    private static readonly int[] DY4 = { 0, 0, 1, -1 };

    // 이동할 다음 지점. 길찾기를 쓸 수 없으면 target을 그대로 돌려줍니다.
    // flankSide: -1 왼쪽조, +1 오른쪽조, 0 정면.
    public static Vector3 NextWaypoint(Vector3 from, Vector3 target, float radius, int flankSide = 0)
    {
        if (!EnsureGrid()) return target;
        if (IsClear(from, target, radius)) return target;

        crowdSum += (Vector2)from;
        crowdCount++;
        UpdatePlayerField(target);
        UpdateFlankFields(target);

        int playerCell = ReachableCellNear(from, playerField.dist);
        if (playerCell < 0) return target;

        if (flankSide != 0)
        {
            Field side = flankSide < 0 ? leftField : rightField;
            if (side.valid)
            {
                int sideCell = ReachableCellNear(from, side.dist);
                if (sideCell >= 0)
                {
                    bool arrived = side.dist[sideCell] <= FlankArriveCells ||
                                   playerField.dist[playerCell] <= FlankNearPlayerCells;
                    bool tooLong = side.dist[sideCell] > playerField.dist[playerCell] * FlankMaxDetourRatio + 10;
                    if (!arrived && !tooLong)
                        return Follow(from, sideCell, side.dist, Center(side.targetCell, from.z), radius);
                }
            }
        }
        return Follow(from, playerCell, playerField.dist, target, radius);
    }

    // 적 생성 위치 보정: pos 주변 searchCells칸 안에서 target까지 걸어갈 수 있는 가장 가까운 열린 칸.
    // 벽/장애물 안, 닫힌 감옥 안, 맵 밖에서 생성되는 걸 막음. 길찾기를 못 쓰면 pos 그대로 true.
    public static bool TryGetSpawnCell(Vector3 pos, Vector3 target, int searchCells, out Vector3 result)
    {
        result = pos;
        if (!EnsureGrid()) return true;
        UpdatePlayerField(target);
        int px = Mathf.FloorToInt((pos.x - origin.x) / CellSize);
        int py = Mathf.FloorToInt((pos.y - origin.y) / CellSize);
        int best = -1, bestD2 = int.MaxValue;
        for (int dy = -searchCells; dy <= searchCells; dy++)
            for (int dx = -searchCells; dx <= searchCells; dx++)
            {
                int n = Index(px + dx, py + dy);
                if (n < 0 || blocked[n] || playerField.dist[n] < 0) continue;
                int d2 = dx * dx + dy * dy;
                if (d2 < bestD2) { bestD2 = d2; best = n; }
            }
        if (best < 0) return false;
        result = Center(best, pos.z);
        return true;
    }

    // 흐름장을 따라 내려가며 직선으로 보이는 가장 먼 칸을 고름
    private static Vector3 Follow(Vector3 from, int cell, int[] dist, Vector3 goal, float radius)
    {
        if (dist[cell] == 0) return goal;

        // 첫 칸조차 직선으로 못 가면(벽 모서리에 걸림) 먼저 내 칸 중앙으로 돌아가서 정렬
        int next = Downhill(cell, dist);
        if (next < 0) return goal;
        Vector3 best = Center(next, from.z);
        if (!IsClear(from, best, radius)) return Center(cell, from.z);

        int c = next;
        for (int step = 1; step < LookAheadCells && dist[c] > 0; step++)
        {
            int n = Downhill(c, dist);
            if (n < 0) break;
            Vector3 p = Center(n, from.z);
            if (!IsClear(from, p, radius)) break;
            best = p;
            c = n;
        }
        if (dist[c] == 0 && IsClear(from, goal, radius)) return goal;
        return best;
    }

    private static bool EnsureGrid()
    {
        CityMap current = CityMap.Instance;
        if (current == null) return false;
        if (current == map && blocked != null) return true;

        map = current;
        origin = map.min;
        width = Mathf.Max(1, Mathf.CeilToInt((map.max.x - map.min.x) / CellSize));
        height = Mathf.Max(1, Mathf.CeilToInt((map.max.y - map.min.y) / CellSize));
        wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        blocked = new bool[width * height];
        queue = new int[width * height];
        playerField = NewField();
        leftField = NewField();
        rightField = NewField();
        crowdSum = Vector2.zero;
        crowdCount = 0;
        nextFlankRefresh = 0f;

        Vector2 probe = Vector2.one * (CellProbeSize * CellSize);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                blocked[x + y * width] = Physics2D.OverlapBox(Center(x + y * width, 0f), probe, 0f, wallMask) != null;
        return true;
    }

    private static Field NewField()
    {
        return new Field { dist = new int[width * height] };
    }

    private static void UpdatePlayerField(Vector3 target)
    {
        int cell = CellOf(target);
        if (cell == playerField.targetCell && playerField.valid) return;
        Fill(playerField, cell);
    }

    // 0.25초마다: 막힌 적들의 평균 위치 → 플레이어 방향의 수직 방향으로 좌/우 옆 지점을 잡아 흐름장 갱신
    private static void UpdateFlankFields(Vector3 target)
    {
        if (Time.time < nextFlankRefresh) return;
        nextFlankRefresh = Time.time + FlankRefreshInterval;
        if (crowdCount == 0) return;

        Vector2 crowd = crowdSum / crowdCount;
        crowdSum = Vector2.zero;
        crowdCount = 0;

        Vector2 dir = (Vector2)target - crowd;
        if (dir.sqrMagnitude < 0.01f)
        {
            leftField.valid = rightField.valid = false;
            return;
        }
        Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
        UpdateSide(leftField, target, perp);
        UpdateSide(rightField, target, -perp);
    }

    // 플레이어 옆 지점: 플레이어 쪽에서 가깝게 이어진(벽 너머가 아닌) 열린 칸 중 가장 먼 칸
    private static void UpdateSide(Field side, Vector3 target, Vector2 dir)
    {
        int chosen = -1;
        for (int k = FlankOffsetCells; k >= 2 && chosen < 0; k--)
        {
            int c = CellOf((Vector2)target + dir * (k * CellSize));
            if (c < 0 || blocked[c]) continue;
            int d = playerField.dist[c];
            if (d >= 0 && d <= k * 1.6f + 1f) chosen = c;
        }
        if (chosen < 0)
        {
            side.valid = false;
            return;
        }
        if (chosen == side.targetCell && side.valid) return;
        Fill(side, chosen);
    }

    private static void Fill(Field f, int targetCell)
    {
        int[] dist = f.dist;
        f.targetCell = targetCell;
        f.valid = targetCell >= 0;
        for (int i = 0; i < dist.Length; i++) dist[i] = -1;
        if (targetCell < 0) return;

        int head = 0, tail = 0;
        if (!blocked[targetCell])
        {
            dist[targetCell] = 0;
            queue[tail++] = targetCell;
        }
        else
        {
            // 목표가 벽 칸 가장자리에 있으면 주변 열린 칸에서 시작
            int tx = targetCell % width, ty = targetCell / width;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int n = Index(tx + ox, ty + oy);
                    if (n < 0 || blocked[n] || dist[n] == 0) continue;
                    dist[n] = 0;
                    queue[tail++] = n;
                }
        }

        while (head < tail)
        {
            int c = queue[head++];
            int cx = c % width, cy = c / width;
            for (int d = 0; d < 4; d++)
            {
                int n = Index(cx + DX4[d], cy + DY4[d]);
                if (n < 0 || blocked[n] || dist[n] >= 0) continue;
                dist[n] = dist[c] + 1;
                queue[tail++] = n;
            }
        }
    }

    // 내 칸이 막혔거나 도달 불가면 주변 8칸 중 가장 가까운 칸을 사용
    private static int ReachableCellNear(Vector3 pos, int[] dist)
    {
        int cell = CellOf(pos);
        if (cell >= 0 && !blocked[cell] && dist[cell] >= 0) return cell;
        int px = Mathf.FloorToInt((pos.x - origin.x) / CellSize);
        int py = Mathf.FloorToInt((pos.y - origin.y) / CellSize);
        int best = -1;
        for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                int n = Index(px + ox, py + oy);
                if (n < 0 || blocked[n] || dist[n] < 0) continue;
                if (best < 0 || dist[n] < dist[best]) best = n;
            }
        return best;
    }

    private static int Downhill(int c, int[] dist)
    {
        int cx = c % width, cy = c / width;
        int best = -1;
        for (int d = 0; d < 4; d++)
        {
            int n = Index(cx + DX4[d], cy + DY4[d]);
            if (n < 0 || blocked[n] || dist[n] < 0 || dist[n] >= dist[c]) continue;
            if (best < 0 || dist[n] < dist[best]) best = n;
        }
        return best;
    }

    private static bool IsClear(Vector3 from, Vector3 to, float radius)
    {
        Vector2 delta = to - from;
        float length = delta.magnitude;
        if (length < 0.001f) return true;
        return Physics2D.CircleCast(from, radius, delta / length, length, wallMask).collider == null;
    }

    private static int CellOf(Vector3 pos)
    {
        return Index(Mathf.FloorToInt((pos.x - origin.x) / CellSize),
                     Mathf.FloorToInt((pos.y - origin.y) / CellSize));
    }

    private static int CellOf(Vector2 pos)
    {
        return CellOf((Vector3)pos);
    }

    private static int Index(int x, int y)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return -1;
        return x + y * width;
    }

    private static Vector3 Center(int cell, float z)
    {
        int x = cell % width, y = cell / width;
        return new Vector3(origin.x + (x + 0.5f) * CellSize, origin.y + (y + 0.5f) * CellSize, z);
    }
}
