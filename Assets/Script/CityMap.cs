using UnityEngine;

// 도시 맵 정보 + 충돌 레이어 규칙 (Tools > City Map > Generate City Map 으로 생성된 CityMap 오브젝트에 붙음)
//
// 레이어 충돌 규칙
//   Player       ↔ BuildingWall : 충돌 안 함 (플레이어는 건물 벽을 통과해서 내부로 들어갈 수 있음)
//   Enemy        ↔ BuildingWall : 충돌함     (적은 건물 벽/문에 막힘)
//   Player/Enemy ↔ MapBounds    : 충돌함     (맵 바깥으로 못 나감)
// 적 오브젝트는 Layer를 "Enemy"로, Rigidbody2D(Dynamic, Gravity 0) + Collider2D를 붙이면 건물에 막힙니다.
public class CityMap : MonoBehaviour
{
    public const string PlayerLayer = "Player";
    public const string EnemyLayer = "Enemy";
    public const string BuildingWallLayer = "BuildingWall";
    public const string MapBoundsLayer = "MapBounds";

    public static CityMap Instance { get; private set; }

    [Header("맵 범위 (월드 좌표)")]
    public Vector2 min = new Vector2(-50f, -50f);
    public Vector2 max = new Vector2(50f, 50f);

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
