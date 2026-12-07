using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class AnyTowerTest
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    // 퀘스트를 '타워 제작'으로 옮긴 뒤 구리타워가 아닌 타워 설치를 기록해 봄
    public static string Run()
    {
        var qm = QuestManager.Instance;
        var quests = (QuestDefinition[])typeof(QuestManager).GetField("quests", F).GetValue(qm);
        int idx = System.Array.FindIndex(quests, q => q.type == QuestType.PlaceTower);
        typeof(QuestManager).GetField("questIndex", F).SetValue(qm, idx);
        typeof(QuestManager).GetMethod("BeginCurrentQuest", F).Invoke(qm, null);
        string before = qm.CurrentQuest?.title + " / " + quests[idx].towerBlueprint?.itemName;

        // 구리타워가 아닌 타워 설계도 하나 찾기
        GameObject other = null; string otherName = null;
        foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            var d = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (d != null && d.itemType == ItemType.Tower && d.towerPrefab != null && d != quests[idx].towerBlueprint)
            { other = d.towerPrefab; otherName = d.itemName; break; }
        }
        qm.RecordTowerPlacement(other);
        return $"before={before} placed={otherName} after={qm.CurrentQuest?.title}";
    }
}
