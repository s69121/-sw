using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FixQuestTips
{
    public static string Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var qm = Object.FindAnyObjectByType<QuestManager>(FindObjectsInactive.Include);
        var so = new SerializedObject(qm);
        var quests = so.FindProperty("quests");
        var log = new System.Text.StringBuilder();
        for (int i = 0; i < quests.arraySize; i++)
        {
            var q = quests.GetArrayElementAtIndex(i);
            var tip = q.FindPropertyRelative("tip");
            string before = tip.stringValue;
            string after = before
                .Replace(" 버프타워 설계도는 <color=#ffb35a>2번째 밤의 보스</color>가 떨어뜨립니다.",
                         " 버프타워 설계도는 <color=#ffb35a>M 지도의 설계도 신호</color>로 찾아보세요.")
                .Replace("웨이브 중에는 이 방법이 안전해요.", "밤이나 포탈 전투 중에는 이 방법이 안전해요.");
            if (after == before) continue;
            tip.stringValue = after;
            log.AppendLine(q.FindPropertyRelative("title").stringValue + " -> " + after);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return log.ToString();
    }
}
