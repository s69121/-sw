using System.Collections.Generic;
using UnityEngine;

// 도시 맵 정보 + 충돌 레이어 규칙 (Tools > City Map > Generate City Map 으로 생성된 CityMap 오브젝트에 붙음)
//
// 레이어 충돌 규칙
//   Player       ↔ BuildingWall : 충돌 안 함 (플레이어는 공장/공원 울타리/경찰서 벽을 통과해서 들어갈 수 있음)
//   Enemy        ↔ BuildingWall : 충돌함     (적은 벽/울타리/문/감옥 창살에 막힘)
//   Player/Enemy ↔ MapBounds    : 충돌함     (맵 바깥으로 못 나감)
// 적 오브젝트는 Layer를 "Enemy"로, Rigidbody2D(Dynamic, Gravity 0) + Collider2D를 붙이면 막힙니다.
// 물리 없이 transform으로 움직이는 적은 CityMap.Instance.IsEnemyBlocked(다음 위치)로 확인하세요.
public class CityMap : MonoBehaviour
{
    public const string PlayerLayer = "Player";
    public const string EnemyLayer = "Enemy";
    public const string BuildingWallLayer = "BuildingWall";
    public const string MapBoundsLayer = "MapBounds";

    public static CityMap Instance { get; private set; }

    [System.Serializable]
    public class Zone
    {
        public string name;
        public Rect rect;
        [Tooltip("true면 적이 들어올 수 없는 구역")]
        public bool blockEnemy = true;
    }

    [Header("맵 범위 (월드 좌표)")]
    public Vector2 min = new Vector2(-50f, -50f);
    public Vector2 max = new Vector2(50f, 50f);

    [Header("구역 (공장 / 공원 / 경찰서 / 감옥)")]
    public List<Zone> zones = new List<Zone>();

    public Rect Bounds => Rect.MinMaxRect(min.x, min.y, max.x, max.y);

    private void Awake()
    {
        Instance = this;
        ApplyLayerRules();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool Contains(Vector2 pos) => Bounds.Contains(pos);

    // 적이 들어갈 수 없는 위치인지 (공장 / 공원 / 경찰서)
    public bool IsEnemyBlocked(Vector2 pos)
    {
        foreach (Zone z in zones)
            if (z.blockEnemy && z.rect.Contains(pos)) return true;
        return false;
    }

    // 해당 위치의 구역 (없으면 null). 감옥은 경찰서보다 먼저 검사됨
    public Zone GetZone(Vector2 pos)
    {
        foreach (Zone z in zones)
            if (z.rect.Contains(pos)) return z;
        return null;
    }

    private void OnDrawGizmos()
    {
        foreach (Zone z in zones)
        {
            Gizmos.color = z.blockEnemy ? new Color(1f, 0.25f, 0.2f, 0.9f) : new Color(1f, 0.8f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(z.rect.center, z.rect.size);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyLayerRulesOnLoad()
    {
        ApplyLayerRules();
    }

    public static void ApplyLayerRules()
    {
        int player = LayerMask.NameToLayer(PlayerLayer);
        int enemy = LayerMask.NameToLayer(EnemyLayer);
        int wall = LayerMask.NameToLayer(BuildingWallLayer);
        int bounds = LayerMask.NameToLayer(MapBoundsLayer);

        if (player >= 0 && wall >= 0) Physics2D.IgnoreLayerCollision(player, wall, true);
        if (enemy >= 0 && wall >= 0) Physics2D.IgnoreLayerCollision(enemy, wall, false);
        if (player >= 0 && bounds >= 0) Physics2D.IgnoreLayerCollision(player, bounds, false);
        if (enemy >= 0 && bounds >= 0) Physics2D.IgnoreLayerCollision(enemy, bounds, false);
    }
}
