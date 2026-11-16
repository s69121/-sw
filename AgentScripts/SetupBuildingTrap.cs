using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupBuildingTrap
{
    const string ScenePath = "Assets/Scenes/TestScene 1.unity";

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        Scene active = SceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (active.isDirty) return "ABORT: unsaved changes in " + active.path;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Scene scene = SceneManager.GetActiveScene();

        var mgr = Object.FindAnyObjectByType<BuildingTrapManager>(FindObjectsInactive.Include);
        if (mgr == null)
        {
            var go = new GameObject("BuildingTrapManager");
            SceneManager.MoveGameObjectToScene(go, scene);
            mgr = go.AddComponent<BuildingTrapManager>();
        }
        var skeleton = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Skeleton.prefab");
        mgr.monsters.Clear();
        mgr.monsters.Add(new BuildingTrapManager.MonsterEntry { prefab = skeleton, count = 2 });
        EditorUtility.SetDirty(mgr);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"monsters: {(skeleton ? skeleton.name : "MISSING")} x2, saved";
    }
}
