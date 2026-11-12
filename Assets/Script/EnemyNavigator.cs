using UnityEngine;

// 플레이어 추적 모드 길찾기.
// 도시 맵(CityMap)을 1칸 격자로 나눠 벽(BuildingWall/MapBounds) 칸을 표시하고,
// 플레이어 칸에서 BFS로 "플레이어까지 남은 칸 수"를 채운 흐름장(flow field)을 모든 적이 공유합니다.
// 적은 흐름장을 따라 내려가되, 벽에 안 막히고 직선으로 보이는 가장 먼 칸을 향해 움직여서 경로가 부드럽습니다.
// 문/게이트 타일은 충돌체가 없어서 자동으로 통로로 인식됩니다.
public static class EnemyNavigator
{
    private const float CellSize = 1f;
    private const float CellProbeSize = 0.8f; // 이 크기 박스가 벽에 닿으면 막힌 칸
    private const int LookAheadCells = 12;

    private static CityMap map;
    private static Vector2 origin;
    private static int width, height;
    private static bool[] blocked;
    private static int[] dist;
    private static int[] queue;
    private static int fieldTargetCell = -1;
    private static int wallMask;

    private static readonly int[] DX4 = { 1, -1, 0, 0 };
    private static readonly int[] DY4 = { 0, 0, 1, -1 };

    // 이동할 다음 지점. 길찾기를 쓸 수 없으면 target을 그대로 돌려줍니다.
    public static Vector3 NextWaypoint(Vector3 from, Vector3 target, float radius)
    {
        if (!EnsureGrid()) return target;
        if (IsClear(from, target, radius)) return target;

        UpdateField(target);
        int cell = ReachableCellNear(from);
        if (cell < 0) return target;
        if (dist[cell] == 0) return target;

        // 첫 칸조차 직선으로 못 가면(벽 모서리에 걸림) 먼저 내 칸 중앙으로 돌아가서 정렬
        int next = Downhill(cell);
        if (next < 0) return target;
        Vector3 best = Center(next, from.z);
        if (!IsClear(from, best, radius)) return Center(cell, from.z);

        int c = next;
        for (int step = 1; step < LookAheadCells && dist[c] > 0; step++)
        {
            int n = Downhill(c);
            if (n < 0) break;
            Vector3 p = Center(n, from.z);
            if (!IsClear(from, p, radius)) break;
            best = p;
            c = n;
        }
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
        dist = new int[width * height];
        queue = new int[width * height];
        fieldTargetCell = -1;

        Vector2 probe = Vector2.one * (CellProbeSize * CellSize);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                blocked[x + y * width] = Physics2D.OverlapBox(Center(x + y * width, 0f), probe, 0f, wallMask) != null;
        return true;
    }

    private static void UpdateField(Vector3 target)
    {
        int targetCell = CellOf(target);
        if (targetCell == fieldTargetCell) return;
        fieldTargetCell = targetCell;

        for (int i = 0; i < dist.Length; i++) dist[i] = -1;
        int head = 0, tail = 0;
        if (targetCell >= 0 && !blocked[targetCell])
        {
            dist[targetCell] = 0;
            queue[tail++] = targetCell;
        }
        else if (targetCell >= 0)
        {
            // 플레이어가 벽 칸 가장자리에 서 있으면 주변 열린 칸에서 시작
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
    private static int ReachableCellNear(Vector3 pos)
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

    private static int Downhill(int c)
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
