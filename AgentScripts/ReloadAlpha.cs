using UnityEditor;
using UnityEditor.SceneManagement;

public static class ReloadAlpha
{
    // 열려 있는 Alpha 씬을 디스크에서 다시 읽음 (저장 안 된 변경이 있으면 중단)
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) return "저장 안 된 변경이 있어 중단: " + active.path;
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene("Assets/Scenes/Alpha.unity", OpenSceneMode.Single);
        return "reloaded";
    }
}
