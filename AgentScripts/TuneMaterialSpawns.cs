using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TuneMaterialSpawns
{
    // label 앞부분 → (주기초, 개수, 최대 개수)
    static readonly Dictionary<string, (float interval, int count, int maxAlive)> Settings = new Dictionary<string, (float, int, int)>
    {
        { "기어",       (30f, 3, 20) },
        { "녹슨부품",   (30f, 3, 20) },
        { "철광석",     (30f, 3, 25) },
        { "화약",       (30f, 3, 10) },
        { "신비한 풀",  (30f, 3, 8) },
        { "나무",       (30f, 3, 8) },
        { "배터리",     (30f, 3, 12) },
        { "폭약",       (30f, 3, 12) },
        { "운석",       (60f, 1, 3) },
        { "티타늄",     (30f, 2, 10) },
        { "이상한물약", (60f, 1, 3) },
        { "칼날",       (60f, 2, 6) },   // 스폰은 그대로, 최대 개수만 (사용 여부 미정)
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
        sb.AppendLine($"openedHere={openedHere} dirtyBefore={wasDirty}");
        try
        {
            MaterialSpawner spawner = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                spawner = root.GetComponentInChildren<MaterialSpawner>(true);
                if (spawner != null) break;
            }
            if (spawner == null) return "MaterialSpawner 없음";

            var so = new SerializedObject(spawner);
            var rules = so.FindProperty("rules");
            var done = new HashSet<string>();
            for (int i = 0; i < rules.arraySize; i++)
            {
                var r = rules.GetArrayElementAtIndex(i);
                string label = r.FindPropertyRelative("label").stringValue;
                foreach (var kv in Settings)
                {
                    if (!label.StartsWith(kv.Key)) continue;
                    r.FindPropertyRelative("overrideSettings").boolValue = true;
                    r.FindPropertyRelative("interval").floatValue = kv.Value.interval;
                    r.FindPropertyRelative("count").intValue = kv.Value.count;
                    r.FindPropertyRelative("maxAlive").intValue = kv.Value.maxAlive;
                    sb.AppendLine($"{label}: {kv.Value.interval}초 / {kv.Value.count}개 / 최대 {kv.Value.maxAlive}");
                    done.Add(kv.Key);
                    break;
                }
            }
            foreach (var k in Settings.Keys) if (!done.Contains(k)) sb.AppendLine($"못 찾음: {k}");
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
