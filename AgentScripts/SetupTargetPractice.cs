using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupTargetPractice
{
    public static string Check()
    {
        var s = EditorSceneManager.GetActiveScene();
        return s.path + " dirty=" + s.isDirty;
    }

    public static string Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.path.EndsWith("Alpha.unity")) return "active scene is " + scene.path;
        var qm = Object.FindAnyObjectByType<QuestManager>();
        if (qm == null) return "no QuestManager";

        var so = new SerializedObject(qm);
        var quests = so.FindProperty("quests");
        int place = -1, slow = -1, quick = -1;
        for (int i = 0; i < quests.arraySize; i++)
        {
            int t = quests.GetArrayElementAtIndex(i).FindPropertyRelative("type").enumValueIndex;
            var type = (QuestType)t;
            if (type == QuestType.PlaceTower && place < 0) place = i;
            if (type == QuestType.SlowShotEnemy) slow = i;
            if (type == QuestType.QuickPlaceTower) quick = i;
        }
        if (place < 0 || slow < 0 || quick < 0) return $"missing place={place} slow={slow} quick={quick}";
        if (slow != place + 1) { quests.MoveArrayElement(slow, place + 1); slow = place + 1; }

        var q = quests.GetArrayElementAtIndex(slow);
        q.FindPropertyRelative("tutorialOnly").boolValue = true;
        q.FindPropertyRelative("tip").stringValue =
            "연습용 <color=#ffb35a>고블린</color>이 타워 옆에 나타났어요! <color=#ffb35a>왼쪽 클릭</color>으로 둔화탄을 쏴서 맞혀 보세요. " +
            "타워는 원래 가까운 적부터 쏘지만, <color=#ffb35a>맞힌 적</color>을 먼저 공격해요.";
        so.ApplyModifiedProperties();

        var tp = qm.GetComponent<TutorialTargetPractice>();
        if (tp == null) tp = Undo.AddComponent<TutorialTargetPractice>(qm.gameObject);
        var goblin = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/Goblin.prefab");
        tp.practicePrefab = goblin != null ? goblin.GetComponent<Enemy>() : null;
        EditorUtility.SetDirty(tp);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var sb = new System.Text.StringBuilder();
        so.Update();
        for (int i = 0; i < quests.arraySize; i++)
        {
            var e = quests.GetArrayElementAtIndex(i);
            sb.AppendLine(i + " " + e.FindPropertyRelative("title").stringValue + " tut=" + e.FindPropertyRelative("tutorialOnly").boolValue);
        }
        sb.AppendLine("prefab=" + (tp.practicePrefab ? tp.practicePrefab.name : "null") + " on " + qm.gameObject.name);
        return sb.ToString();
    }
}
