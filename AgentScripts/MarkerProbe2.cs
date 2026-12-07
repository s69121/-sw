using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MarkerProbe2
{
    public static string Run()
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        return $"map scene={ui.gameObject.scene.path} color={ui.markerColor} ring={ui.markerRingColor}";
    }

    // 지도 플레이어 점을 흰색으로 바꾸고 씬 저장
    public static string Apply()
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        Undo.RecordObject(ui, "지도 플레이어 색");
        ui.markerColor = new Color(0.96f, 0.99f, 1f, 1f);
        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        EditorSceneManager.SaveScene(ui.gameObject.scene);
        return Run();
    }
}
