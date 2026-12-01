using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum QuestType
{
    [InspectorName("재료 획득")] CollectMaterials,
    [InspectorName("적 처치")] DefeatEnemy,
    [InspectorName("장소 도착")] ReachLocation,
    [InspectorName("타워 설치")] PlaceTower
}

[Serializable]
public sealed class QuestReward
{
    [InspectorName("아이템")] public ItemData item;
    [InspectorName("수량"), Min(1)] public int amount = 1;
}

[Serializable]
public sealed class QuestDefinition
{
    [InspectorName("제목")] public string title;
    [InspectorName("유형")] public QuestType type;
    [InspectorName("필요 재료")] public CraftMaterial[] materials = Array.Empty<CraftMaterial>();
    [InspectorName("적 프리팹")] public Enemy enemyPrefab;
    [InspectorName("목표 지점")] public Transform location;
    [InspectorName("도착 반경"), Min(0.1f)] public float radius = 2f;
    [InspectorName("타워 설계도")] public ItemData towerBlueprint;
    [InspectorName("목표 수량"), Min(1)] public int amount = 1;
    [InspectorName("완료 보상")] public QuestReward[] rewards = Array.Empty<QuestReward>();
}

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [SerializeField, InspectorName("퀘스트 순서")]
    [Tooltip("목록의 위에서부터 진행합니다. 현재 퀘스트가 활성화된 이후의 행동만 집계합니다.")]
    private QuestDefinition[] quests = Array.Empty<QuestDefinition>();
    [SerializeField, InspectorName("플레이어")] private Transform player;

    private int questIndex;
    private int progress;
    private int[] materialProgress = Array.Empty<int>();
    private readonly List<InventorySlot> pendingRewards = new List<InventorySlot>();
    private float nextRewardAttempt;
    private QuestTrackerUI tracker;
    private bool dirty;

    private QuestDefinition Current => questIndex < quests.Length ? quests[questIndex] : null;

    private void Awake()
    {
        Instance = this;
        BeginCurrentQuest();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        tracker?.Destroy();
    }

    private void OnEnable()
    {
        tracker?.SetVisible(true);
    }

    private void OnDisable()
    {
        tracker?.SetVisible(false);
    }

    private void Update()
    {
        DeliverPendingRewards();

        var quest = Current;
        if (quest == null || quest.type != QuestType.ReachLocation || quest.location == null || PauseManager.IsPaused)
            return;

        if (player == null) player = GameObject.FindWithTag("Player")?.transform;
        float radius = Mathf.Max(0.1f, quest.radius);
        if (player != null && ((Vector2)(player.position - quest.location.position)).sqrMagnitude <= radius * radius)
            Advance();
    }

    private void LateUpdate()
    {
        if (quests.Length == 0) return;
        if (tracker == null || !tracker.Exists)
        {
            var minimap = FindAnyObjectByType<HUDMiniMap>();
            if (minimap == null || minimap.Panel == null) return;
            tracker = new QuestTrackerUI(minimap.Panel);
            dirty = true;
        }

        var quest = Current;
        tracker.UpdateLocationArrow(player, quest?.type == QuestType.ReachLocation ? quest.location : null);

        if (!dirty) return;
        dirty = false;
        if (questIndex >= quests.Length)
        {
            tracker.Show("퀘스트", "모든 퀘스트 완료");
            return;
        }

        string title = string.IsNullOrWhiteSpace(quest?.title) ? "퀘스트" : quest.title;
        tracker.Show($"{questIndex + 1}/{quests.Length}  {title}", Describe(quest));
    }

    public void RecordMaterialPickup(ItemData item, int amount)
    {
        var quest = Current;
        if (!isActiveAndEnabled || quest?.type != QuestType.CollectMaterials ||
            item == null || item.itemType != ItemType.Material || amount <= 0)
            return;

        bool complete = materialProgress.Length > 0;
        for (int i = 0; i < materialProgress.Length; i++)
        {
            var material = quest.materials[i];
            if (material?.item == null || material.item.itemType != ItemType.Material)
            {
                complete = false;
                continue;
            }

            int required = Mathf.Max(1, material.amount);
            if (material.item == item && amount > 0)
            {
                int credited = Mathf.Min(amount, required - materialProgress[i]);
                materialProgress[i] += credited;
                amount -= credited;
                dirty |= credited > 0;
            }
            complete &= materialProgress[i] >= required;
        }
        if (complete) Advance();
    }

    public void RecordEnemyDefeat(Enemy enemy)
    {
        var quest = Current;
        if (isActiveAndEnabled && quest?.type == QuestType.DefeatEnemy && quest.enemyPrefab != null && enemy != null &&
            (enemy == quest.enemyPrefab || enemy.QuestSourcePrefab == quest.enemyPrefab.gameObject))
            CountObjective(quest);
    }

    public void RecordTowerPlacement(GameObject prefab)
    {
        var quest = Current;
        if (isActiveAndEnabled && quest?.type == QuestType.PlaceTower && prefab != null &&
            quest.towerBlueprint != null && quest.towerBlueprint.itemType == ItemType.Tower &&
            quest.towerBlueprint.towerPrefab == prefab)
            CountObjective(quest);
    }

    private void CountObjective(QuestDefinition quest)
    {
        dirty = true;
        if (++progress >= Mathf.Max(1, quest.amount)) Advance();
    }

    private void Advance()
    {
        var rewards = Current?.rewards;
        questIndex++;
        BeginCurrentQuest();

        if (rewards == null) return;
        foreach (var reward in rewards)
        {
            if (reward?.item != null && reward.amount > 0)
                pendingRewards.Add(new InventorySlot(reward.item, reward.amount));
        }
        nextRewardAttempt = 0f;
    }

    private void DeliverPendingRewards()
    {
        var inventory = InventoryManager.Instance;
        if (pendingRewards.Count == 0 || inventory == null || Time.unscaledTime < nextRewardAttempt)
            return;

        nextRewardAttempt = Time.unscaledTime + 0.5f;
        for (int i = 0; i < pendingRewards.Count;)
        {
            var reward = pendingRewards[i];
            reward.count -= inventory.AddItem(reward.item, reward.count);
            if (reward.count == 0) pendingRewards.RemoveAt(i);
            else i++;
        }
    }

    private void BeginCurrentQuest()
    {
        progress = 0;
        var quest = Current;
        materialProgress = quest?.type == QuestType.CollectMaterials
            ? new int[quest.materials?.Length ?? 0]
            : Array.Empty<int>();
        dirty = true;
    }

    private string Describe(QuestDefinition quest)
    {
        const string missingTarget = "인스펙터에서 목표를 지정하세요.";
        switch (quest?.type)
        {
            case QuestType.CollectMaterials:
                if (materialProgress.Length == 0) return missingTarget;
                var lines = new StringBuilder();
                for (int i = 0; i < materialProgress.Length; i++)
                {
                    var material = quest.materials[i];
                    if (i > 0) lines.AppendLine();
                    if (material?.item == null || material.item.itemType != ItemType.Material)
                        lines.Append("재료 미지정");
                    else
                        lines.Append($"{material.item.itemName}  {materialProgress[i]}/{Mathf.Max(1, material.amount)}");
                }
                return lines.ToString();
            case QuestType.DefeatEnemy:
                return quest.enemyPrefab != null
                    ? $"{quest.enemyPrefab.DisplayName} 처치  {progress}/{Mathf.Max(1, quest.amount)}"
                    : missingTarget;
            case QuestType.ReachLocation:
                return quest.location != null ? $"{quest.location.name}에 도착" : missingTarget;
            case QuestType.PlaceTower:
                return quest.towerBlueprint != null && quest.towerBlueprint.itemType == ItemType.Tower &&
                    quest.towerBlueprint.towerPrefab != null
                    ? $"{quest.towerBlueprint.itemName} 설치  {progress}/{Mathf.Max(1, quest.amount)}"
                    : missingTarget;
            default:
                return missingTarget;
        }
    }
}
