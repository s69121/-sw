using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// 거점(요새) 3곳: 타워를 세우고 버티기 좋은 지형. 폐허 부지 3개를 덮어써서 만듦.
//   1) 벙커      (bx1,by2 / 광장 위)    : 벽으로 둘러싼 사각형, 입구 1개 + 입구 안쪽 모래주머니 줄 → 가장 단단하지만 도망칠 곳이 없음
//   2) 관문 요새 (bx2,by1 / 광장 오른쪽) : 마주 보는 입구 2개, 각 입구는 5칸짜리 좁은 통로 → 양쪽 킬존, 반대편으로 탈출 가능
//   3) 병목 골목 (bx3,by2 / 오른쪽)      : 부지 전체가 건물(벽)이고 S자 2칸 골목 + 가운데 마당만 열려 있음 → 적이 한 줄로 몰림
// 맵 생성(CityMapGenerator.Generate) 중에 자동 실행. 메뉴: Tools > City Map > Rebuild Fortresses
public static class FortressBuilder
{
    private const string TileDir = "Assets/Map/City/Tiles";
    private const int Period = 32, LotOffset = 6, LotSize = 24;

    public enum Kind { Bunker, TwinGate, Alley }

    // (bx, by, 종류, 구역 이름)
    public static readonly (int bx, int by, Kind kind, string zone)[] Fortresses =
    {
        (1, 2, Kind.Bunker,   "벙커"),
        (2, 1, Kind.TwinGate, "관문 요새"),
        (3, 2, Kind.Alley,    "병목 골목"),
    };

    private static Tilemap ground, decor, walls;
    private static System.Random rng;
    private static readonly Dictionary<string, TileBase> cache = new Dictionary<string, TileBase>();

    [MenuItem("Tools/City Map/Rebuild Fortresses")]
    public static void RebuildMenu()
    {
        Debug.Log("[CityMap] " + ApplyInScene());
        Debug.Log("[CityMap] " + PropColliderBuilder.RebuildInScene());
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }

    public static string ApplyInScene()
    {
        var g = GameObject.Find("Ground"); var d = GameObject.Find("Decor"); var w = GameObject.Find("BuildingWalls");
        var map = Object.FindAnyObjectByType<CityMap>();
        if (g == null || d == null || w == null || map == null) return "타일맵/CityMap을 찾지 못함";
        return Apply(g.GetComponent<Tilemap>(), d.GetComponent<Tilemap>(), w.GetComponent<Tilemap>(), map);
    }

    public static string Apply(Tilemap groundMap, Tilemap decorMap, Tilemap wallMap, CityMap map)
    {
        ground = groundMap; decor = decorMap; walls = wallMap;
        rng = new System.Random(4242);
        cache.Clear();
        string log = "";
        float half = (map.max.x - map.min.x) / 2f;
        map.spawnBlockedAreas.RemoveAll(a => a != null && a.name.StartsWith("거점 내부:"));
        foreach (var f in Fortresses)
        {
            ClearLot(f.bx, f.by);
            switch (f.kind)
            {
                case Kind.Bunker:
                    Bunker(f.bx, f.by);
                    AddSpawnBlockedArea(map, f.bx, f.by, "거점 내부: 벙커", 5, 5, 18, 18);
                    break;
                case Kind.TwinGate:
                    TwinGate(f.bx, f.by);
                    AddSpawnBlockedArea(map, f.bx, f.by, "거점 내부: 관문 요새", 4, 4, 19, 19);
                    break;
                case Kind.Alley: Alley(f.bx, f.by); break;
            }
            map.zones.RemoveAll(z => z.name == f.zone);
            map.zones.Add(new CityMap.Zone
            {
                name = f.zone,
                rect = new Rect(LX(f.bx, 0) - half, LY(f.by, 0) - half, LotSize, LotSize),
                blockEnemy = false,
            });
            log += $"{f.zone}({f.bx},{f.by}) ";
        }
        EditorUtility.SetDirty(map);
        EditorUtility.SetDirty(ground); EditorUtility.SetDirty(decor); EditorUtility.SetDirty(walls);
        return "거점 생성: " + log;
    }

    private static void AddSpawnBlockedArea(CityMap map, int bx, int by, string name,
        int ix0, int iy0, int ix1, int iy1)
    {
        float half = (map.max.x - map.min.x) / 2f;
        map.spawnBlockedAreas.Add(new CityMap.SpawnBlockedArea
        {
            name = name,
            rect = new Rect(LX(bx, ix0) - half, LY(by, iy0) - half,
                ix1 - ix0 + 1, iy1 - iy0 + 1),
        });
    }

    // ===================== 거점 1: 벙커 (입구 1개) =====================
    private static void Bunker(int bx, int by)
    {
        Floor(bx, by, 0, 0, 23, 23, ("dirt", 0.4f), ("rubble_floor", 0.35f), ("grass_dead", 0.25f));
        Floor(bx, by, 4, 4, 19, 19, ("concrete", 0.6f), ("concrete_crack", 0.4f));
        // 외벽 16x16, 아래쪽(광장 방향) 가운데 2칸만 입구
        for (int i = 4; i <= 19; i++)
        {
            if (i != 11 && i != 12) Wall(bx, by, i, 4, "wall_police");
            Wall(bx, by, i, 19, "wall_police");
            Wall(bx, by, 4, i, "wall_police");
            Wall(bx, by, 19, i, "wall_police");
        }
        // 입구 안쪽 모래주머니 줄: 가운데만 비워서 적이 다시 한 번 좁아진 틈으로 들어오게 (입구~모래주머니 사이 = 킬존)
        for (int ix = 5; ix <= 18; ix++)
            if (ix != 11 && ix != 12) Prop(bx, by, ix, 8, "sandbags");
        // 안쪽 엄폐물 + 분위기
        Prop(bx, by, 6, 16, "crate"); Prop(bx, by, 7, 17, "crate");
        Prop(bx, by, 17, 16, "barrel"); Prop(bx, by, 16, 17, "barrel_rust");
        Prop(bx, by, 11, 14, "barrel_fire");
        Prop(bx, by, 6, 11, "sandbags"); Prop(bx, by, 17, 11, "sandbags");
        // 입구 바깥 표시
        Prop(bx, by, 9, 2, "barrel_hazard"); Prop(bx, by, 14, 2, "barrel_hazard");
        Scatter(bx, by, 0, 0, 23, 3, 6, "debris", "weeds", "trash");
    }

    // ===================== 거점 2: 관문 요새 (입구 2개 + 긴 통로) =====================
    private static void TwinGate(int bx, int by)
    {
        Floor(bx, by, 0, 0, 23, 23, ("dirt", 0.35f), ("grass_dead", 0.35f), ("rubble_floor", 0.3f));
        Floor(bx, by, 3, 3, 20, 20, ("concrete", 0.55f), ("concrete_crack", 0.45f));
        // 외벽 18x18, 왼쪽/오른쪽 가운데에 입구(2칸)
        for (int i = 3; i <= 20; i++)
        {
            Wall(bx, by, i, 3, "wall_factory");
            Wall(bx, by, i, 20, "wall_factory");
            if (i != 11 && i != 12) { Wall(bx, by, 3, i, "wall_factory"); Wall(bx, by, 20, i, "wall_factory"); }
        }
        // 입구에서 마당까지 5칸짜리 2칸 폭 통로 (통로 양옆 벽)
        for (int ix = 4; ix <= 8; ix++) { Wall(bx, by, ix, 10, "wall_factory"); Wall(bx, by, ix, 13, "wall_factory"); }
        for (int ix = 15; ix <= 19; ix++) { Wall(bx, by, ix, 10, "wall_factory"); Wall(bx, by, ix, 13, "wall_factory"); }
        // 마당: 통로 출구를 바라보는 엄폐물
        Prop(bx, by, 10, 9, "sandbags"); Prop(bx, by, 10, 14, "sandbags");
        Prop(bx, by, 13, 9, "sandbags"); Prop(bx, by, 13, 14, "sandbags");
        Prop(bx, by, 11, 17, "barrel_fire");
        Prop(bx, by, 6, 6, "crate"); Prop(bx, by, 17, 17, "crate"); Prop(bx, by, 6, 17, "barrel_rust"); Prop(bx, by, 17, 6, "barrel");
        // 바깥: 입구 표시
        Prop(bx, by, 1, 9, "barrel_hazard"); Prop(bx, by, 22, 14, "barrel_hazard");
        Scatter(bx, by, 0, 0, 23, 2, 5, "debris", "weeds", "trash");
        Scatter(bx, by, 0, 21, 23, 23, 5, "debris", "weeds", "trash");
    }

    // ===================== 거점 3: 병목 골목 (S자 골목 + 가운데 마당) =====================
    private static bool AlleyOpen(int ix, int iy)
    {
        if (iy <= 1 || iy >= 22) return true;                        // 위/아래 가장자리는 인도 쪽 공터
        if (iy >= 5 && iy <= 6 && ix <= 8) return true;              // 서쪽 입구 골목
        if (ix >= 7 && ix <= 8 && iy >= 5 && iy <= 9) return true;   // 꺾어 올라가는 골목
        if (ix >= 7 && ix <= 16 && iy >= 9 && iy <= 14) return true; // 가운데 마당 10x6
        if (ix >= 15 && ix <= 16 && iy >= 14 && iy <= 18) return true; // 꺾어 올라가는 골목
        if (iy >= 17 && iy <= 18 && ix >= 15) return true;           // 동쪽 출구 골목
        return false;
    }

    private static void Alley(int bx, int by)
    {
        Floor(bx, by, 0, 0, 23, 23, ("asphalt", 0.5f), ("asphalt_crack", 0.5f));
        for (int ix = 0; ix < LotSize; ix++)
            for (int iy = 0; iy < LotSize; iy++)
                if (!AlleyOpen(ix, iy)) Wall(bx, by, ix, iy, "wall_lab");
        Floor(bx, by, 7, 9, 16, 14, ("concrete", 0.5f), ("concrete_crack", 0.5f));
        // 마당 엄폐물
        Prop(bx, by, 10, 11, "sandbags"); Prop(bx, by, 13, 12, "sandbags");
        Prop(bx, by, 9, 13, "barrel_fire"); Prop(bx, by, 15, 10, "crate");
        // 골목 바닥 잔해
        Prop(bx, by, 3, 5, "trash"); Prop(bx, by, 20, 18, "trash"); Prop(bx, by, 8, 7, "debris"); Prop(bx, by, 15, 16, "debris");
        Prop(bx, by, 0, 6, "barrel_hazard"); Prop(bx, by, 23, 17, "barrel_hazard");
    }

    // ===================== 도우미 =====================
    private static int LX(int bx, int ix) => bx * Period + LotOffset + ix;
    private static int LY(int by, int iy) => by * Period + LotOffset + iy;

    private static void ClearLot(int bx, int by)
    {
        for (int ix = 0; ix < LotSize; ix++)
            for (int iy = 0; iy < LotSize; iy++)
            {
                var c = new Vector3Int(LX(bx, ix), LY(by, iy), 0);
                decor.SetTile(c, null);
                walls.SetTile(c, null);
            }
    }

    private static TileBase Get(string name)
    {
        if (cache.TryGetValue(name, out TileBase t)) return t;
        t = AssetDatabase.LoadAssetAtPath<TileBase>($"{TileDir}/{name}.asset");
        cache[name] = t;
        return t;
    }

    // 변형 타일(이름0~2)이 있으면 랜덤
    private static TileBase GetVariant(string name)
    {
        TileBase t = Get(name);
        if (t != null) return t;
        return Get(name + rng.Next(3)) ?? Get(name + "0");
    }

    private static void Floor(int bx, int by, int ix0, int iy0, int ix1, int iy1, params (string tile, float weight)[] mix)
    {
        float total = 0f;
        foreach (var m in mix) total += m.weight;
        for (int ix = ix0; ix <= ix1; ix++)
            for (int iy = iy0; iy <= iy1; iy++)
            {
                float r = (float)rng.NextDouble() * total;
                string tile = mix[mix.Length - 1].tile;
                foreach (var m in mix) { if (r < m.weight) { tile = m.tile; break; } r -= m.weight; }
                ground.SetTile(new Vector3Int(LX(bx, ix), LY(by, iy), 0), GetVariant(tile));
            }
    }

    private static void Wall(int bx, int by, int ix, int iy, string tile)
    {
        var c = new Vector3Int(LX(bx, ix), LY(by, iy), 0);
        walls.SetTile(c, Get(tile));
        decor.SetTile(c, null);
    }

    private static void Prop(int bx, int by, int ix, int iy, string tile)
    {
        var c = new Vector3Int(LX(bx, ix), LY(by, iy), 0);
        if (walls.GetTile(c) != null) return;
        decor.SetTile(c, Get(tile));
    }

    private static void Scatter(int bx, int by, int ix0, int iy0, int ix1, int iy1, int count, params string[] tiles)
    {
        for (int n = 0; n < count; n++)
        {
            int ix = rng.Next(ix0, ix1 + 1), iy = rng.Next(iy0, iy1 + 1);
            var c = new Vector3Int(LX(bx, ix), LY(by, iy), 0);
            if (walls.GetTile(c) != null || decor.GetTile(c) != null) continue;
            decor.SetTile(c, Get(tiles[rng.Next(tiles.Length)]));
        }
    }
}
