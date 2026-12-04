using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ReorderTutorialQuests2
{
    const string TrackTitle = "재료 위치 표시하기";
    const string TrackTip =
        "제작창의 <color=#ffb35a>타워</color> 탭에서 만들 타워를 고른 뒤, 필요한 <color=#ffb35a>재료 그림</color>을 누르면 지도와 미니맵에 위치가 표시됩니다.";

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

            int bp = Find(quests, "설계도 줍기");
            int craft = Find(quests, "제작창 열기");
            int mat = Find(quests, "타워 제작 재료 모으기");
            if (bp < 0 || craft < 0 || mat < 0) return "설계도 줍기 / 제작창 열기 / 재료 모으기 중 없는 퀘스트가 있음";

            // 1) 제작창 열기 → 2번
            if (craft != bp + 1) quests.MoveArrayElement(craft, bp + 1);
            craft = Find(quests, "제작창 열기");

            // 2) 재료 위치 표시하기 → 3번 (없으면 제작창 열기를 복사해서 만듦)
            int track = Find(quests, TrackTitle);
            if (track < 0)
            {
                quests.InsertArrayElementAtIndex(craft);   // 복사본이 craft+1 에 생김
                var q = quests.GetArrayElementAtIndex(craft + 1);
                q.FindPropertyRelative("title").stringValue = TrackTitle;
                q.FindPropertyRelative("type").intValue = (int)QuestType.TrackItem;
                q.FindPropertyRelative("materials").arraySize = 0;
                q.FindPropertyRelative("enemyPrefab").objectReferenceValue = null;
                q.FindPropertyRelative("location").objectReferenceValue = null;
                q.FindPropertyRelative("zoneName").stringValue = "";
                q.FindPropertyRelative("item").objectReferenceValue = null;
                q.FindPropertyRelative("towerBlueprint").objectReferenceValue = null;
                q.FindPropertyRelative("amount").intValue = 1;
                q.FindPropertyRelative("rewards").arraySize = 0;
                q.FindPropertyRelative("tip").stringValue = TrackTip;
                q.FindPropertyRelative("tutorialOnly").boolValue = true;
                sb.AppendLine("추가: " + TrackTitle);
            }
            else if (track != craft + 1) quests.MoveArrayElement(track, craft + 1);
            track = Find(quests, TrackTitle);

            // 3) 재료 모으기 → 4번
            mat = Find(quests, "타워 제작 재료 모으기");
            if (mat != track + 1) quests.MoveArrayElement(mat, track + 1);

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
