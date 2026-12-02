using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CommonMaterialsBoost
{
    static readonly string[] Common = { "기어", "녹슨부품", "철광석" };
    static readonly Rect YardNearStart = new Rect(4f, 4f, 24f, 24f);   // 시작 지점 옆 야적장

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

            foreach (string name in Common)
            {
                int src = -1;
                bool yardExists = false;
                for (int i = 0; i < rules.arraySize; i++)
                {
                    string label = rules.GetArrayElementAtIndex(i).FindPropertyRelative("label").stringValue;
                    if (label == $"{name} (공통)") src = i;
                    if (label == $"{name} (야적장)") yardExists = true;
                }
                if (src < 0) { sb.AppendLine($"못 찾음: {name} (공통)"); continue; }

                // 맵 전체: 15초 / 5개 / 최대 40
                var r = rules.GetArrayElementAtIndex(src);
                r.FindPropertyRelative("overrideSettings").boolValue = true;
                r.FindPropertyRelative("interval").floatValue = 15f;
                r.FindPropertyRelative("count").intValue = 5;
                r.FindPropertyRelative("maxAlive").intValue = 40;
                r.FindPropertyRelative("useCustomArea").boolValue = false;
                sb.AppendLine($"{name} (공통): 15초 / 5개 / 최대 40");

                // 야적장: 20초 / 3개 / 최대 12
                if (yardExists) { sb.AppendLine($"{name} (야적장) 이미 있음"); continue; }
                rules.InsertArrayElementAtIndex(src);              // 복사본이 src+1 에 생김
                var y = rules.GetArrayElementAtIndex(src + 1);
                y.FindPropertyRelative("label").stringValue = $"{name} (야적장)";
                y.FindPropertyRelative("zoneName").stringValue = "";
                y.FindPropertyRelative("dangerousOnly").boolValue = false;
                y.FindPropertyRelative("useCustomArea").boolValue = true;
                y.FindPropertyRelative("customArea").rectValue = YardNearStart;
                y.FindPropertyRelative("overrideSettings").boolValue = true;
                y.FindPropertyRelative("interval").floatValue = 20f;
                y.FindPropertyRelative("count").intValue = 3;
                y.FindPropertyRelative("maxAlive").intValue = 12;
                sb.AppendLine($"{name} (야적장) 추가: 20초 / 3개 / 최대 12, 범위 {YardNearStart}");
            }
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
