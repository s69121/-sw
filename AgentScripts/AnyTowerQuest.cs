using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AnyTowerQuest
{
    // '방어 타워 설치하기' → '타워 제작', 아무 타워나 인정. 씬 저장
    public static string Apply()
    {
        var qm = Object.FindAnyObjectByType<QuestManager>(FindObjectsInactive.Include);
        var so = new SerializedObject(qm);
        var list = so.FindProperty("quests");
        for (int i = 0; i < list.arraySize; i++)
        {
            var q = list.GetArrayElementAtIndex(i);
            if (q.FindPropertyRelative("type").enumValueIndex != (int)QuestType.PlaceTower) continue;
            string old = q.FindPropertyRelative("title").stringValue;
            q.FindPropertyRelative("title").stringValue = "타워 제작";
            q.FindPropertyRelative("anyTower").boolValue = true;
            q.FindPropertyRelative("tip").stringValue =
                "제작창에서 <color=#ffb35a>아무 타워</color>나 골라 <color=#ffb35a>제작</color>을 누른 뒤 <color=#ffb35a>마우스 왼쪽</color>으로 원하는 곳에 설치하세요. 적이 오면 타워가 알아서 공격합니다.";
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(qm.gameObject.scene);
            EditorSceneManager.SaveScene(qm.gameObject.scene);
            return $"#{i} '{old}' -> '타워 제작' anyTower=true";
        }
        return "PlaceTower quest not found";
    }
}
