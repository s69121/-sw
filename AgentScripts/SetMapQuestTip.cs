using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// '지도에서 아이템 확인하기'(OpenMap) 퀘스트 TIP: 지도 목록 클릭 + 미니맵 방향 화살표 안내
public static class SetMapQuestTip
{
    const string Tip =
        "<color=#ffb35a>M</color>을 눌러 지도를 열고, 목록에서 <color=#ffb35a>아이템을 누르세요</color>. " +
        "고른 아이템은 지도에 표시되고, <color=#7fdcff>미니맵</color>에도 그 아이템 쪽을 가리키는 <color=#7fdcff>화살표</color>가 떠요.";

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Play Mode is on - stop it first";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Alpha") return "Active scene is " + scene.name;
        var qm = Object.FindAnyObjectByType<QuestManager>();
        var so = new SerializedObject(qm);
        var quests = so.FindProperty("quests");
        string result = "OpenMap quest not found";
        for (int i = 0; i < quests.arraySize; i++)
        {
            var q = quests.GetArrayElementAtIndex(i);
            var type = q.FindPropertyRelative("type");
            if (type.enumNames[type.enumValueIndex] != "OpenMap") continue;
            q.FindPropertyRelative("tip").stringValue = Tip;
            result = $"#{i} {q.FindPropertyRelative("title").stringValue}: tip updated";
        }
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);
        return result + ", saved " + EditorSceneManager.SaveScene(scene);
    }
}
