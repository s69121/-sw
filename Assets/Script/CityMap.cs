using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 도시 맵 정보 + 충돌 레이어 규칙 (Tools > City Map > Generate City Map 으로 생성된 CityMap 오브젝트에 붙음)
//
// 레이어 충돌 규칙
//   Player/Enemy ↔ BuildingWall : 충돌함 (공장 벽 / 공원 울타리 / 경찰서 벽 / 문 / 감옥 창살에 둘 다 막힘)
//   Player/Enemy ↔ MapBounds    : 충돌함 (맵 바깥으로 못 나감)
// Enemy.cs는 transform으로 움직이므로 StepBlockedByWalls()에서 BuildingWall/MapBounds 충돌체를 직접 검사합니다.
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
        EnsurePlayerSortingLayerIsLit();
        if (GetComponent<CityZoneAnnouncement>() == null)
            gameObject.AddComponent<CityZoneAnnouncement>();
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

        if (player >= 0 && wall >= 0) Physics2D.IgnoreLayerCollision(player, wall, false);
        if (enemy >= 0 && wall >= 0) Physics2D.IgnoreLayerCollision(enemy, wall, false);
        if (player >= 0 && bounds >= 0) Physics2D.IgnoreLayerCollision(player, bounds, false);
        if (enemy >= 0 && bounds >= 0) Physics2D.IgnoreLayerCollision(enemy, bounds, false);
    }

    // 플레이어를 Monster에서 Player 정렬 레이어로 분리해도 기존 2D 조명을 그대로 받게 함.
    private static void EnsurePlayerSortingLayerIsLit()
    {
        int playerSortingLayer = SortingLayer.NameToID(PlayerLayer);
        int monsterSortingLayer = SortingLayer.NameToID("Monster");
        if (!SortingLayer.IsValid(playerSortingLayer) || !SortingLayer.IsValid(monsterSortingLayer)) return;

        Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        foreach (Light2D light in lights)
        {
            int[] targets = light.targetSortingLayers;
            if (targets == null) continue;
            bool lightsMonster = false;
            bool lightsPlayer = false;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == monsterSortingLayer) lightsMonster = true;
                if (targets[i] == playerSortingLayer) lightsPlayer = true;
            }
            if (lightsMonster && !lightsPlayer) light.AddTargetSortingLayer(playerSortingLayer);
        }
    }
}
