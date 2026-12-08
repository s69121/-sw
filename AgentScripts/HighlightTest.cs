using System.Reflection;
using UnityEngine;

public static class HighlightTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static string Open()
    {
        typeof(StoryPrologue).GetProperty("IsPlaying", BindingFlags.Static | BindingFlags.Public).SetValue(null, false);
        foreach (var p in Object.FindObjectsByType<StoryPrologue>()) Object.Destroy(p);
        foreach (var c in Object.FindObjectsByType<Canvas>())
            if (c.isRootCanvas && c.name.ToLower().Contains("prolog")) Object.Destroy(c.gameObject);
        Time.timeScale = 1f;

        // 구리 타워 설계도 얻기 (바닥의 기본타워청사진)
        ItemData bp = null;
        foreach (var p in Object.FindObjectsByType<ItemPickup>())
            if (p.itemData != null && p.itemData.itemType == ItemType.Tower && p.name.Contains("기본")) bp = p.itemData;
        InventoryManager.Instance.AddItem(bp, 1);

        // '재료 위치 표시하기'(TrackItem) 퀘스트로
        var qm = QuestManager.Instance;
        var quests = (QuestDefinition[])typeof(QuestManager).GetField("quests", F).GetValue(qm);
        typeof(QuestManager).GetField("questIndex", F).SetValue(qm, System.Array.FindIndex(quests, q => q.type == QuestType.TrackItem));
        typeof(QuestManager).GetMethod("BeginCurrentQuest", F).Invoke(qm, null);

        var inv = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        inv.PanelOn();
        inv.ShowTower();
        var craft = Object.FindAnyObjectByType<TowerCraftUI>(FindObjectsInactive.Include);
        craft.SelectBlueprint(bp);
        return $"quest={qm.CurrentQuest.title} invOpen={inv.inventoryPanel.activeInHierarchy} craftOpen={craft.craftPanel.activeInHierarchy} bp={bp?.name}";
    }
}
