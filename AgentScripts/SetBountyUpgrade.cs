using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// QuestManager 의 '현상금 상위 보상 타워' 에 IronTower 연결
public static class SetBountyUpgrade
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var iron = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/pref/Material/TowerData/IronTower.asset");
        if (iron == null) return "IronTower.asset 없음";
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
            var p = so.FindProperty("bountyUpgradeTower");
            if (p == null) return "bountyUpgradeTower 필드 없음 (컴파일 전?)";
            p.objectReferenceValue = iron;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            string save = !wasDirty ? $"saved={EditorSceneManager.SaveScene(scene)}" : "씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음";
            return $"bountyUpgradeTower = {iron.name}, {save}";
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
