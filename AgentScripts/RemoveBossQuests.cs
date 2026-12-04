using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RemoveBossQuests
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
            QuestManager qm = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                qm = root.GetComponentInChildren<QuestManager>(true);
                if (qm != null) break;
            }
            if (qm == null) return "QuestManager 없음";

            var so = new SerializedObject(qm);
            var quests = so.FindProperty("quests");
            for (int i = quests.arraySize - 1; i >= 0; i--)
            {
                string t = quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue;
                if (t == "외눈박이 거인 처치하기" || t == "네크로맨서 처치하기")
                {
                    quests.DeleteArrayElementAtIndex(i);
                    sb.AppendLine($"삭제: {t}");
                }
            }
            so.ApplyModifiedProperties();
            for (int i = 0; i < quests.arraySize; i++)
                sb.AppendLine($"{i + 1}. {quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue}");

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
