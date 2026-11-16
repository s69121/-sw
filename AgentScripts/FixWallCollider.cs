using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class FixWallCollider
{
    const string ScenePath = "Assets/Scenes/TestScene 1.unity";

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: stop play mode first";
        Scene active = SceneManager.GetActiveScene();
        if (active.path != ScenePath)
        {
            if (active.isDirty) return "ABORT: unsaved changes in " + active.path;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        Scene scene = SceneManager.GetActiveScene();
        string log = "";
        foreach (var root in scene.GetRootGameObjects())
            foreach (var tc in root.GetComponentsInChildren<TilemapCollider2D>(true))
            {
                var comp = tc.GetComponent<CompositeCollider2D>();
                tc.compositeOperation = Collider2D.CompositeOperation.None;
                if (comp != null) Object.DestroyImmediate(comp);
                EditorUtility.SetDirty(tc.gameObject);
                tc.ProcessTilemapChanges();
                log += $"{tc.gameObject.name}: composite removed={(comp != null)} shapes={tc.shapeCount}\n";
            }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return log + "saved";
    }
}
