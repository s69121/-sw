using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Alpha 씬: 연구 일지 오브젝트·퀘스트 제거 + QuestManager 포탈 목록을 PortalManager 포탈과 연결
public static class PortalLink
{
    public static string Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Alpha")
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Alpha.unity", OpenSceneMode.Single);
        var log = new System.Text.StringBuilder();

        // 1) 연구 일지 오브젝트 (스크립트 삭제로 Missing 상태)
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true).ToArray())
                if (t != null && t.name.Contains("연구 일지"))
                {
                    log.AppendLine("removed object: " + t.name);
                    Object.DestroyImmediate(t.gameObject);
                }

        var qm = Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        var pm = Object.FindFirstObjectByType<PortalManager>(FindObjectsInactive.Include);
        var so = new SerializedObject(qm);

        // 2) '연구 일지 읽기' 퀘스트 제거 (보상은 연구소 포탈 안정화 보상으로 옮김)
        var quests = so.FindProperty("quests");
        var journalRewards = new System.Collections.Generic.List<(Object item, int amount)>();
        for (int i = quests.arraySize - 1; i >= 0; i--)
        {
            var q = quests.GetArrayElementAtIndex(i);
            if (q.FindPropertyRelative("type").intValue != (int)QuestType.ReadJournal) continue;
            var rw = q.FindPropertyRelative("rewards");
            for (int r = 0; r < rw.arraySize; r++)
                journalRewards.Add((rw.GetArrayElementAtIndex(r).FindPropertyRelative("item").objectReferenceValue,
                                    rw.GetArrayElementAtIndex(r).FindPropertyRelative("amount").intValue));
            log.AppendLine("removed quest: " + q.FindPropertyRelative("title").stringValue);
            quests.DeleteArrayElementAtIndex(i);
        }

        // 3) 포탈 목록
        var portals = so.FindProperty("portals");
        (string zone, Transform anchor, int danger)[] defs =
        {
            ("경찰서", pm.police.anchor, 1),
            ("공장", pm.factory.anchor, 2),
            ("연구소", pm.lab.anchor, 3),
        };
        portals.arraySize = defs.Length;
        for (int i = 0; i < defs.Length; i++)
        {
            var p = portals.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("zoneName").stringValue = defs[i].zone;
            p.FindPropertyRelative("bosses").arraySize = 0;   // PortalSiegeManager 2단계 중간보스로 자동
            p.FindPropertyRelative("portal").objectReferenceValue = defs[i].anchor;
            p.FindPropertyRelative("radius").floatValue = 0f;
            p.FindPropertyRelative("danger").intValue = defs[i].danger;
            p.FindPropertyRelative("tip").stringValue =
                "<color=#ff6a6a>포탈</color>을 제거해 구역을 <color=#ffb35a>안정화</color>해야 {구역}에서 나갈 수 있습니다.";
            var rewards = p.FindPropertyRelative("rewards");
            var list = defs[i].zone == "연구소" ? journalRewards : new System.Collections.Generic.List<(Object, int)>();
            rewards.arraySize = list.Count;
            for (int r = 0; r < list.Count; r++)
            {
                rewards.GetArrayElementAtIndex(r).FindPropertyRelative("item").objectReferenceValue = list[r].Item1;
                rewards.GetArrayElementAtIndex(r).FindPropertyRelative("amount").intValue = list[r].Item2;
            }
            log.AppendLine($"portal {defs[i].zone}: anchor={(defs[i].anchor ? defs[i].anchor.name : "null")} rewards={list.Count}");
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("saved");
        return log.ToString();
    }
}
