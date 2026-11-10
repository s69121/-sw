using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DisableOldMapGen
{
    const string MapPath = "Assets/Scenes/TestScene.unity";

    public static string State()
    {
        Scene s = SceneManager.GetActiveScene();
        return $"{s.path} dirty={s.isDirty}";
    }

    public static string Run()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.path != MapPath)
        {
            if (active.isDirty) return "ABORT: unsaved changes in " + active.path;
            EditorSceneManager.OpenScene(MapPath, OpenSceneMode.Single);
        }
        Scene map = SceneManager.GetActiveScene();
        string log = "";
        foreach (var root in map.GetRootGameObjects())
            foreach (var gen in root.GetComponentsInChildren<RandomMapGenerator>(true))
            {
                gen.gameObject.SetActive(false);
                log += $"disabled {gen.gameObject.name}\n";
            }
        foreach (var root in map.GetRootGameObjects())
            foreach (var ws in root.GetComponentsInChildren<WaveSystem>(true))
            {
                ws.mapGenerator = null;
                EditorUtility.SetDirty(ws);
                log += $"WaveSystem.mapGenerator cleared, playerTarget={(ws.playerTarget ? ws.playerTarget.name : "null")}\n";
            }
        EditorSceneManager.MarkSceneDirty(map);
        EditorSceneManager.SaveScene(map);
        return log + "saved";
    }
}
