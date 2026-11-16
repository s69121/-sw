using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RemoveBuildingTrap
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/TestScene 1.unity") return "ABORT: active scene is " + scene.path;
        int removed = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var m in root.GetComponentsInChildren<BuildingTrapManager>(true))
            {
                Object.DestroyImmediate(m.gameObject);
                removed++;
            }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"removed {removed} BuildingTrapManager object(s), saved";
    }
}
