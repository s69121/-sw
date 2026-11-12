using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlayerColliderWidth
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        var player = GameObject.FindWithTag("Player");
        var box = player.GetComponent<BoxCollider2D>();
        Undo.RecordObject(box, "Player collider width");
        Vector2 before = box.size;
        box.size = new Vector2(0.4f, box.size.y); // 스케일 2 → 월드 폭 0.8 (1칸 통로 통과 가능)
        EditorUtility.SetDirty(box);
        Scene s = player.scene;
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        return $"size {before} -> {box.size}, world {box.bounds.size}";
    }
}
