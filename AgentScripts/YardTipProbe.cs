using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 읽기 전용: '야적장'이 들어간 퀘스트 tip/설명 출력
public static class YardTipProbe
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.GetSceneByPath("Assets/Scenes/Alpha.unity");
        if (!scene.isLoaded) return "Alpha 씬이 열려 있지 않음";
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var so = new SerializedObject(mb);
                var it = so.GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType == SerializedPropertyType.String && it.stringValue.Contains("야적장"))
                        sb.AppendLine($"{mb.gameObject.name}/{mb.GetType().Name} {it.propertyPath}: {it.stringValue}");
                }
            }
        }
        return sb.ToString();
    }
}
