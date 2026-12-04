using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AddBossQuests
{
    public static string Run()
    {
        var sb = new StringBuilder();
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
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

            var giant = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Giant.prefab")?.GetComponent<Enemy>();
            var necro = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Necromancer.prefab")?.GetComponent<Enemy>();
            if (giant == null || necro == null) return "보스 프리팹/Enemy 없음";

            var so = new SerializedObject(qm);
            var quests = so.FindProperty("quests");
            for (int i = 0; i < quests.arraySize; i++)
            {
                string t = quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue;
                if (t.Contains("거인 처치") || t.Contains("네크로맨서 처치")) return $"이미 있음: {t}";
            }

            int labIndex = -1;
            for (int i = 0; i < quests.arraySize; i++)
                if (quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue == "연구소로 가기") labIndex = i;
            if (labIndex < 0) return "'연구소로 가기' 퀘스트 없음";

            // 거인: '연구소로 가기' 앞 / 네크로맨서: 맨 끝
            Insert(quests, labIndex, "외눈박이 거인 처치하기", giant,
                "2번째 밤이 끝날 무렵 외눈박이 거인이 나타난다. 쓰러뜨리면 버프타워 설계도를 떨어뜨린다!");
            Insert(quests, quests.arraySize, "네크로맨서 처치하기", necro,
                "4번째 밤이 끝날 무렵 네크로맨서가 나타난다. 쓰러뜨리면 폭탄타워 설계도를 떨어뜨린다!");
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

    static void Insert(SerializedProperty quests, int index, string title, Enemy boss, string tip)
    {
        quests.InsertArrayElementAtIndex(index); // 앞 요소 복사본이 생기므로 모든 필드를 다시 설정
        var q = quests.GetArrayElementAtIndex(index);
        q.FindPropertyRelative("title").stringValue = title;
        q.FindPropertyRelative("type").enumValueIndex = (int)QuestType.DefeatEnemy;
        q.FindPropertyRelative("materials").arraySize = 0;
        q.FindPropertyRelative("enemyPrefab").objectReferenceValue = boss;
        q.FindPropertyRelative("location").objectReferenceValue = null;
        q.FindPropertyRelative("radius").floatValue = 2f;
        q.FindPropertyRelative("zoneName").stringValue = "";
        q.FindPropertyRelative("item").objectReferenceValue = null;
        q.FindPropertyRelative("towerBlueprint").objectReferenceValue = null;
        q.FindPropertyRelative("amount").intValue = 1;
        q.FindPropertyRelative("rewards").arraySize = 0;
        q.FindPropertyRelative("tip").stringValue = tip;
        q.FindPropertyRelative("tutorialOnly").boolValue = false;
    }
}
