using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum QuestType
{
    [InspectorName("재료 획득")] CollectMaterials,
    [InspectorName("적 처치")] DefeatEnemy,
    [InspectorName("장소 도착")] ReachLocation,
    [InspectorName("타워 설치")] PlaceTower,
    [InspectorName("설계도 획득")] ObtainBlueprint,
    [InspectorName("제작창 열기")] OpenCraft,
    [InspectorName("아이템 위치 표시")] TrackItem,
    [InspectorName("지도에서 아이템 확인")] OpenMap,
    [InspectorName("아이템 획득 (열쇠 등)")] ObtainItem,
    [InspectorName("구역 도착 (공장·연구소 등)")] ReachZone,
    [InspectorName("연구 일지 읽기")] ReadJournal,
    [InspectorName("빠른 제작으로 설치 (Z/X/R)")] QuickPlaceTower,
    [InspectorName("냉각 캡슐로 적 맞히기 (좌클릭)")] SlowShotEnemy   // 맨 뒤에만 추가할 것 (씬에 숫자로 저장됨)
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
    [Tooltip("장소 도착: 목표 지점에서 이 거리 안 / 구역 도착: 구역 테두리에서 이 거리 안이면 도착")]
    [InspectorName("도착 반경"), Min(0.1f)] public float radius = 2f;
    [Tooltip("구역 도착: CityMap의 구역 이름 (예: 경찰서, 공장, 연구소)")]
    [InspectorName("구역 이름")] public string zoneName;
    [Tooltip("아이템 획득: 인벤토리에 이 아이템이 생기면 완료 (이미 가지고 있어도 인정)")]
    [InspectorName("획득할 아이템")] public ItemData item;
    [Tooltip("타워 설치: 설치할 타워 / 설계도 획득: 비우면 아무 설계도나 인정")]
    [InspectorName("타워 설계도")] public ItemData towerBlueprint;
    [Tooltip("타워 설치: 켜면 어떤 타워를 설치해도 인정 (위 '타워 설계도'는 제작창 강조·추천용으로만 사용)")]
    [InspectorName("아무 타워나 인정")] public bool anyTower;
    [InspectorName("목표 수량"), Min(1)] public int amount = 1;
    [InspectorName("완료 보상")] public QuestReward[] rewards = Array.Empty<QuestReward>();
    [Tooltip("이 퀘스트가 진행 중일 때 화면 아래 TIP 상자에 보여 줄 방법 안내. 비우면 TIP 없음")]
    [InspectorName("TIP 안내"), TextArea(1, 3)] public string tip;
    [Tooltip("튜토리얼 퀘스트 표시 (시작할 때 튜토리얼 자막 재생에 사용). '다시 도전' 때도 건너뛰지 않음")]
    [InspectorName("튜토리얼 퀘스트")] public bool tutorialOnly;
}

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        HoldingWaves = false;
    }

    // ───── 튜토리얼 웨이브 대기: '빠른 설치' 퀘스트를 끝낼 때까지 웨이브(첫 준비 카운트다운 포함)를 시작하지 않음 ─────
    // WaveSystem은 처음 켜질 때(Start) 카운트다운을 시작하므로, Awake에서 꺼 두었다가 퀘스트가 끝나면 켬.
    // '다시 도전' 때도 처음 시작한 것처럼 튜토리얼(퀘스트·이동 제한·웨이브 대기)을 다시 진행함.
    public static bool HoldingWaves { get; private set; }   // WaveTimerUI가 '튜토리얼 진행 중' 표시에 사용

    [Header("튜토리얼 웨이브 대기")]
    [Tooltip("체크하면 '빠른 설치' 퀘스트를 끝낼 때까지 웨이브와 준비 카운트다운이 시작되지 않음")]
    [SerializeField, InspectorName("빠른 설치 전까지 웨이브 대기")] private bool holdWavesForTutorial = true;

    private int WaveGateQuestIndex => Array.FindIndex(quests, q => q != null && q.type == QuestType.QuickPlaceTower);

    private void HoldWavesIfNeeded()
    {
        HoldingWaves = false;
        if (!enabled || !holdWavesForTutorial) return;   // 퀘스트가 꺼져 있으면 풀어 줄 수 없으니 막지 않음
        int gate = WaveGateQuestIndex;
        if (gate < 0 || questIndex > gate) return;
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        if (waveSystem == null) return;
        waveSystem.enabled = false;
        HoldingWaves = true;
    }

    // ───── 튜토리얼 건너뛰기 (TutorialSkipButton) ─────
    // '빠른 설치'까지의 퀘스트를 한 번에 끝냄. 손해 보지 않도록
    //   - 건너뛴 퀘스트의 보상을 모두 지급
    //   - 시작 지점(이동 제한 구역) 바닥의 설계도·재료를 바로 인벤토리로
    // 웨이브 대기·이동 제한은 다음 Update에서 자동으로 풀림 (ReleaseWavesIfReady / TutorialBoundary)
    [Tooltip("튜토리얼을 건너뛰었을 때 최소한 이만큼은 갖게 함 (가진 것 + 건너뛴 퀘스트 보상 + 시작 지점 바닥 아이템이 모자라면 채워 줌)")]
    [SerializeField, InspectorName("건너뛰기 최소 보유량")] private QuestReward[] skipMinimumTotals = Array.Empty<QuestReward>();

    public bool CanSkipTutorial => isActiveAndEnabled && HoldingWaves && questIndex <= WaveGateQuestIndex;

    public void SkipTutorial()
    {
        if (!CanSkipTutorial) return;
        int gate = WaveGateQuestIndex;

        // 받을 것 모으기 (같은 아이템은 합침, 순서 유지)
        var order = new List<ItemData>();
        var totals = new Dictionary<ItemData, int>();
        void Collect(ItemData item, int amount)
        {
            if (item == null || amount <= 0) return;
            if (!totals.ContainsKey(item)) { totals[item] = 0; order.Add(item); }
            totals[item] += amount;
        }

        for (int i = questIndex; i <= gate && i < quests.Length; i++)
            if (quests[i]?.rewards != null)
                foreach (var r in quests[i].rewards) Collect(r?.item, r?.amount ?? 0);

        // 시작 지점 바닥 아이템 (튜토리얼용 설계도·재료)
        Rect area = TutorialBoundary.Active ? TutorialBoundary.Area : new Rect(-6f, -6f, 12f, 12f);
        foreach (ItemPickup p in FindObjectsByType<ItemPickup>())
        {
            if (p == null || p.itemData == null || p.amount <= 0 || !area.Contains(p.transform.position)) continue;
            Collect(p.itemData, p.amount);
            Destroy(p.gameObject);
        }

        // 직접 진행하면 튜토리얼 동안 새로 생긴 재료도 줍게 되므로, 건너뛰어도 최소 이만큼은 갖도록 채워 줌
        // (이미 가진 것 + 위에서 받을 보상·바닥 아이템을 합쳐 모자란 만큼만)
        InventoryManager inv = InventoryManager.Instance;
        if (skipMinimumTotals != null)
            foreach (QuestReward min in skipMinimumTotals)
            {
                if (min?.item == null) continue;
                int have = (inv != null ? inv.GetItemCount(min.item) : 0) + (totals.TryGetValue(min.item, out int t) ? t : 0);
                if (have < min.amount) Collect(min.item, min.amount - have);
            }

        var rewardNames = new List<string>();
        foreach (ItemData item in order)
        {
            pendingRewards.Add(new InventorySlot(item, totals[item]));
            rewardNames.Add(ItemLabel(item) + (item.itemType == ItemType.Tower ? "" : $" {totals[item]}"));
        }
        nextRewardAttempt = 0f;

        questIndex = gate + 1;
        BeginCurrentQuest();

        // 완료 알림: '튜토리얼 건너뜀' + 받은 것
        if (questNoticeSeconds > 0f)
        {
            questNoticeTitles.Clear();
            questNoticeRewards.Clear();
            questNoticeTitles.Add("튜토리얼 건너뜀");
            questNoticeRewards.AddRange(rewardNames);
            questNoticeUntil = Time.unscaledTime + questNoticeSeconds + 1f;
            questNoticeShown = false;
        }
        AudioManager.Instance?.PlayItemPickup();
    }

    private void ReleaseWavesIfReady()
    {
        if (!HoldingWaves || questIndex <= WaveGateQuestIndex) return;
        HoldingWaves = false;
        if (waveSystem != null) waveSystem.enabled = true;   // 여기서 WaveSystem.Start → 준비 카운트다운 시작
    }

    [SerializeField, InspectorName("퀘스트 순서")]
    [Tooltip("목록의 위에서부터 진행합니다. 현재 퀘스트가 활성화된 이후의 행동만 집계합니다. (재료 획득은 이미 가진 재료도 인정)")]
    private QuestDefinition[] quests = Array.Empty<QuestDefinition>();
    [SerializeField, InspectorName("플레이어")] private Transform player;

    [Tooltip("지도에서 아이템 확인: 지도를 열고 아이템 위치를 이 시간(초)만큼 보면 완료")]
    [SerializeField, InspectorName("지도 확인 시간(초)"), Min(0f)] private float mapCheckSeconds = 1.5f;

    private int questIndex;
    private int progress;
    private int[] materialProgress = Array.Empty<int>();
    private bool creditOwnedMaterials;
    private float mapSeen;
    private readonly List<InventorySlot> pendingRewards = new List<InventorySlot>();
    private readonly HashSet<GameObject> defeatedBosses = new HashSet<GameObject>();
    private float nextRewardAttempt;
    private QuestTrackerUI tracker;
    private bool dirty;
    private TowerCraftUI craftUI;
    private MapUIManager mapUI;

    private QuestDefinition Current => questIndex < quests.Length ? quests[questIndex] : null;

    // 지금 진행 중인 퀘스트 (없으면 null). TutorialGuide가 TIP·자막에 사용
    public QuestDefinition CurrentQuest => isActiveAndEnabled ? Current : null;
    public string CurrentTip => CurrentQuest?.tip;
    // 화면 오른쪽 위 퀘스트창 (아직 안 만들어졌으면 null). TutorialHighlight에서 사용
    public RectTransform TrackerPanel => tracker != null && tracker.Exists ? tracker.Panel : null;

    // 지금 또는 곧 모아야 할 재료 (현재 이후의 첫 '재료 획득' 퀘스트에서 아직 덜 모은 것). TutorialPickupGlow에서 사용
    public List<ItemData> PendingMaterials()
    {
        var result = new List<ItemData>();
        if (!isActiveAndEnabled) return result;
        for (int q = questIndex; q < quests.Length; q++)
        {
            var quest = quests[q];
            if (quest == null || quest.type != QuestType.CollectMaterials || quest.materials == null) continue;
            var inventory = InventoryManager.Instance;
            for (int i = 0; i < quest.materials.Length; i++)
            {
                var material = quest.materials[i];
                if (material?.item == null || material.item.itemType != ItemType.Material) continue;
                int have = q == questIndex && i < materialProgress.Length
                    ? materialProgress[i]
                    : inventory != null ? inventory.GetItemCount(material.item) : 0;
                if (have < Mathf.Max(1, material.amount)) result.Add(material.item);
            }
            break;
        }
        return result;
    }

    private void Awake()
    {
        Instance = this;
        BeginCurrentQuest();
        HoldWavesIfNeeded();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        tracker?.Destroy();
        if (zoneArrowTarget != null) Destroy(zoneArrowTarget.gameObject);
    }

    private void OnEnable()
    {
        tracker?.SetVisible(true);
        MaterialMapTracker.Tracked += OnItemTracked;
    }

    private void OnDisable()
    {
        tracker?.SetVisible(false);
        MaterialMapTracker.Tracked -= OnItemTracked;
    }

    private void Update()
    {
        DeliverPendingRewards();
        ReleaseWavesIfReady();

        var quest = Current;
        if (quest == null) return;

        switch (quest.type)
        {
            case QuestType.CollectMaterials:
                if (creditOwnedMaterials) CreditOwnedMaterials(quest);
                break;
            case QuestType.ObtainBlueprint:
            {
                // 이미 가진 설계도도 인정. 특정 설계도를 정했으면 그 1개, 아니면 아무 설계도나 '목표 수량'만큼 (예: 첫 퀘스트 3개)
                int need = quest.towerBlueprint != null ? 1 : Mathf.Max(1, quest.amount);
                int have = Mathf.Min(CountBlueprints(quest.towerBlueprint), need);
                if (have != progress) { progress = have; dirty = true; }
                if (have >= need) Advance();
                break;
            }
            case QuestType.OpenCraft:
                if (CraftPanelOpen()) Advance();
                break;
            case QuestType.TrackItem:
                if (everTrackedItem) Advance();   // 퀘스트 전에 이미 재료 위치를 표시했어도 인정
                break;
            case QuestType.PlaceTower:
                if (PlacedBefore(quest)) Advance();   // 퀘스트 전에 이미 설치했어도 인정
                break;
            case QuestType.QuickPlaceTower:
                if (everQuickPlaced) Advance();
                break;
            case QuestType.OpenMap:
                // 지도를 연 상태에서 목록의 아이템을 직접 눌러야 완료 (OnItemTracked).
                // 앞 퀘스트(재료 위치 표시)에서 이미 고른 아이템이 있어도 지도만 열고 바로 넘어가지 않게 함
                break;
            case QuestType.ReachLocation:
                if (quest.location == null || PauseManager.IsPaused) break;
                if (player == null) player = GameObject.FindWithTag("Player")?.transform;
                float radius = Mathf.Max(0.1f, quest.radius);
                if (player != null && ((Vector2)(player.position - quest.location.position)).sqrMagnitude <= radius * radius)
                    Advance();
                break;
            case QuestType.ObtainItem:
                var inventory = InventoryManager.Instance;
                if (quest.item != null && inventory != null && inventory.GetItemCount(quest.item) > 0) Advance();
                break;
            case QuestType.DefeatEnemy:
                if (quest.enemyPrefab != null && defeatedBosses.Contains(quest.enemyPrefab.gameObject)) Advance();
                break;
            case QuestType.ReadJournal:
                if (ResearchJournal.Instance != null && ResearchJournal.Instance.Read) Advance();
                break;
            case QuestType.ReachZone:
                if (PauseManager.IsPaused || !TryGetZone(quest.zoneName, out Rect zone)) break;
                if (player == null) player = GameObject.FindWithTag("Player")?.transform;
                if (player != null && DistanceToRect(player.position, zone) <= Mathf.Max(0.1f, quest.radius)) Advance();
                break;
        }
    }

    private static bool TryGetZone(string zoneName, out Rect rect)
    {
        rect = default;
        CityMap map = CityMap.Instance;
        if (map == null || string.IsNullOrWhiteSpace(zoneName)) return false;
        var zone = map.zones.Find(z => z != null && z.name == zoneName);
        if (zone == null) return false;
        rect = zone.rect;
        return true;
    }

    private static float DistanceToRect(Vector2 p, Rect r)
    {
        float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
        float dy = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    // 구역 도착 퀘스트의 방향 화살표가 가리킬 지점 (구역 가운데)
    private Transform zoneArrowTarget;
    private Transform ArrowTarget(QuestDefinition quest)
    {
        if (quest == null) return null;
        if (quest.type == QuestType.ReachLocation) return quest.location;
        if (quest.type == QuestType.ReadJournal) return ResearchJournal.Instance != null ? ResearchJournal.Instance.transform : null;
        // 구역 도착, 또는 '구역 이름'을 적어 둔 설계도 획득 퀘스트(예: 공원에서 설계도 찾기)는 그 구역 가운데를 가리킴
        bool zoneQuest = quest.type == QuestType.ReachZone || quest.type == QuestType.ObtainBlueprint;
        if (!zoneQuest || !TryGetZone(quest.zoneName, out Rect zone)) return null;
        if (zoneArrowTarget == null) zoneArrowTarget = new GameObject("Quest Zone Target").transform;
        zoneArrowTarget.position = zone.center;
        return zoneArrowTarget;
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
            questNoticeShown = false;
            urgentShown = null;
            bountyShown = null;
        }

        var quest = Current;
        if (player == null) player = GameObject.FindWithTag("Player")?.transform;
        tracker.UpdateLocationArrow(player, ArrowTarget(quest));
        UpdateUrgentQuest();
        UpdateBounty();
        // 설계도 획득 화면 등으로 게임이 멈춰 있으면 완료 알림·번쩍임도 멈춤 (가려진 채로 지나가 버리지 않게)
        if (PauseManager.IsPaused)
        {
            if (Time.unscaledTime < questNoticeUntil) questNoticeUntil += Time.unscaledDeltaTime;
        }
        else tracker.Tick(Time.unscaledDeltaTime);

        if (UpdateQuestNotice()) return;
        if (!dirty) return;
        dirty = false;

        // 새 퀘스트가 처음 보이는 순간 퀘스트창을 번쩍이게 함 (구석에 있어도 눈에 띄게)
        if (questIndex != flashedQuestIndex)
        {
            flashedQuestIndex = questIndex;
            if (questIndex < quests.Length) tracker.Flash(new Color(0.4f, 0.95f, 1f));
        }
        if (questIndex >= quests.Length)
        {
            tracker.Show("퀘스트", "모든 퀘스트 완료");
            return;
        }

        string title = string.IsNullOrWhiteSpace(quest?.title) ? "퀘스트" : quest.title;
        tracker.Show($"{questIndex + 1}/{quests.Length}  {title}", Describe(quest) + RewardLine(quest));
    }

    // ===================== 현상금 (반복 보상) =====================
    // (숫자는 기본값. 인스펙터 '현상금 설정'에서 변경 가능)
    // 일반 몬스터를 잡으면 체력 ÷ 40 (올림, 최소 1) 점. 점수가 차면 기본 타워 1개분 재료를 줌. 횟수 제한 없음.
    // 필요 점수는 20점 고정 ('보상마다 늘어나는 점수'를 올리면 20 → 30 → 40 …처럼 늘릴 수 있음). 넘친 점수는 다음 보상으로 이어짐.
    // 한 밤의 1~2번째 보상은 구리타워 재료, 3번째부터는 철타워 재료.
    // 단, 5번째 보상부터 2번에 1번(5·7·9…번째)은 '희귀 보상'(기본 다이너마이트 5)을 대신 줌.
    // 모아 둔 점수는 밤이 바뀌어도 이어짐. 타워가 잡아도 인정. 보스는 제외 (따로 설계도 보상이 있음).
    // 아래 값들은 QuestManager 인스펙터의 '현상금 설정'에서 바꿀 수 있음
    [Header("현상금 설정")]
    [Tooltip("일반 몬스터 체력 이만큼당 처치 점수 1점 (올림, 최소 1점)")]
    [SerializeField, InspectorName("체력 몇당 1점"), Min(1f)] private float bountyHealthPerPoint = 40f;
    [Tooltip("한 밤의 첫 보상에 필요한 점수")]
    [SerializeField, InspectorName("첫 보상 필요 점수"), Min(1)] private int bountyBasePoints = 20;
    [Tooltip("한 밤 안에서 보상을 받을 때마다 다음 필요 점수가 이만큼 늘어남 (0이면 항상 '첫 보상 필요 점수'마다 보상)")]
    [SerializeField, InspectorName("보상마다 늘어나는 점수"), Min(0)] private int bountyPointsStep = 0;
    [Tooltip("한 밤에서 몇 번째 보상부터 '현상금 상위 보상 타워'를 줄지 (3이면 1·2번째는 기본, 3번째부터 상위)")]
    [SerializeField, InspectorName("상위 보상 시작 번째"), Min(1)] private int bountyUpgradeStartAt = 3;
    [Tooltip("보상을 받았을 때 '현상금 보상 획득!' 표시를 보여 줄 시간(초)")]
    [SerializeField, InspectorName("보상 알림 시간(초)"), Min(0f)] private float bountyNoticeSeconds = 2.5f;

    private float BountyHealthPerPoint => Mathf.Max(1f, bountyHealthPerPoint);
    private int BountyUpgradeFrom => Mathf.Max(0, bountyUpgradeStartAt - 1);   // 이번 밤 이만큼 받은 뒤부터 상위 보상
    private int BountyPointsNeeded => Mathf.Max(1, bountyBasePoints + Mathf.Max(0, bountyPointsStep) * bountyRewardsThisNight);

    [Tooltip("현상금 보상으로 줄 타워 설계도 (그 타워의 제작 재료를 그대로 줌). 비우면 '타워 설치' 퀘스트의 타워(구리타워)를 사용")]
    [SerializeField, InspectorName("현상금 보상 타워")] private ItemData bountyRewardTower;

    [Tooltip("'상위 보상 시작 번째'부터 줄 상위 타워 설계도 (철타워). 비우면 계속 기본 보상")]
    [SerializeField, InspectorName("현상금 상위 보상 타워")] private ItemData bountyUpgradeTower;

    // 희귀 보상: 매 밤 '희귀 보상 시작 번째' 보상부터 '희귀 보상 간격'마다 타워 재료 대신 아래 희귀 재료를 줌
    //   기본값: 5번째부터 2번에 1번 → 5·7·9…번째 보상. '희귀 보상' 목록이 비어 있으면 사용 안 함
    [Tooltip("한 밤에서 몇 번째 보상부터 희귀 보상이 섞이는지 (5면 5번째부터)")]
    [SerializeField, InspectorName("희귀 보상 시작 번째"), Min(1)] private int bountyRareStartAt = 5;
    [Tooltip("시작 번째부터 몇 번에 1번 희귀 보상을 줄지 (2면 5·7·9…번째)")]
    [SerializeField, InspectorName("희귀 보상 간격"), Min(1)] private int bountyRareEvery = 2;
    [Tooltip("희귀 보상으로 줄 재료 (비우면 희귀 보상 없음)")]
    [SerializeField, InspectorName("희귀 보상")] private QuestReward[] bountyRareRewards = Array.Empty<QuestReward>();

    private int bountyPoints;
    private int bountyRewardsThisNight;
    private int bountyNight = -1;
    private float bountyNoticeUntil;
    private string bountyShown;
    private string bountyLastReward;

    private void RecordBounty(Enemy enemy)
    {
        if (!isActiveAndEnabled || enemy == null || enemy.IsMidBoss || enemy.IsFinalBoss) return;
        RefreshBountyNight();

        bountyPoints += Mathf.Max(1, Mathf.CeilToInt(enemy.maxHealth / BountyHealthPerPoint));

        // 필요 점수만큼 빼고 남은 점수는 다음 보상으로 이어서 쌓음 (큰 적을 잡아 두 번 넘치면 보상도 두 번)
        while (bountyPoints >= BountyPointsNeeded)
        {
            bountyPoints -= BountyPointsNeeded;
            GiveBountyReward();
        }
    }

    private void GiveBountyReward()
    {
        int index = bountyRewardsThisNight;
        bountyLastReward = BountyRewardText(index);
        bountyRewardsThisNight++;
        if (IsRareBounty(index))
        {
            foreach (QuestReward r in bountyRareRewards)
                if (r?.item != null && r.amount > 0) pendingRewards.Add(new InventorySlot(r.item, r.amount));
        }
        else
        {
            ItemData tower = BountyTower(index);
            if (tower?.requiredMaterials != null)
                foreach (CraftMaterial m in tower.requiredMaterials)
                    if (m?.item != null && m.amount > 0) pendingRewards.Add(new InventorySlot(m.item, m.amount));
        }
        nextRewardAttempt = 0f;
        bountyNoticeUntil = Time.unscaledTime + bountyNoticeSeconds;
    }

    // 밤(웨이브 번호)이 바뀌면 이번 밤 보상 횟수(= 필요 점수 단계)를 초기화. 쉬는 시간은 방금 끝난 밤에 포함
    private void RefreshBountyNight()
    {
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        int night = waveSystem != null ? waveSystem.CurrentWave : 0;
        if (night == bountyNight) return;
        bountyNight = night;
        bountyRewardsThisNight = 0;
    }

    // rewardIndex = 이번 밤 몇 번째 보상인지 (0부터)
    private ItemData BountyTower(int rewardIndex)
    {
        if (rewardIndex >= BountyUpgradeFrom && bountyUpgradeTower != null) return bountyUpgradeTower;
        if (bountyRewardTower != null) return bountyRewardTower;
        foreach (var q in quests)
            if (q != null && q.type == QuestType.PlaceTower && q.towerBlueprint != null) return q.towerBlueprint;
        return null;
    }

    // rewardIndex = 이번 밤 몇 번째 보상인지 (0부터). 희귀 보상 차례인지
    private bool IsRareBounty(int rewardIndex)
    {
        if (bountyRareRewards == null || bountyRareRewards.Length == 0) return false;
        int nth = rewardIndex + 1;
        int start = Mathf.Max(1, bountyRareStartAt);
        return nth >= start && (nth - start) % Mathf.Max(1, bountyRareEvery) == 0;
    }

    private string BountyRewardText(int rewardIndex)
    {
        if (!IsRareBounty(rewardIndex)) return BountyRewardText(BountyTower(rewardIndex));
        var parts = new List<string>();
        foreach (QuestReward r in bountyRareRewards)
            if (r?.item != null && r.amount > 0) parts.Add($"{r.item.itemName} {r.amount}");
        return parts.Count > 0 ? "<color=#ffb35a>희귀</color> " + string.Join(", ", parts) : "기본 재료";
    }

    private static string BountyRewardText(ItemData tower)
    {
        if (tower?.requiredMaterials == null) return "기본 재료";
        var parts = new List<string>();
        foreach (CraftMaterial m in tower.requiredMaterials)
            if (m?.item != null) parts.Add($"{m.item.itemName} {m.amount}");
        return parts.Count > 0 ? string.Join(", ", parts) : "기본 재료";
    }

    private void UpdateBounty()
    {
        RefreshBountyNight();
        string title, body;
        if (Time.unscaledTime < bountyNoticeUntil)
        {
            title = "현상금 보상 획득!";
            body = $"{bountyLastReward}\n다음 보상: {BountyPointsNeeded}점";
        }
        else
        {
            title = "현상금";
            string received = bountyRewardsThisNight > 0 ? $"   (이번 밤 {bountyRewardsThisNight}번)" : "";
            body = $"처치 점수  {bountyPoints}/{BountyPointsNeeded}{received}\n보상: {BountyRewardText(bountyRewardsThisNight)}";
        }

        string key = title + "\n" + body;
        if (key == bountyShown) return;
        bountyShown = key;
        tracker.ShowBounty(title, body);
    }

    // ===================== 긴급 퀘스트 (보스 웨이브) =====================
    // 중간 보스 / 마왕이 있는 웨이브가 시작되면 퀘스트창 아래에 '보스 처치' 칸을 띄움. 처치하면 잠깐 완료 표시 후 사라짐.
    // 보스가 없는 밤에는 '밤이 끝날 때까지 생존' 칸을 띄움.
    // 화면에 나오는 글은 QuestManager 인스펙터의 '긴급 퀘스트 문구'에서 바꿀 수 있음.
    //   글 안의 {보스} {시간} {보상} {밤} 은 실제 보스 이름 / 남은 시간(0:00) / 보상 이름 / 몇 번째 밤 으로 바뀜

    [Serializable]
    public sealed class UrgentNightText
    {
        [Tooltip("몇 번째 밤인지 (1부터)")]
        [InspectorName("밤 번호"), Min(1)] public int night = 1;
        [Tooltip("이 밤의 목표 문구. 기본 문구('밤이 끝날 때까지 생존' 또는 '{보스} 처치') 대신 나옴. {보스} {밤} 사용 가능")]
        [InspectorName("목표 문구")] public string goal;
    }

    [Serializable]
    public sealed class UrgentQuestTexts
    {
        [InspectorName("제목")] public string title = "긴급 퀘스트";
        [InspectorName("완료 제목")] public string doneTitle = "긴급 퀘스트 완료!";

        [Header("보스가 있는 밤")]
        [Tooltip("{보스} = 보스 이름")]
        [InspectorName("보스 목표")] public string bossGoal = "{보스} 처치";
        [InspectorName("보스 등장함")] public string bossAppeared = "보스가 나타났다!";
        [Tooltip("{시간} = 보스 등장까지 남은 시간")]
        [InspectorName("보스 등장까지")] public string bossCountdown = "등장까지 {시간}";
        [InspectorName("등장 시간 모름")] public string bossLate = "이번 밤이 끝날 무렵 등장";
        [Tooltip("{보상} = 보스가 떨어뜨리는 보상 이름")]
        [InspectorName("보상 안내")] public string bossReward = "보상: {보상}";
        [Tooltip("{보상} = 보스가 떨어뜨린 보상 이름")]
        [InspectorName("처치 후 보상 안내")] public string bossRewardDropped = "떨어진 보상 줍기: {보상}";

        [Header("보스가 없는 밤")]
        [InspectorName("생존 목표")] public string surviveGoal = "밤이 끝날 때까지 생존";
        [Tooltip("{시간} = 밤이 끝날 때까지 남은 시간")]
        [InspectorName("남은 시간")] public string surviveTimeLeft = "남은 시간 {시간}";
        [Tooltip("{밤} = 몇 번째 밤")]
        [InspectorName("생존 완료")] public string surviveDone = "{밤}번째 밤 생존";

        [Header("밤별 목표 문구 (선택)")]
        [Tooltip("특정 밤에만 목표 문구를 바꾸고 싶을 때 추가. 비워 두면 위의 기본 문구 사용")]
        [InspectorName("밤별 문구")] public UrgentNightText[] perNight = Array.Empty<UrgentNightText>();
    }

    [Header("긴급 퀘스트 문구")]
    [Tooltip("긴급 퀘스트 칸에 나오는 글. {보스} {시간} {보상} {밤} 은 실제 값으로 바뀜")]
    [SerializeField, InspectorName("긴급 퀘스트 문구")] private UrgentQuestTexts urgentTexts = new UrgentQuestTexts();

    private UrgentQuestTexts UrgentTexts => urgentTexts ??= new UrgentQuestTexts();

    // {보스} {시간} {보상} {밤} 자리를 실제 값으로 채움. 문구가 비어 있으면 기본 문구 사용
    private static string FillUrgent(string text, string fallback, string boss = null, float time = -1f, string reward = null, int night = 0)
    {
        string s = string.IsNullOrEmpty(text) ? fallback : text;
        if (boss != null) s = s.Replace("{보스}", boss);
        if (time >= 0f) s = s.Replace("{시간}", $"{(int)time / 60}:{(int)time % 60:00}");
        if (reward != null) s = s.Replace("{보상}", reward);
        if (night > 0) s = s.Replace("{밤}", night.ToString());
        return s;
    }

    // 밤별 문구가 있으면 그것을, 없으면 기본 목표 문구를 사용
    private string UrgentGoal(string defaultGoal, string fallback, string boss, int night)
    {
        string goal = defaultGoal;
        if (UrgentTexts.perNight != null)
            foreach (UrgentNightText n in UrgentTexts.perNight)
                if (n != null && n.night == night && !string.IsNullOrWhiteSpace(n.goal)) { goal = n.goal; break; }
        return FillUrgent(goal, fallback, boss, night: night);
    }

    private const float UrgentDoneSeconds = 4f;
    private WaveSystem waveSystem;
    private Enemy urgentBoss;
    private string urgentReward;
    private int urgentNight;
    private float urgentDoneUntil;
    private string urgentShown;

    private void UpdateUrgentQuest()
    {
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        bool inWave = waveSystem != null && !waveSystem.IsCleared &&
            (waveSystem.Phase == WaveSystem.WavePhase.Announcing || waveSystem.Phase == WaveSystem.WavePhase.Wave);

        if (urgentBoss == null && inWave)
        {
            Wave wave = waveSystem.CurrentWaveData;
            Enemy boss = MidBossOf(wave);
            if (boss != null && !defeatedBosses.Contains(boss.gameObject))
            {
                urgentBoss = boss;
                urgentNight = waveSystem.CurrentWave;
                urgentReward = RewardName(wave);
                urgentDoneUntil = 0f;
            }
        }

        string title = null, body = null;
        if (urgentBoss != null)
        {
            string name = string.IsNullOrWhiteSpace(urgentBoss.DisplayName) ? urgentBoss.name : urgentBoss.DisplayName;
            UrgentQuestTexts t = UrgentTexts;
            string goal = UrgentGoal(t.bossGoal, "{보스} 처치", name, urgentNight);
            if (urgentDoneUntil <= 0f && defeatedBosses.Contains(urgentBoss.gameObject))
                urgentDoneUntil = Time.unscaledTime + UrgentDoneSeconds;

            if (urgentDoneUntil > 0f)
            {
                if (Time.unscaledTime < urgentDoneUntil)
                {
                    title = FillUrgent(t.doneTitle, "긴급 퀘스트 완료!");
                    body = $"{goal}  1/1" + (urgentReward != null
                        ? "\n" + FillUrgent(t.bossRewardDropped, "떨어진 보상 줍기: {보상}", reward: urgentReward) : "");
                }
                else urgentBoss = null;
            }
            else if (!inWave) urgentBoss = null;   // 처치하지 못하고 웨이브가 끝남 (게임 오버 등)
            else
            {
                title = FillUrgent(t.title, "긴급 퀘스트");
                string when;
                if (waveSystem.BossSpawnedThisWave) when = FillUrgent(t.bossAppeared, "보스가 나타났다!");
                else
                {
                    float left = waveSystem.PhaseRemaining;
                    when = left >= 0f
                        ? FillUrgent(t.bossCountdown, "등장까지 {시간}", time: left)
                        : FillUrgent(t.bossLate, "이번 밤이 끝날 무렵 등장");
                }
                body = $"{goal}  0/1\n{when}" + (urgentReward != null
                    ? "\n" + FillUrgent(t.bossReward, "보상: {보상}", reward: urgentReward) : "");
            }
        }

        if (urgentBoss == null) SurviveQuest(inWave, ref title, ref body);

        string key = title == null ? null : title + "\n" + body;
        if (key == urgentShown) return;
        urgentShown = key;
        tracker.ShowUrgent(title, body);
    }

    // 보스가 없는 밤: '밤이 끝날 때까지 생존' 긴급 퀘스트. 밤을 버티면 잠깐 완료 표시 후 사라짐 (게임 오버면 바로 사라짐)
    private int surviveWave;
    private float surviveDoneUntil;

    private void SurviveQuest(bool inWave, ref string title, ref string body)
    {
        if (waveSystem == null || waveSystem.IsGameOver) { surviveWave = 0; surviveDoneUntil = 0f; return; }

        if (inWave && MidBossOf(waveSystem.CurrentWaveData) == null)
        {
            surviveWave = waveSystem.CurrentWave;
            surviveDoneUntil = 0f;
            float left = waveSystem.PhaseRemaining;
            UrgentQuestTexts t = UrgentTexts;
            title = FillUrgent(t.title, "긴급 퀘스트");
            body = UrgentGoal(t.surviveGoal, "밤이 끝날 때까지 생존", null, surviveWave) +
                   (left >= 0f ? "\n" + FillUrgent(t.surviveTimeLeft, "남은 시간 {시간}", time: left) : "");
            return;
        }

        if (surviveWave > 0 && !inWave)
        {
            if (surviveDoneUntil <= 0f) surviveDoneUntil = Time.unscaledTime + UrgentDoneSeconds;
            if (Time.unscaledTime < surviveDoneUntil)
            {
                title = FillUrgent(UrgentTexts.doneTitle, "긴급 퀘스트 완료!");
                body = FillUrgent(UrgentTexts.surviveDone, "{밤}번째 밤 생존", night: surviveWave);
                return;
            }
            surviveWave = 0;
            surviveDoneUntil = 0f;
        }
    }

    private static Enemy MidBossOf(Wave wave)
    {
        if (wave?.monster == null) return null;
        foreach (Monster m in wave.monster)
        {
            if (m == null || !m.enabled || m.enemyPrefab == null) continue;
            Enemy e = m.enemyPrefab.GetComponent<Enemy>();
            if (e != null && (e.IsMidBoss || e.IsFinalBoss)) return e;   // 2·4밤 중간 보스 + 5밤 마왕
        }
        return null;
    }

    private static string RewardName(Wave wave)
    {
        ItemData item = wave?.bossDropPrefab != null ? wave.bossDropPrefab.GetComponent<ItemPickup>()?.itemData : null;
        return item != null ? ItemLabel(item) : null;   // 2밤 거인 → 버프 타워 설계도, 4밤 네크로맨서 → 폭탄 타워 설계도
    }

    // ───── 순서와 상관없이 '이미 한 것'도 인정하기 위한 기록 ─────
    // 지금까지 주운 재료 수 (타워 제작에 써 버려도 남음) / 지금까지 설치한 타워 수 / 재료 위치 표시를 한 번이라도 했는지
    private readonly Dictionary<ItemData, int> pickedTotal = new Dictionary<ItemData, int>();
    private readonly Dictionary<GameObject, int> placedTotal = new Dictionary<GameObject, int>();
    private bool everTrackedItem;

    private bool PlacedBefore(QuestDefinition quest)
    {
        int need = Mathf.Max(1, quest.amount);
        if (quest.anyTower)
        {
            int total = 0;
            foreach (int n2 in placedTotal.Values) total += n2;
            return total >= need;
        }
        if (quest.towerBlueprint == null || quest.towerBlueprint.towerPrefab == null) return false;
        return placedTotal.TryGetValue(quest.towerBlueprint.towerPrefab, out int n) && n >= need;
    }

    // ───── 설계도 보너스: 설계도를 주우면 그 타워 1개분 재료를 바로 줌 ─────
    // 튜토리얼 타워(구리타워)는 제외: 튜토리얼에서 재료를 직접 모으는 퀘스트가 있기 때문
    [Header("설계도 보너스")]
    [Tooltip("설계도를 주우면 그 타워를 1개 지을 수 있는 재료를 바로 줌")]
    [SerializeField, InspectorName("설계도 획득 시 재료 지급")] private bool blueprintGivesMaterials = true;

    private ItemData TutorialTower
    {
        get
        {
            foreach (var q in quests)
                if (q != null && q.type == QuestType.PlaceTower && q.towerBlueprint != null) return q.towerBlueprint;
            return null;
        }
    }

    // 이 설계도를 주웠을 때 재료 보너스를 주는지 (획득 팝업 문구에도 사용)
    public bool GivesBlueprintMaterials(ItemData blueprint)
    {
        return blueprintGivesMaterials && blueprint != null && blueprint.itemType == ItemType.Tower &&
            blueprint.requiredMaterials != null && blueprint.requiredMaterials.Length > 0 && blueprint != TutorialTower;
    }

    public static string MaterialListText(ItemData tower) => BountyRewardText(tower);

    private void GiveBlueprintMaterials(ItemData blueprint)
    {
        if (!GivesBlueprintMaterials(blueprint)) return;
        foreach (CraftMaterial m in blueprint.requiredMaterials)
            if (m?.item != null && m.amount > 0) pendingRewards.Add(new InventorySlot(m.item, m.amount));
        nextRewardAttempt = 0f;
    }

    public void RecordMaterialPickup(ItemData item, int amount)
    {
        if (item != null && amount > 0)
            pickedTotal[item] = (pickedTotal.TryGetValue(item, out int had) ? had : 0) + amount;

        if (item != null && amount > 0 && item.itemType == ItemType.Tower)
            GiveBlueprintMaterials(item);

        var quest = Current;
        if (!isActiveAndEnabled || quest?.type != QuestType.CollectMaterials ||
            item == null || item.itemType != ItemType.Material || amount <= 0)
            return;

        for (int i = 0; i < materialProgress.Length; i++)
        {
            var material = quest.materials[i];
            if (material?.item != item || item.itemType != ItemType.Material || amount <= 0) continue;
            int credited = Mathf.Min(amount, Mathf.Max(1, material.amount) - materialProgress[i]);
            if (credited <= 0) continue;
            materialProgress[i] += credited;
            amount -= credited;
            dirty = true;
        }
        if (MaterialsComplete(quest)) Advance();
    }

    public void RecordEnemyDefeat(Enemy enemy)
    {
        if (TutorialTargetPractice.IsDummy(enemy)) return;   // 튜토리얼 연습용 고블린은 점수·퀘스트 집계 없음
        RecordBounty(enemy);

        // 보스는 한 번만 나오므로 처치 기록을 남겨 둠 (그 퀘스트 차례가 되기 전에 잡아도 인정)
        if (enemy != null && (enemy.IsMidBoss || enemy.IsFinalBoss) && enemy.QuestSourcePrefab != null)
            defeatedBosses.Add(enemy.QuestSourcePrefab);

        var quest = Current;
        if (isActiveAndEnabled && quest?.type == QuestType.DefeatEnemy && quest.enemyPrefab != null && enemy != null &&
            (enemy == quest.enemyPrefab || enemy.QuestSourcePrefab == quest.enemyPrefab.gameObject))
            CountObjective(quest);
    }

    private bool everQuickPlaced;

    // 둔화탄 퀘스트: 퀘스트가 뜬 뒤 둔화탄으로 맞힌 '서로 다른 적' 수 (같은 적을 여러 번 맞혀도 1)
    private readonly HashSet<Enemy> slowShotEnemies = new HashSet<Enemy>();

    // PlayerAttack이 둔화탄으로 적을 맞혔을 때 호출 (= 타워에게 표적 지시)
    public void RecordSlowShot(Enemy enemy)
    {
        var quest = Current;
        if (enemy == null || quest?.type != QuestType.SlowShotEnemy) return;
        if (!slowShotEnemies.Add(enemy)) return;
        progress = Mathf.Min(slowShotEnemies.Count, Mathf.Max(1, quest.amount));
        dirty = true;
        if (progress >= Mathf.Max(1, quest.amount)) Advance();
    }

    // quick = 빠른 제작(Z/X/R)으로 시작한 설치인지
    public void RecordTowerPlacement(GameObject prefab, bool quick = false)
    {
        if (quick) everQuickPlaced = true;
        if (prefab != null)
            placedTotal[prefab] = (placedTotal.TryGetValue(prefab, out int had) ? had : 0) + 1;

        var quest = Current;
        if (isActiveAndEnabled && quest?.type == QuestType.PlaceTower && prefab != null &&
            (quest.anyTower ||
             quest.towerBlueprint != null && quest.towerBlueprint.itemType == ItemType.Tower &&
             quest.towerBlueprint.towerPrefab == prefab))
            CountObjective(quest);
    }

    // 제작창 재료 그림 / 지도 목록에서 아이템 위치 표시를 켰을 때
    private void OnItemTracked(ItemData item)
    {
        if (item != null) everTrackedItem = true;
        if (item != null && Current?.type == QuestType.TrackItem) Advance();
        else if (item != null && Current?.type == QuestType.OpenMap && MapPanelOpen()) Advance();
    }

    private void CountObjective(QuestDefinition quest)
    {
        dirty = true;
        if (++progress >= Mathf.Max(1, quest.amount)) Advance();
    }

    // ───── 퀘스트 완료 알림: 퀘스트 창에 잠깐 '퀘스트 완료! + 보상'을 보여 줌 (게임은 멈추지 않음) ─────
    [Header("퀘스트 완료 알림")]
    [Tooltip("퀘스트를 끝냈을 때 퀘스트 창에 '퀘스트 완료!'와 받은 보상을 보여 줄 시간(초). 0이면 알림 없음")]
    [SerializeField, InspectorName("완료 알림 시간(초)"), Min(0f)] private float questNoticeSeconds = 2.5f;

    private float questNoticeUntil;
    private int flashedQuestIndex = -1;
    private bool questNoticeShown;
    private readonly List<string> questNoticeTitles = new List<string>();
    private readonly List<string> questNoticeRewards = new List<string>();

    private void NoticeQuestComplete(QuestDefinition quest)
    {
        if (quest == null || questNoticeSeconds <= 0f) return;
        if (Time.unscaledTime >= questNoticeUntil) { questNoticeTitles.Clear(); questNoticeRewards.Clear(); }
        // 여러 퀘스트가 한꺼번에 끝나면 (이미 해 둔 것 인정) 한 알림에 모아서 보여 줌
        questNoticeTitles.Add(string.IsNullOrWhiteSpace(quest.title) ? "퀘스트" : quest.title);
        if (quest.rewards != null)
            foreach (var r in quest.rewards)
                if (r?.item != null && r.amount > 0)
                    questNoticeRewards.Add(ItemLabel(r.item) + (r.item.itemType == ItemType.Tower ? "" : $" {r.amount}"));
        questNoticeUntil = Time.unscaledTime + questNoticeSeconds;
        questNoticeShown = false;
        AudioManager.Instance?.PlayItemPickup();
    }

    // 알림을 보여 주는 중이면 true (그동안 다음 퀘스트 표시는 잠깐 미룸)
    private bool UpdateQuestNotice()
    {
        if (Time.unscaledTime < questNoticeUntil)
        {
            if (!questNoticeShown)
            {
                questNoticeShown = true;
                string body = string.Join(", ", questNoticeTitles);
                if (questNoticeRewards.Count > 0)
                    body += $"\n<color=#ffd166>+ {string.Join(", ", questNoticeRewards)}</color>";
                tracker.Show("퀘스트 완료!", body);   // 제목 칸은 색 태그를 지원하지 않음
                tracker.Flash(new Color(0.49f, 0.99f, 0.54f));   // 완료는 초록색으로 번쩍
            }
            return true;
        }
        if (questNoticeShown)
        {
            questNoticeShown = false;
            dirty = true;   // 알림이 끝나면 다음 퀘스트를 보여 줌
        }
        return false;
    }

    private void Advance()
    {
        NoticeQuestComplete(Current);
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
        // '다시 도전' 때도 튜토리얼 퀘스트를 건너뛰지 않음 (처음 시작한 것처럼)
        progress = 0;
        mapSeen = 0f;
        var quest = Current;
        materialProgress = quest?.type == QuestType.CollectMaterials
            ? new int[quest.materials?.Length ?? 0]
            : Array.Empty<int>();
        creditOwnedMaterials = quest?.type == QuestType.CollectMaterials;
        // 빠른 설치 퀘스트는 퀘스트가 뜬 뒤에 한 설치만 인정 (앞 퀘스트에서 R로 지었으면 퀘스트가 보이기도 전에 끝나 버림)
        if (quest?.type == QuestType.QuickPlaceTower) everQuickPlaced = false;
        slowShotEnemies.Clear();
        dirty = true;
    }

    // 재료 획득 퀘스트가 시작될 때 이미 가진 재료를 진행도에 반영 (앞 퀘스트 중에 미리 주운 재료)
    private void CreditOwnedMaterials(QuestDefinition quest)
    {
        var inventory = InventoryManager.Instance;
        if (inventory == null) return;
        creditOwnedMaterials = false;
        for (int i = 0; i < materialProgress.Length; i++)
        {
            var material = quest.materials[i];
            if (material?.item == null || material.item.itemType != ItemType.Material) continue;
            // 지금 가진 수와 지금까지 주운 수 중 큰 쪽 (미리 주워서 타워 제작에 써 버렸어도 인정)
            int have = Mathf.Max(inventory.GetItemCount(material.item),
                pickedTotal.TryGetValue(material.item, out int picked) ? picked : 0);
            int owned = Mathf.Min(have, Mathf.Max(1, material.amount));
            if (owned > materialProgress[i]) { materialProgress[i] = owned; dirty = true; }
        }
        if (MaterialsComplete(quest)) Advance();
    }

    private bool MaterialsComplete(QuestDefinition quest)
    {
        if (materialProgress.Length == 0) return false;
        for (int i = 0; i < materialProgress.Length; i++)
        {
            var material = quest.materials[i];
            if (material?.item == null || material.item.itemType != ItemType.Material) return false;
            if (materialProgress[i] < Mathf.Max(1, material.amount)) return false;
        }
        return true;
    }

    // 가진 설계도 개수 (specific을 정하면 그 설계도만)
    private static int CountBlueprints(ItemData specific)
    {
        var inventory = InventoryManager.Instance;
        if (inventory == null) return 0;
        int count = 0;
        foreach (InventorySlot slot in inventory.slots)
        {
            if (slot?.item == null || slot.count <= 0 || slot.item.itemType != ItemType.Tower) continue;
            if (specific == null || slot.item == specific) count += slot.count;
        }
        return count;
    }

    private bool CraftPanelOpen()
    {
        if (craftUI == null) craftUI = FindAnyObjectByType<TowerCraftUI>(FindObjectsInactive.Include);
        return craftUI != null && craftUI.craftPanel != null && craftUI.craftPanel.activeInHierarchy;
    }

    private bool MapPanelOpen()
    {
        if (mapUI == null) mapUI = FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        return mapUI != null && mapUI.mapPanel != null && mapUI.mapPanel.activeInHierarchy;
    }

    // 퀘스트 완료 보상 한 줄 (보상이 없으면 빈 문자열)
    private static string RewardLine(QuestDefinition quest)
    {
        if (quest?.rewards == null || quest.rewards.Length == 0) return "";
        var parts = new List<string>();
        foreach (var r in quest.rewards)
            if (r?.item != null && r.amount > 0) parts.Add(ItemLabel(r.item) + (r.item.itemType == ItemType.Tower ? "" : $" {r.amount}"));
        return parts.Count > 0 ? $"\n<color=#ffd166>보상: {string.Join(", ", parts)}</color>" : "";
    }

    // 설계도는 '○○ 설계도'로 표시
    private static string ItemLabel(ItemData item)
    {
        if (item == null) return "";
        string name = string.IsNullOrWhiteSpace(item.itemName) ? item.name : item.itemName;
        return item.itemType == ItemType.Tower ? $"{name} 설계도" : name;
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
                if (quest.anyTower) return $"아무 타워나 설치  {progress}/{Mathf.Max(1, quest.amount)}";
                return quest.towerBlueprint != null && quest.towerBlueprint.itemType == ItemType.Tower &&
                    quest.towerBlueprint.towerPrefab != null
                    ? $"{quest.towerBlueprint.itemName} 설치  {progress}/{Mathf.Max(1, quest.amount)}"
                    : missingTarget;
            case QuestType.ObtainBlueprint:
                return quest.towerBlueprint != null
                    ? $"{quest.towerBlueprint.itemName} 설계도 줍기  {progress}/1"
                    : $"설계도 줍기  {progress}/{Mathf.Max(1, quest.amount)}";
            case QuestType.OpenCraft:
                return "E → 타워 탭에서 설계도 선택";
            case QuestType.QuickPlaceTower:
                return "Z/X로 설계도 고르기 → R → 클릭으로 설치  0/1";
            case QuestType.SlowShotEnemy:
                return $"좌클릭 냉각 캡슐로 적 맞히기  {progress}/{Mathf.Max(1, quest.amount)}\n맞힌 적은 느려지고 타워가 먼저 공격해요";
            case QuestType.TrackItem:
                return "제작창의 재료 그림 누르기";
            case QuestType.OpenMap:
                return "M 지도 목록에서 아이템 누르기";
            case QuestType.ObtainItem:
                return quest.item != null ? $"{quest.item.itemName} 얻기  0/1" : missingTarget;
            case QuestType.ReachZone:
                return !string.IsNullOrWhiteSpace(quest.zoneName) ? $"{quest.zoneName}에 도착" : missingTarget;
            case QuestType.ReadJournal:
                return "연구소 안쪽의 연구 일지 읽기 [F]";
            default:
                return missingTarget;
        }
    }
}
