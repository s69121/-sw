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
    // 플레이 시작마다 초기화 (도메인 리로드를 꺼둔 프로젝트라 이전 플레이의 격자가 남아 있으면 바뀐 벽을 모름)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        map = null;
        blocked = null;
        crowdSum = Vector2.zero;
        crowdCount = 0;
        nextFlankRefresh = 0f;
    }

    // 벽 구성이 바뀌었을 때(잠긴 문 열림 등) 호출: 다음 길찾기 때 격자를 다시 검사함
    public static void Invalidate()
    {
        blocked = null;
    }

    // strict: 끼인 적용. 앞을 멀리 내다보지 않고 흐름장의 다음 칸 중앙으로 한 칸씩 이동
    public static Vector3 NextWaypoint(Vector3 from, Vector3 target, float radius, int flankSide = 0, bool strict = false)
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
                        return Follow(from, sideCell, side.dist, Center(side.targetCell, from.z), radius, strict);
                }
            }
        }
        return Follow(from, playerCell, playerField.dist, target, radius, strict);
    }

    // from 위치에서 target(플레이어)까지 걸어서 갈 수 있는지 (맵 밖 / 벽 / 막힌 공간이면 false)
    public static bool CanReach(Vector3 from, Vector3 target)
    {
        if (!EnsureGrid()) return true;
        int c = CellOf(from);
        if (c < 0 || blocked[c]) return false;
        UpdatePlayerField(target);
        return playerField.dist[c] >= 0;
    }

    // 맵 안쪽에서 pos와 가장 가까운 걸을 수 있는 칸의 중앙 (맵 밖으로 나간 적을 되돌릴 때 사용)
    public static Vector3 NearestWalkable(Vector3 pos)
    {
        if (!EnsureGrid()) return pos;
        Vector2 clamped = new Vector2(
            Mathf.Clamp(pos.x, map.min.x + 0.5f, map.max.x - 0.5f),
            Mathf.Clamp(pos.y, map.min.y + 0.5f, map.max.y - 0.5f));
        int cx = Mathf.FloorToInt((clamped.x - origin.x) / CellSize);
        int cy = Mathf.FloorToInt((clamped.y - origin.y) / CellSize);
        for (int r = 0; r <= 8; r++)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int oy = -r; oy <= r; oy++)
                for (int ox = -r; ox <= r; ox++)
                {
                    if (Mathf.Max(Mathf.Abs(ox), Mathf.Abs(oy)) != r) continue;
                    int n = Index(cx + ox, cy + oy);
                    if (n < 0 || blocked[n]) continue;
                    float d = ((Vector2)Center(n, 0f) - clamped).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = n; }
                }
            if (best >= 0) return Center(best, pos.z);
        }
        return new Vector3(clamped.x, clamped.y, pos.z);
    }

    // 흐름장을 따라 내려가며 직선으로 보이는 가장 먼 칸을 고름
    private static Vector3 Follow(Vector3 from, int cell, int[] dist, Vector3 goal, float radius, bool strict = false)
    {
        if (dist[cell] == 0) return goal;

        // 첫 칸조차 직선으로 못 가면(벽 모서리에 걸림) 먼저 내 칸 중앙으로 돌아가서 정렬
        int next = Downhill(cell, dist);
        if (next < 0) return goal;
        Vector3 best = Center(next, from.z);
        Vector3 own = Center(cell, from.z);
        if (!IsClear(from, best, radius))
        {
            int cx = cell % width, cy = cell / width;
            for (int d = 0; d < 4; d++)
            {
                int candidate = Index(cx + DX4[d], cy + DY4[d]);
                if (candidate < 0 || blocked[candidate] || dist[candidate] < 0 || dist[candidate] >= dist[cell]) continue;
                Vector3 point = Center(candidate, from.z);
                if (IsClear(from, point, radius)) return point;
            }
            return own;
        }
        if (strict) return best;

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
        // ReferenceEquals: 이전 플레이의 파괴된 CityMap과 새 CityMap은 InstanceID가 같아 == 로는 구분이 안 됨
        if (ReferenceEquals(current, map) && blocked != null) return true;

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

    // 내 칸이 막혔거나 도달 불가면 주변(1칸 → 최대 3칸 반경)에서 도달 가능한 칸을 사용
    private const int NearSearchRadius = 3;

    private static int ReachableCellNear(Vector3 pos, int[] dist)
    {
        int cell = CellOf(pos);
        if (cell >= 0 && !blocked[cell] && dist[cell] >= 0) return cell;
        int px = Mathf.FloorToInt((pos.x - origin.x) / CellSize);
        int py = Mathf.FloorToInt((pos.y - origin.y) / CellSize);
        for (int r = 1; r <= NearSearchRadius; r++)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int oy = -r; oy <= r; oy++)
                for (int ox = -r; ox <= r; ox++)
                {
                    if (Mathf.Max(Mathf.Abs(ox), Mathf.Abs(oy)) != r) continue;
                    int n = Index(px + ox, py + oy);
                    if (n < 0 || blocked[n] || dist[n] < 0) continue;
                    float score = dist[n] + (ox * ox + oy * oy) * 0.01f;
                    if (score < bestScore) { bestScore = score; best = n; }
                }
            if (best >= 0) return best;
        }
        return -1;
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
