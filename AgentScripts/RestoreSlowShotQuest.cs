using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 시연테스트-임성원 브랜치 씬에 있던 '표적 지시'(냉각 캡슐) 튜토리얼 퀘스트 + 연습용 고블린 컴포넌트를 되살림
public static class RestoreSlowShotQuest
{
    const string Tip =
        "연습용 <color=#ffb35a>고블린</color>이 타워 옆에 나타났어요! <color=#ffb35a>왼쪽 클릭</color>으로 냉각 캡슐을 쏴서 맞혀 보세요. " +
        "타워는 원래 가까운 적부터 쏘지만, <color=#ffb35a>맞힌 적</color>을 먼저 공격해요.";

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Play Mode is on - stop it first";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Alpha") return "Active scene is " + scene.name;
        var qm = Object.FindAnyObjectByType<QuestManager>();
        if (qm == null) return "QuestManager not found";

        var gear = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath("27e3775034915f74e9607c15ff3d30e7"));
        var rusty = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath("24518d14ed4aa0f41b49a33415207c18"));
        var goblin = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath("fcf9edd959da8824f9a3eb246e895fe2"));
        if (gear == null || rusty == null || goblin == null) return $"asset missing gear={gear} rusty={rusty} goblin={goblin}";

        string log = "";
        var so = new SerializedObject(qm);
        var quests = so.FindProperty("quests");
        int place = -1, existing = -1;
        for (int i = 0; i < quests.arraySize; i++)
        {
            var type = quests.GetArrayElementAtIndex(i).FindPropertyRelative("type");
            string n = type.enumNames[type.enumValueIndex];
            if (n == "PlaceTower" && place < 0) place = i;
            if (n == "SlowShotEnemy") existing = i;
        }
        if (existing >= 0) log += $"quest already at #{existing}; ";
        else if (place < 0) return "PlaceTower quest not found";
        else
        {
            int at = place + 1;
            quests.InsertArrayElementAtIndex(place);           // place 복제가 place+1에 생김 → 내용을 덮어씀
            var q = quests.GetArrayElementAtIndex(at);
            q.FindPropertyRelative("title").stringValue = "표적 지시";
            var type = q.FindPropertyRelative("type");
            type.enumValueIndex = System.Array.IndexOf(type.enumNames, "SlowShotEnemy");
            q.FindPropertyRelative("materials").arraySize = 0;
            q.FindPropertyRelative("enemyPrefab").objectReferenceValue = null;
            q.FindPropertyRelative("location").objectReferenceValue = null;
            q.FindPropertyRelative("radius").floatValue = 2f;
            q.FindPropertyRelative("zoneName").stringValue = "";
            q.FindPropertyRelative("item").objectReferenceValue = null;
            q.FindPropertyRelative("towerBlueprint").objectReferenceValue = null;
            q.FindPropertyRelative("anyTower").boolValue = false;
            q.FindPropertyRelative("amount").intValue = 3;
            var rewards = q.FindPropertyRelative("rewards");
            rewards.arraySize = 2;
            rewards.GetArrayElementAtIndex(0).FindPropertyRelative("item").objectReferenceValue = gear;
            rewards.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue = 2;
            rewards.GetArrayElementAtIndex(1).FindPropertyRelative("item").objectReferenceValue = rusty;
            rewards.GetArrayElementAtIndex(1).FindPropertyRelative("amount").intValue = 2;
            q.FindPropertyRelative("tip").stringValue = Tip;
            q.FindPropertyRelative("tutorialOnly").boolValue = true;
            log += $"inserted quest at #{at}; ";
        }
        so.ApplyModifiedProperties();

        var practice = qm.GetComponent<TutorialTargetPractice>();
        if (practice == null) { practice = Undo.AddComponent<TutorialTargetPractice>(qm.gameObject); log += "added TutorialTargetPractice; "; }
        else log += "TutorialTargetPractice already there; ";
        var pso = new SerializedObject(practice);
        pso.FindProperty("practicePrefab").objectReferenceValue = goblin.GetComponent<Enemy>();
        pso.FindProperty("count").intValue = 3;
        pso.FindProperty("healthMultiplier").floatValue = 4f;
        pso.FindProperty("respawnDelay").floatValue = 2.5f;
        pso.ApplyModifiedProperties();
        log += $"practicePrefab={pso.FindProperty("practicePrefab").objectReferenceValue}; ";

        EditorSceneManager.MarkSceneDirty(scene);
        return log + "saved " + EditorSceneManager.SaveScene(scene);
    }
}
