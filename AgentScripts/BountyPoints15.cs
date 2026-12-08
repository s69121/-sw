using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BountyPoints15
{
    // 현상금 '첫 보상 필요 점수'를 15로 바꾸고 씬 저장
    public static string Apply()
    {
        var qm = Object.FindAnyObjectByType<QuestManager>(FindObjectsInactive.Include);
        var so = new SerializedObject(qm);
        var p = so.FindProperty("bountyBasePoints");
        int old = p.intValue;
        p.intValue = 15;
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(qm.gameObject.scene);
        EditorSceneManager.SaveScene(qm.gameObject.scene);
        return $"bountyBasePoints {old} -> {new SerializedObject(qm).FindProperty("bountyBasePoints").intValue}";
    }
}
