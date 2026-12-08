using System.Text;
using UnityEditor;
using UnityEngine;

// 퀘스트 목록(보상·튜토리얼 여부)과 시작 지점 근처 바닥 아이템을 출력 (읽기만 함)
public static class SkipRewardProbe
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var qm = Object.FindAnyObjectByType<QuestManager>();
        var so = new SerializedObject(qm);
        var quests = so.FindProperty("quests");
        for (int i = 0; i < quests.arraySize; i++)
        {
            var q = quests.GetArrayElementAtIndex(i);
            sb.Append($"{i}. {q.FindPropertyRelative("title").stringValue} [{q.FindPropertyRelative("type").enumNames[q.FindPropertyRelative("type").enumValueIndex]}] tut={q.FindPropertyRelative("tutorialOnly").boolValue} amount={q.FindPropertyRelative("amount").intValue}");
            var mats = q.FindPropertyRelative("materials");
            if (mats.arraySize > 0)
            {
                sb.Append(" needs:");
                for (int m = 0; m < mats.arraySize; m++)
                {
                    var e = mats.GetArrayElementAtIndex(m);
                    var it = e.FindPropertyRelative("item")?.objectReferenceValue;
                    var am = e.FindPropertyRelative("amount");
                    sb.Append($" {(it != null ? it.name : "?")}x{(am != null ? am.intValue : 0)}");
                }
            }
            var rw = q.FindPropertyRelative("rewards");
            sb.Append(" rewards:");
            for (int r = 0; r < rw.arraySize; r++)
            {
                var e = rw.GetArrayElementAtIndex(r);
                var it = e.FindPropertyRelative("item").objectReferenceValue;
                sb.Append($" {(it != null ? it.name : "null")}x{e.FindPropertyRelative("amount").intValue}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("--- floor pickups within 12 of origin ---");
        foreach (var p in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
        {
            Vector2 pos = p.transform.position;
            if (pos.magnitude > 12f) continue;
            sb.AppendLine($"{p.name} item={(p.itemData != null ? p.itemData.name : "null")} x{p.amount} at {pos} active={p.gameObject.activeInHierarchy}");
        }

        var tb = Object.FindAnyObjectByType<TutorialBoundary>(FindObjectsInactive.Include);
        if (tb != null)
        {
            var tso = new SerializedObject(tb);
            var it = tso.GetIterator();
            sb.Append("TutorialBoundary:");
            it.NextVisible(true);
            while (it.NextVisible(false)) sb.Append($" {it.name}={(it.propertyType == SerializedPropertyType.Vector2 ? it.vector2Value.ToString() : it.propertyType == SerializedPropertyType.Float ? it.floatValue.ToString() : it.propertyType.ToString())}");
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
