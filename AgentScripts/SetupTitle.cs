using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupTitle
{
    // StartPage 씬: 기존 캔버스(공장 타이틀)는 지우지 않고 비활성화, TitleScreen 오브젝트 추가
    public static string Apply()
    {
        if (EditorApplication.isPlaying) return "ABORT: play mode";
        var cur = EditorSceneManager.GetActiveScene();
        if (cur.isDirty && cur.path != "Assets/Scenes/StartPage.unity")
            return "ABORT: unsaved changes in " + cur.path;
        string prev = cur.path;

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/StartPage.unity", OpenSceneMode.Single);
        string log = "";
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Canvas") { root.SetActive(false); log += "old Canvas disabled; "; }
            if (root.name == "Title Screen") Object.DestroyImmediate(root);
        }
        new GameObject("Title Screen").AddComponent<TitleScreen>().gameScene = "Alpha";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return log + "TitleScreen added (previous scene: " + prev + ")";
    }
}
