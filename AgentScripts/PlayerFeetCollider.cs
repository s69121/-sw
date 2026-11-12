using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerFeetCollider
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        var p = GameObject.FindWithTag("Player");
        var box = p.GetComponent<BoxCollider2D>();
        Undo.RecordObject(box, "Player feet collider");
        string before = $"{box.size}/{box.offset}";
        // 스케일 2 → 월드 0.8 x 0.8, 몸 아래쪽 절반(발)에만 충돌
        box.size = new Vector2(0.4f, 0.4f);
        box.offset = new Vector2(0f, -0.2f);
        EditorUtility.SetDirty(box);
        EditorSceneManager.MarkSceneDirty(p.scene);
        EditorSceneManager.SaveScene(p.scene);
        return $"{before} -> {box.size}/{box.offset}, world bounds {box.bounds}";
    }
}
