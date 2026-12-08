using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 튜토리얼 건너뛰기 최소 보유량: 기어·녹슨부품·철광석 각 14
public static class SetSkipMinimum
{
    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Play Mode is on - stop it first";
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Alpha") return "Active scene is " + scene.name;
        var qm = Object.FindAnyObjectByType<QuestManager>();
        if (qm == null) return "QuestManager not found";

        string[] names = { "Gear", "Rusty", "IronOre" };
        var so = new SerializedObject(qm);
        var arr = so.FindProperty("skipMinimumTotals");
        arr.arraySize = names.Length;
        string log = "";
        for (int i = 0; i < names.Length; i++)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/pref/Material/ItemData/{names[i]}.asset");
            if (item == null) return "missing ItemData " + names[i];
            var e = arr.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("item").objectReferenceValue = item;
            e.FindPropertyRelative("amount").intValue = 14;
            log += $"{item.name}x14 ";
        }
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);
        return log + "saved " + EditorSceneManager.SaveScene(scene);
    }
}
