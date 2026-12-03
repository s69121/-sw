using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RestoreMapQuest
{
    const string MapTitle = "지도에서 아이템 확인하기";
    const string MapTip =
        "<color=#ffb35a>M</color>을 눌러 지도를 열고 표시한 재료의 위치를 확인하세요. 지도 목록에서 <color=#ffb35a>아이템을 눌러도</color> 위치가 표시됩니다.";

    static int Find(SerializedProperty quests, string title)
    {
        for (int i = 0; i < quests.arraySize; i++)
            if (quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue == title) return i;
        return -1;
    }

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
            QuestManager qm = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                qm = root.GetComponentInChildren<QuestManager>(true);
                if (qm != null) break;
            }
            if (qm == null) return "QuestManager 없음";

            var so = new SerializedObject(qm);
            var quests = so.FindProperty("quests");
            int track = Find(quests, "재료 위치 표시하기");
            if (track < 0) return "'재료 위치 표시하기' 퀘스트 없음";

            int map = Find(quests, MapTitle);
            if (map < 0)
            {
                quests.InsertArrayElementAtIndex(track);   // 복사본이 track+1 에 생김
                var q = quests.GetArrayElementAtIndex(track + 1);
                q.FindPropertyRelative("title").stringValue = MapTitle;
                q.FindPropertyRelative("type").intValue = (int)QuestType.OpenMap;
                q.FindPropertyRelative("tip").stringValue = MapTip;
                q.FindPropertyRelative("tutorialOnly").boolValue = true;
                q.FindPropertyRelative("rewards").arraySize = 0;
                sb.AppendLine("추가: " + MapTitle);
            }
            else if (map != track + 1) quests.MoveArrayElement(map, track + 1);

            so.ApplyModifiedProperties();
            for (int i = 0; i < quests.arraySize; i++)
            {
                var q = quests.GetArrayElementAtIndex(i);
                sb.AppendLine($"{i + 1}. {q.FindPropertyRelative("title").stringValue}" +
                    (q.FindPropertyRelative("tutorialOnly").boolValue ? "  (튜토리얼)" : ""));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
