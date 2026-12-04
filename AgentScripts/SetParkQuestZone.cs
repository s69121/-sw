using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// '공원에서 설계도 찾기' 퀘스트의 구역 이름을 '공원'으로 (방향 화살표가 공원 가운데를 가리키게)
public static class SetParkQuestZone
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); openedHere = true; }
        bool wasDirty = scene.isDirty;
        try
        {
            QuestManager qm = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                qm = root.GetComponentInChildren<QuestManager>(true);
                if (qm != null) break;
            }
            if (qm == null) return "QuestManager 없음";
            var so = new SerializedObject(qm);
            var quests = so.FindProperty("quests");
            for (int i = 0; i < quests.arraySize; i++)
            {
                var q = quests.GetArrayElementAtIndex(i);
                if (q.FindPropertyRelative("title").stringValue != "공원에서 설계도 찾기") continue;
                q.FindPropertyRelative("zoneName").stringValue = "공원";
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(scene);
                string save = !wasDirty ? $"saved={EditorSceneManager.SaveScene(scene)}" : "씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음";
                return $"[{i}] zoneName=공원, {save}";
            }
            return "공원 퀘스트 없음";
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
