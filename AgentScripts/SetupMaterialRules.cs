using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupMaterialRules
{
    const string ScenePath = "Assets/Scenes/TestScene 1.unity";
    const string PrefabDir = "Assets/pref/Material/";

    static readonly (string zone, string[] mats)[] Table =
    {
        ("공장",   new[] { "칼날", "배터리", "폭약" }),
        ("공원",   new[] { "나무", "신비한 풀" }),
        ("경찰서", new[] { "화약" }),
        ("연구소", new[] { "운석", "이상한물약", "티타늄" }),
        ("",       new[] { "기어", "녹슨부품", "철광석" }),
    };

    public static string Run()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (active.isDirty) return "ABORT: unsaved changes in " + active.path;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Scene scene = SceneManager.GetActiveScene();

        var spawners = new List<MaterialSpawner>();
        foreach (var root in scene.GetRootGameObjects())
            spawners.AddRange(root.GetComponentsInChildren<MaterialSpawner>(true));
        if (spawners.Count == 0) return "ABORT: no MaterialSpawner";

        string log = "";
        CityMap map = Object.FindAnyObjectByType<CityMap>(FindObjectsInactive.Include);
        if (map == null) log += "WARN: no CityMap in scene\n";
        else foreach (var z in map.zones) log += $"zone {z.name} {z.rect}\n";

        MaterialSpawner sp = spawners[0];
        sp.spawnInterval = 60f;
        sp.spawnCount = 2;
        sp.spawnOnStart = true;
        sp.maxTotalMaterials = 0;
        sp.blockedLayers = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        sp.rules.Clear();
        foreach (var (zone, mats) in Table)
            foreach (string m in mats)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + m + ".prefab");
                if (prefab == null) { log += $"MISSING prefab {m}\n"; continue; }
                sp.rules.Add(new MaterialSpawner.SpawnRule
                {
                    label = m + (zone == "" ? " (공통)" : $" ({zone})"),
                    prefab = prefab,
                    zoneName = zone,
                });
            }
        sp.gameObject.name = "MaterialSpawnManager";
        EditorUtility.SetDirty(sp);
        log += $"spawners={spawners.Count}, rules={sp.rules.Count}\n";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return log + "saved";
    }
}
