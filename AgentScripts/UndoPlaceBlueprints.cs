using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class UndoPlaceBlueprints
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var sb = new StringBuilder();
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); openedHere = true; }
        bool wasDirty = scene.isDirty;
        try
        {
            var names = new HashSet<string> { "에너지타워청사진 (연구소)", "충격파타워청사진 (연구소)" };
            var targets = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (names.Contains(t.name)) targets.Add(t.gameObject);
            if (targets.Count == 0) return "삭제할 설계도 없음";
            foreach (var go in targets)
            {
                sb.AppendLine($"삭제: {go.name} at {go.transform.position}");
                Undo.DestroyObjectImmediate(go);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
