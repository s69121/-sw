using UnityEngine;

// 타워 시야: 타워와 적 사이에 건물 벽(BuildingWall 레이어)이 있으면 공격하지 않음.
//   - 건물 안 타워가 벽 너머의 적을 때리지 않게, 밖의 타워가 벽 너머 건물 안 적을 때리지 않게 함
//   - 열린 문은 막는 충돌체가 꺼지므로 그대로 통과해서 보임
//   - 모든 공격 타워(구리·철·미니건·갤럭시·칼날·폭탄·레이저·에너지·충격파)와 플레이어 둔화탄이 사용
public static class TowerSight
{
    // 끝점이 벽 경계에 걸쳐 있는 적(벽에 붙은 적)까지 막힌 것으로 보지 않도록 끝을 조금 남기고 검사
    private const float EndSlack = 0.2f;

    private static int wallMask = -1;

    private static int WallMask
    {
        get
        {
            if (wallMask == -1) wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer);
            return wallMask;
        }
    }

    // from에서 to까지 벽에 막히지 않았는지
    public static bool CanSee(Vector2 from, Vector2 to)
    {
        int mask = WallMask;
        if (mask == 0) return true;
        Vector2 delta = to - from;
        float distance = delta.magnitude;
        if (distance <= EndSlack) return true;
        Vector2 end = from + delta / distance * (distance - EndSlack);
        return Physics2D.Linecast(from, end, mask).collider == null;
    }

    public static bool CanSee(Vector2 from, Enemy enemy) =>
        enemy != null && CanSee(from, (Vector2)enemy.transform.position);

    // from에서 direction 방향으로 maxDistance까지 나아갈 때 벽에 닿기 전까지의 거리 (레이저 길이용)
    public static float ClearDistance(Vector2 from, Vector2 direction, float maxDistance)
    {
        int mask = WallMask;
        if (mask == 0 || maxDistance <= 0f) return maxDistance;
        RaycastHit2D hit = Physics2D.Raycast(from, direction.normalized, maxDistance, mask);
        return hit.collider != null ? hit.distance : maxDistance;
    }
}
