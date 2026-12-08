using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 시연테스트-임성원 때 정한 값 되살리기:
//   설계도 줍기 = 아무 설계도 3개 / 타워 제작 = 아무 타워나 인정 / 현상금 = 20점마다, 첫 보상부터 철 세트
public static class RestoreQuestSettings
{
    const string BlueprintTip =
        "<color=#ffb35a>설계도</color> 3개를 모두 주우세요. 설계도가 있어야 그 타워를 만들 수 있어요. 미니맵에서 <color=#ffb35a>금색으로 반짝이는</color> 것이 설계도예요.";
    const string PlaceTip =
        "제작창에서 <color=#ffb35a>아무 타워</color>나 골라 <color=#ffb35a>제작</color>을 누른 뒤 <color=#ffb35a>마우스 왼쪽</color>으로 원하는 곳에 설치하세요. 적이 오면 타워가 알아서 공격합니다.";

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Play Mode is on - stop it first";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Alpha") return "Active scene is " + scene.name;
        var qm = Object.FindAnyObjectByType<QuestManager>();
        var so = new SerializedObject(qm);
        var quests = so.FindProperty("quests");
        string log = "";
        for (int i = 0; i < quests.arraySize; i++)
        {
            var q = quests.GetArrayElementAtIndex(i);
            var type = q.FindPropertyRelative("type");
            string n = type.enumNames[type.enumValueIndex];
            if (n == "ObtainBlueprint" && q.FindPropertyRelative("tutorialOnly").boolValue)
            {
                q.FindPropertyRelative("amount").intValue = 3;
                q.FindPropertyRelative("towerBlueprint").objectReferenceValue = null;   // 아무 설계도나 인정
                q.FindPropertyRelative("tip").stringValue = BlueprintTip;
                log += $"#{i} 설계도 줍기 -> 3개; ";
            }
            else if (n == "PlaceTower")
            {
                q.FindPropertyRelative("title").stringValue = "타워 제작";
                q.FindPropertyRelative("anyTower").boolValue = true;
                q.FindPropertyRelative("tip").stringValue = PlaceTip;
                log += $"#{i} 타워 제작 (아무 타워); ";
            }
        }
        so.FindProperty("bountyBasePoints").intValue = 20;
        so.FindProperty("bountyPointsStep").intValue = 0;
        so.FindProperty("bountyUpgradeStartAt").intValue = 1;
        so.ApplyModifiedProperties();
        log += "bounty 20pt/step0/iron from 1st; ";
        EditorSceneManager.MarkSceneDirty(scene);
        return log + "saved " + EditorSceneManager.SaveScene(scene);
    }
}
