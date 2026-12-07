using UnityEngine;

// 타워 설치 가능 여부
//   - 맵 밖 불가
//   - 벽 / 울타리 / 장애물(BuildingWall 레이어) / 맵 경계 위 불가
//   - 적의 충돌 범위와 겹치면 불가
//   - 다른 타워와 너무 가까우면 불가
public static class TowerPlacementRules
{
    public const float FootprintRadius = 0.4f;   // 타워가 차지하는 반지름
    public const float MinSpacing = 0.8f;        // 타워끼리 최소 거리

    private static int wallMask = -1;
    private static int enemyMask;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        wallMask = -1;
        enemyMask = 0;
    }

    public static bool CanPlace(Vector2 pos, out string reason, float minSpacing = MinSpacing)
    {
        if (wallMask < 0)
        {
            wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
            enemyMask = LayerMask.GetMask(CityMap.EnemyLayer);
        }

        if (CityMap.Instance != null && !CityMap.Instance.Contains(pos)) { reason = "맵 밖에는 설치할 수 없습니다."; return false; }
        // Enemies can move by changing their transforms between physics updates.
        Physics2D.SyncTransforms();
        if (Physics2D.OverlapCircle(pos, FootprintRadius, wallMask) != null) { reason = "벽이나 장애물 위에는 설치할 수 없습니다."; return false; }
        if (Physics2D.OverlapCircle(pos, FootprintRadius, enemyMask) != null)
        {
            reason = "적이 있는 위치에는 설치할 수 없습니다.";
            return false;
        }

        foreach (TowerStat t in Object.FindObjectsByType<TowerStat>())
            if (Vector2.Distance(t.transform.position, pos) < minSpacing) { reason = "다른 타워와 너무 가깝습니다."; return false; }

        reason = null;
        return true;
    }

    public static bool CanPlace(Vector2 pos) => CanPlace(pos, out _);
}
