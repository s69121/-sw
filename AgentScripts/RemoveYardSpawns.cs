using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 야적장 전용 스폰 규칙 삭제 + 전체 재료 제한 30 복구 + tip 에서 야적장 문구 제거
public static class RemoveYardSpawns
{
    const string MaterialsTip =
        "기본 재료는 도시 곳곳에 흩어져 있습니다. 재료 위치는 <color=#ffb35a>M</color> 지도와 미니맵에서 확인하세요. 이미 가진 재료도 인정됩니다.";
    const string DemonTip =
        "마왕이 오기 전에 재료를 모아 두세요. <color=#ff6a6a>마왕이 나타나면</color> 타워를 지으세요.";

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
            MaterialSpawner ms = null;
            QuestManager qm = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (ms == null) ms = root.GetComponentInChildren<MaterialSpawner>(true);
                if (qm == null) qm = root.GetComponentInChildren<QuestManager>(true);
            }
            if (ms == null || qm == null) return "MaterialSpawner 또는 QuestManager 없음";

            var mso = new SerializedObject(ms);
            var rules = mso.FindProperty("rules");
            for (int i = rules.arraySize - 1; i >= 0; i--)
            {
                string label = rules.GetArrayElementAtIndex(i).FindPropertyRelative("label").stringValue;
                if (label.Contains("(야적장)")) { rules.DeleteArrayElementAtIndex(i); sb.AppendLine("규칙 삭제: " + label); }
            }
            var cap = mso.FindProperty("maxTotalMaterials");
            sb.AppendLine($"maxTotalMaterials {cap.intValue} -> 30");
            cap.intValue = 30;
            mso.ApplyModifiedProperties();

            var qso = new SerializedObject(qm);
            var quests = qso.FindProperty("quests");
            for (int i = 0; i < quests.arraySize; i++)
            {
                var q = quests.GetArrayElementAtIndex(i);
                var tip = q.FindPropertyRelative("tip");
                if (!tip.stringValue.Contains("야적장")) continue;
                string title = q.FindPropertyRelative("title").stringValue;
                tip.stringValue = title == "마왕 쓰러뜨리기" ? DemonTip : MaterialsTip;
                sb.AppendLine($"tip 수정: {title}");
            }
            qso.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
