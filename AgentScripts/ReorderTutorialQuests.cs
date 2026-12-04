using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ReorderTutorialQuests
{
    const string MaterialsTip =
        "기지 <color=#ffb35a>오른쪽 위</color>에 기본 재료가 많이 모여 있습니다. " +
        "재료 위치는 <color=#ffb35a>M</color> 지도와 미니맵에서 확인하세요. 이미 가진 재료도 인정됩니다.";

    static int Find(SerializedProperty quests, string title)
    {
        for (int i = 0; i < quests.arraySize; i++)
            if (quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue == title) return i;
        return -1;
    }

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var sb = new StringBuilder();
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); openedHere = true; }
        bool wasDirty = scene.isDirty;
        sb.AppendLine($"openedHere={openedHere} dirtyBefore={wasDirty}");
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

            // 1) 안내 퀘스트 2개 빼기
            foreach (string t in new[] { "재료 위치 표시하기", "지도에서 아이템 확인하기" })
            {
                int i = Find(quests, t);
                if (i >= 0) { quests.DeleteArrayElementAtIndex(i); sb.AppendLine($"삭제: {t}"); }
                else sb.AppendLine($"없음: {t}");
            }

            // 2) 재료 모으기를 설계도 줍기 바로 뒤로
            int bp = Find(quests, "설계도 줍기");
            int mat = Find(quests, "타워 제작 재료 모으기");
            if (bp < 0 || mat < 0) return sb.Append("설계도 줍기/재료 모으기 퀘스트 없음").ToString();
            if (mat != bp + 1) { quests.MoveArrayElement(mat, bp + 1); sb.AppendLine("이동: 타워 제작 재료 모으기 → 2번"); }

            // 3) 재료 모으기 TIP
            mat = Find(quests, "타워 제작 재료 모으기");
            quests.GetArrayElementAtIndex(mat).FindPropertyRelative("tip").stringValue = MaterialsTip;
            so.ApplyModifiedProperties();

            for (int i = 0; i < quests.arraySize; i++)
            {
                var q = quests.GetArrayElementAtIndex(i);
                sb.AppendLine($"{i + 1}. {q.FindPropertyRelative("title").stringValue}" +
                    (q.FindPropertyRelative("tutorialOnly").boolValue ? "  (튜토리얼)" : ""));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
