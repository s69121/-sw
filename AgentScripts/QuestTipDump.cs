using System.Text;
using UnityEditor;
using UnityEngine;

// 퀘스트 제목·유형·튜토리얼 여부·TIP 출력 (읽기만 함)
public static class QuestTipDump
{
    public static string Run()
    {
        var qm = Object.FindAnyObjectByType<QuestManager>();
        var quests = new SerializedObject(qm).FindProperty("quests");
        var sb = new StringBuilder();
        for (int i = 0; i < quests.arraySize; i++)
        {
            var q = quests.GetArrayElementAtIndex(i);
            var type = q.FindPropertyRelative("type");
            sb.AppendLine($"{i}. {q.FindPropertyRelative("title").stringValue} [{type.enumNames[type.enumValueIndex]}] tut={q.FindPropertyRelative("tutorialOnly").boolValue}");
            sb.AppendLine("   tip: " + q.FindPropertyRelative("tip").stringValue);
        }
        return sb.ToString();
    }
}
