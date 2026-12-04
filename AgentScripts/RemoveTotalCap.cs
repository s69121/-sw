using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// MaterialSpawner.maxTotalMaterials 를 0(전체 제한 없음)으로
public static class RemoveTotalCap
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); openedHere = true; }
        bool wasDirty = scene.isDirty;
        try
        {
            MaterialSpawner ms = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                ms = root.GetComponentInChildren<MaterialSpawner>(true);
                if (ms != null) break;
            }
            if (ms == null) return "MaterialSpawner 없음";
            var so = new SerializedObject(ms);
            var p = so.FindProperty("maxTotalMaterials");
            int before = p.intValue;
            p.intValue = 0;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            string save = !wasDirty ? $"saved={EditorSceneManager.SaveScene(scene)}" : "씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음";
            return $"maxTotalMaterials {before} -> 0, openedHere={openedHere}, {save}";
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
