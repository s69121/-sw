using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ApplyFortresses
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/TestScene 1.unity") return "ABORT: active scene " + scene.path;
        string a = FortressBuilder.ApplyInScene();
        string b = PropColliderBuilder.RebuildInScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return a + "\n" + b + "\nsaved";
    }
}
