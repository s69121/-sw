using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CapsuleTip
{
    // 씬의 퀘스트 TIP에서 '둔화탄'을 '냉각 캡슐'로 바꾸고 저장
    public static string Apply()
    {
        var qm = Object.FindAnyObjectByType<QuestManager>();
        var f = typeof(QuestManager).GetField("quests", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        var arr = (System.Array)f.GetValue(qm);
        Undo.RecordObject(qm, "냉각 캡슐 이름");
        string log = "";
        foreach (QuestDefinition q in arr)
        {
            if (q.tip == null || !q.tip.Contains("둔화탄")) continue;
            q.tip = q.tip.Replace("둔화탄을", "냉각 캡슐을").Replace("둔화탄", "냉각 캡슐");
            log += q.title + ": " + q.tip + "\n";
        }
        EditorUtility.SetDirty(qm);
        EditorSceneManager.MarkSceneDirty(qm.gameObject.scene);
        EditorSceneManager.SaveScene(qm.gameObject.scene);
        return log == "" ? "nothing" : log;
    }
}
