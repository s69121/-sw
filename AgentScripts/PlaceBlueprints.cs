using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlaceBlueprints
{
    public static string Run()
    {
        var sb = new StringBuilder();
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            openedHere = true;
        }
        sb.AppendLine($"scene={scene.name} openedHere={openedHere} dirtyBefore={scene.isDirty}");
        bool wasDirty = scene.isDirty;
        try { return Work(sb, scene, wasDirty); }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }

    static string Work(StringBuilder sb, UnityEngine.SceneManagement.Scene scene, bool wasDirty)
    {

        GameObject parent = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "청사진즈") { parent = root; break; }
            var t = root.transform.Find("청사진즈");
            if (t != null) { parent = t.gameObject; break; }
        }
        if (parent == null) return sb.Append("청사진즈 없음, 중단").ToString();

        Place(sb, parent.transform, "Assets/pref/Material/EnergyTowerBlueprint.prefab", "에너지타워청사진 (연구소)", new Vector3(55.5f, 51.5f, 0f));
        Place(sb, parent.transform, "Assets/pref/Material/ShockwaveTowerBlueprint.prefab", "충격파타워청사진 (연구소)", new Vector3(42.5f, 52.5f, 0f));

        EditorSceneManager.MarkSceneDirty(scene);
        if (!wasDirty)
        {
            bool ok = EditorSceneManager.SaveScene(scene);
            sb.AppendLine($"saved={ok}");
        }
        else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
        return sb.ToString();
    }

    static void Place(StringBuilder sb, Transform parent, string path, string name, Vector3 world)
    {
        foreach (Transform c in parent)
            if (c.name == name) { sb.AppendLine($"이미 있음: {name}"); return; }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) { sb.AppendLine($"프리팹 없음: {path}"); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(go, "Place blueprint");
        go.name = name;
        go.transform.position = world;
        sb.AppendLine($"배치: {name} at {go.transform.position}");
    }
}
