using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RemoveJournal
{
    // Alpha 씬의 연구 일지 오브젝트를 지우고 저장
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/Alpha.unity") return "Alpha 씬이 열려 있지 않음: " + scene.path;
        if (scene.isDirty) return "저장 안 된 변경이 있어 중단";

        var sb = new StringBuilder();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var j in root.GetComponentsInChildren<ResearchJournal>(true))
            {
                sb.AppendLine("삭제: " + j.gameObject.name + " @ " + j.transform.position);
                Object.DestroyImmediate(j.gameObject);
            }
        if (sb.Length == 0) return "연구 일지 오브젝트 없음";
        EditorSceneManager.MarkSceneDirty(scene);
        sb.AppendLine("saved=" + EditorSceneManager.SaveScene(scene));
        return sb.ToString();
    }
}
