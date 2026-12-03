using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

// 읽기 전용: MaterialSpawner 규칙을 출력 (씬 수정/저장 안 함)
public static class SpawnProbe
{
    public static string Run()
    {
        var sb = new StringBuilder();
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); openedHere = true; }
        try
        {
            MaterialSpawner ms = null;
            CityMap map = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (ms == null) ms = root.GetComponentInChildren<MaterialSpawner>(true);
                if (map == null) map = root.GetComponentInChildren<CityMap>(true);
            }
            if (ms == null) return "MaterialSpawner 없음";
            sb.AppendLine($"global interval={ms.spawnInterval} count={ms.spawnCount} maxTotal={ms.maxTotalMaterials} onStart={ms.spawnOnStart}");
            sb.AppendLine("excluded=" + string.Join(",", ms.excludedZones));
            foreach (var r in ms.rules)
            {
                sb.AppendLine($"- {r.label} | prefab={(r.prefab ? r.prefab.name : "null")} | zone='{r.zoneName}' danger={r.dangerousOnly} " +
                              $"| override={r.overrideSettings} {r.interval}s x{r.count} max={r.maxAlive}");
            }
            if (map != null)
                foreach (var z in map.zones) sb.AppendLine($"zone {z.name} {z.rect}");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
