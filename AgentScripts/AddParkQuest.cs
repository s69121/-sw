using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// '공장 발전기 돌리기' 바로 뒤에 '공원에서 설계도 찾기' (버프타워 설계도 획득) 퀘스트 추가
public static class AddParkQuest
{
    const string Title = "공원에서 설계도 찾기";
    const string AfterTitle = "공장 발전기 돌리기";
    const string Tip = "공원 한가운데 <color=#ffb35a>빛나는 설계도</color>를 주우세요. 근처의 나무·신비한 풀도 챙겨 두면 버프타워를 지을 수 있어요.";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var buff = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/pref/Material/TowerData/BuffTower.asset");
        if (buff == null) return "BuffTower.asset 없음";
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
            int after = -1;
            for (int i = 0; i < quests.arraySize; i++)
            {
                string t = quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue;
                if (t == Title) return $"이미 있음 (index {i})";
                if (t == AfterTitle) after = i;
            }
            if (after < 0) return $"'{AfterTitle}' 퀘스트를 못 찾음";

            int idx = after + 1;
            quests.InsertArrayElementAtIndex(after);   // after 위치에 복사본 생성 → 복사본을 after+1 로 이동
            quests.MoveArrayElement(after, idx);
            var q = quests.GetArrayElementAtIndex(idx);
            // 복사된 값 전부 초기화
            q.FindPropertyRelative("title").stringValue = Title;
            q.FindPropertyRelative("type").intValue = (int)QuestType.ObtainBlueprint;
            q.FindPropertyRelative("materials").arraySize = 0;
            q.FindPropertyRelative("enemyPrefab").objectReferenceValue = null;
            q.FindPropertyRelative("location").objectReferenceValue = null;
            q.FindPropertyRelative("radius").floatValue = 2f;
            q.FindPropertyRelative("zoneName").stringValue = "";
            q.FindPropertyRelative("item").objectReferenceValue = null;
            q.FindPropertyRelative("towerBlueprint").objectReferenceValue = buff;
            q.FindPropertyRelative("amount").intValue = 1;
            q.FindPropertyRelative("rewards").arraySize = 0;
            q.FindPropertyRelative("tip").stringValue = Tip;
            q.FindPropertyRelative("tutorialOnly").boolValue = false;
            so.ApplyModifiedProperties();

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < quests.arraySize; i++)
            {
                var e = quests.GetArrayElementAtIndex(i);
                sb.AppendLine($"[{i}] {e.FindPropertyRelative("title").stringValue} / {(QuestType)e.FindPropertyRelative("type").intValue}");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            string save = !wasDirty ? $"saved={EditorSceneManager.SaveScene(scene)}" : "씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음";
            return sb + save;
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
