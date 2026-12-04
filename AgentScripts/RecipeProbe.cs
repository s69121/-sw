using System.Text;
using UnityEditor;
using UnityEngine;

// 읽기 전용: 타워 데이터의 레시피(배열 안 아이템 참조 + 숫자) 출력
public static class RecipeProbe
{
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/pref/Material/TowerData" }))
        {
            var obj = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (obj == null) continue;
            var so = new SerializedObject(obj);
            var it = so.GetIterator();
            var line = new StringBuilder();
            while (it.Next(true))
            {
                if (!it.propertyPath.Contains("Array.data")) continue;
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue != null)
                    line.Append($" {it.objectReferenceValue.name}");
                else if (it.propertyType == SerializedPropertyType.Integer)
                    line.Append($"x{it.intValue},");
            }
            sb.AppendLine($"{obj.name}:{line}");
        }
        return sb.ToString();
    }
}
