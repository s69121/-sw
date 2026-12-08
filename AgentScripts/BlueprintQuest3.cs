using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BlueprintQuest3
{
    static QuestDefinition First(out QuestManager qm)
    {
        qm = Object.FindAnyObjectByType<QuestManager>();
        var f = typeof(QuestManager).GetField("quests", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        var arr = (System.Array)f.GetValue(qm);
        return (QuestDefinition)arr.GetValue(0);
    }

    public static string Info()
    {
        var q = First(out _);
        return $"title={q.title} amount={q.amount} blueprint={(q.towerBlueprint ? q.towerBlueprint.name : "null")}\ntip={q.tip}";
    }

    public static string ApplyDefault() => Apply(
        "<color=#ffb35a>설계도</color> 3개를 모두 주우세요. 설계도가 있어야 그 타워를 만들 수 있어요. 미니맵에서 <color=#ffb35a>금색으로 반짝이는</color> 것이 설계도예요.");

    static string Apply(string tip)
    {
        var q = First(out var qm);
        Undo.RecordObject(qm, "설계도 3개 퀘스트");
        q.amount = 3;
        q.towerBlueprint = null;
        if (!string.IsNullOrEmpty(tip)) q.tip = tip;
        EditorUtility.SetDirty(qm);
        EditorSceneManager.MarkSceneDirty(qm.gameObject.scene);
        EditorSceneManager.SaveScene(qm.gameObject.scene);
        return Info();
    }
}
