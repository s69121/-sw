using System.Text;
using UnityEditor;
using UnityEngine;

// 읽기 전용: StoryBook.asset 의 실제 대사 전부 출력
public static class StoryDump
{
    public static string Run()
    {
        var book = Resources.Load<StoryBook>("Story/StoryBook");
        var sb = new StringBuilder("asset=" + AssetDatabase.GetAssetPath(book) + "\n");
        var so = new SerializedObject(book);
        var it = so.GetIterator();
        bool enter = true;
        while (it.Next(enter))
        {
            enter = true;
            if (it.propertyType == SerializedPropertyType.String && !string.IsNullOrEmpty(it.stringValue))
                sb.AppendLine(it.propertyPath + " = " + it.stringValue.Replace("\n", "\\n"));
        }
        return sb.ToString();
    }
}
