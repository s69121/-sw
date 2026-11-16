using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AddWaveTimerUI
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/TestScene 1.unity") return "ABORT: " + scene.path;
        var ui = Object.FindAnyObjectByType<WaveTimerUI>(FindObjectsInactive.Include);
        if (ui == null)
        {
            var go = new GameObject("WaveTimerUI");
            SceneManager.MoveGameObjectToScene(go, scene);
            ui = go.AddComponent<WaveTimerUI>();
        }
        ui.waveSystem = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "WaveTimerUI added, waveSystem=" + (ui.waveSystem ? ui.waveSystem.name : "null");
    }
}
