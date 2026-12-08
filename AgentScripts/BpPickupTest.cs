using System.Reflection;
using UnityEngine;

public static class BpPickupTest
{
    static ItemPickup[] Blueprints()
    {
        var list = new System.Collections.Generic.List<ItemPickup>();
        foreach (var p in Object.FindObjectsByType<ItemPickup>())
            if (p.itemData != null && p.itemData.itemType == ItemType.Tower && p.transform.position.magnitude < 12f) list.Add(p);
        list.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        return list.ToArray();
    }

    // i번째 설계도 위로 플레이어를 옮김
    public static string Goto(int i)
    {
        var bps = Blueprints();
        if (i >= bps.Length) return "only " + bps.Length;
        var player = GameObject.FindWithTag("Player");
        var rb = player.GetComponent<Rigidbody2D>();
        Vector2 pos = bps[i].transform.position;
        rb.position = pos; player.transform.position = pos;
        Physics2D.SyncTransforms();
        return "moved to " + bps[i].itemData.itemName + " " + pos;
    }

    public static string State()
    {
        var qm = QuestManager.Instance;
        var q = qm.CurrentQuest;
        var f = typeof(QuestManager).GetField("progress", BindingFlags.Instance | BindingFlags.NonPublic);
        var popup = Object.FindAnyObjectByType<TowerAcquisitionPopup>();
        return $"quest={q?.title} progress={f.GetValue(qm)} left={Blueprints().Length} paused={PauseManager.IsPaused} popup={(popup != null && popup.isActiveAndEnabled)}";
    }
}
