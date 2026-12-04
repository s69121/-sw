using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 재료별 최대 개수(maxAlive) 설정. 칼날은 건드리지 않음
public static class SetMaterialCaps
{
    static readonly Dictionary<string, int> Caps = new Dictionary<string, int>
    {
        { "철광석", 30 }, { "기어", 25 }, { "녹슨부품", 25 },
        { "화약", 8 }, { "배터리", 12 }, { "폭약", 12 },
        { "티타늄", 10 }, { "운석", 3 },
        { "나무", 6 }, { "신비한 풀", 6 }, { "이상한물약", 3 },
    };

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
            MaterialSpawner ms = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                ms = root.GetComponentInChildren<MaterialSpawner>(true);
                if (ms != null) break;
            }
            if (ms == null) return "MaterialSpawner 없음";
            var so = new SerializedObject(ms);
            var rules = so.FindProperty("rules");
            for (int i = 0; i < rules.arraySize; i++)
            {
                var r = rules.GetArrayElementAtIndex(i);
                var prefab = r.FindPropertyRelative("prefab").objectReferenceValue;
                string label = r.FindPropertyRelative("label").stringValue;
                if (prefab == null || !Caps.TryGetValue(prefab.name, out int cap)) { sb.AppendLine($"유지: {label}"); continue; }
                var max = r.FindPropertyRelative("maxAlive");
                sb.AppendLine($"{label}: {max.intValue} -> {cap}");
                max.intValue = cap;
            }
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            sb.AppendLine(!wasDirty ? $"saved={EditorSceneManager.SaveScene(scene)}" : "씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
