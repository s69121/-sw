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
    [InspectorName("아이템 획득")] ObtainItem,
    [InspectorName("구역 도착 (공장·연구소 등)")] ReachZone,
    [InspectorName("(사용 안 함)")] ReadJournal,   // 연구 일지 삭제됨. 뒤 항목 번호가 바뀌지 않게 자리만 남김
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
        PortalQuestStarted = null;
        PortalCaptured = null;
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
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        if (waveSystem != null) waveSystem.enabled = false;   // 있으면 멈추고
        HoldingWaves = true;                                  // WaveSystem이 없거나 꺼져 있어도 튜토리얼은 진행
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
        PortalSiegeManager.AreaEntered += OnSiegeEntered;
        PortalSiegeManager.AreaStabilized += OnSiegeStabilized;
        PortalSiegeManager.PortalDestroyed += OnSiegePortalDestroyed;
    }

    private void OnDisable()
    {
        tracker?.SetVisible(false);
        MaterialMapTracker.Tracked -= OnItemTracked;
        PortalSiegeManager.AreaEntered -= OnSiegeEntered;
        PortalSiegeManager.AreaStabilized -= OnSiegeStabilized;
        PortalSiegeManager.PortalDestroyed -= OnSiegePortalDestroyed;
    }

    private void Update()
    {
        DeliverPendingRewards();
        ReleaseWavesIfReady();
        UpdatePortalEntry();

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
                if (MapPanelOpen() && MaterialMapTracker.SelectedItem != null)
                {
                    mapSeen += Time.unscaledDeltaTime;
                    if (mapSeen >= mapCheckSeconds) Advance();
                }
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
        // 남은 시간 / 포탈 진행 줄이 바뀌면 (1초마다) 퀘스트창을 다시 그림
        string goal = GoalLine();
        if (goal != lastGoalLine) { lastGoalLine = goal; dirty = true; }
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
            tracker.Show("퀘스트", lastGoalLine + "모든 퀘스트 완료");
            return;
        }

        string title = string.IsNullOrWhiteSpace(quest?.title) ? "퀘스트" : quest.title;
        tracker.Show($"{questIndex + 1}/{quests.Length}  {title}", lastGoalLine + Describe(quest) + RewardLine(quest));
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

    // ===================== 긴급 퀘스트 (포탈 안정화) =====================
    // 경찰서·공장·연구소 같은 구역마다 적의 본거지 '포탈'이 있음.
    // 플레이어가 그 구역에 처음 들어가면 퀘스트창 아래 빨간 '긴급 퀘스트' 칸에 그 구역의 포탈 안정화 목표(지키는 보스 처치)가 뜸.
    // 지키는 보스를 모두 처치하면 '안정화 완료'와 보상을 잠깐 보여 준 뒤 사라짐. 여러 구역이 동시에 진행 중이면 한 칸에 모두 표시.
    // 어떤 구역에 어떤 보스가 있는지는 QuestManager 인스펙터의 '포탈 목록'에서 정함.
    //
    // ── 웨이브 시스템 연결 (새 웨이브 시스템이 만들어지면 그쪽에서 아래만 쓰면 됨) ──
    //   QuestManager.PortalQuestStarted += portal => { /* portal.portal 위치에서 portal.bosses 소환 */ };
    //   QuestManager.PortalCaptured     += portal => { /* 그 포탈에서 적 스폰 중지 */ };
    //   보스 처치는 Enemy가 죽을 때 RecordEnemyDefeat로 자동 집계됨
    //     (소환할 때 enemy.QuestSourcePrefab = 보스 프리팹 을 넣어 주면 가장 정확함. 안 넣어도 보스 이름이 같으면 인정)
    //   보스 없이 직접 안정화 처리: QuestManager.Instance.CapturePortal("경찰서")
    //   상태 확인: IsPortalActive("공장") / IsPortalCaptured("연구소") / Portals

    [Serializable]
    public sealed class PortalQuest
    {
        [Tooltip("CityMap 구역 이름 (예: 경찰서, 공장, 연구소). 이 구역에 처음 들어가면 긴급 퀘스트 시작")]
        [InspectorName("구역 이름")] public string zoneName;
        [Tooltip("포탈을 지키는 보스. 모두 처치하면 포탈 안정화")]
        [InspectorName("지키는 보스")] public Enemy[] bosses = Array.Empty<Enemy>();
        [Tooltip("포탈 오브젝트 (나중에 웨이브 시스템이 보스·적 소환 위치로 사용). 비워도 됨")]
        [InspectorName("포탈")] public Transform portal;
        [Tooltip("구역 테두리에서 이 거리 안이면 진입으로 봄 (0 = 구역 안에 들어가야 함)")]
        [InspectorName("진입 반경"), Min(0f)] public float radius = 0f;
        [InspectorName("안정화 보상")] public QuestReward[] rewards = Array.Empty<QuestReward>();
        [Tooltip("M 지도에 보여 줄 위험도 = 해골 개수 (안정화하면 사라짐). 0이면 표시 안 함")]
        [InspectorName("위험도 (해골 수)"), Range(0, 5)] public int danger = 1;
        [Tooltip("안정화하기 전까지 화면 아래 TIP 상자에 보여 줄 안내. {구역} = 구역 이름. 비우면 TIP 없음")]
        [InspectorName("TIP 안내"), TextArea(1, 3)]
        public string tip = "<color=#ff6a6a>포탈</color>을 제거해 구역을 <color=#ffb35a>안정화</color>해야 {구역}에서 나갈 수 있습니다.";
    }

    [Header("긴급 퀘스트 (포탈 안정화)")]
    [Tooltip("구역마다 포탈과 그 포탈을 지키는 보스")]
    [SerializeField, InspectorName("포탈 목록")] private PortalQuest[] portals = Array.Empty<PortalQuest>();
    [Tooltip("포탈을 안정화한 뒤 '안정화 완료' 표시를 보여 줄 시간(초)")]
    [SerializeField, InspectorName("안정화 완료 표시 시간(초)"), Min(0f)] private float portalDoneSeconds = 6f;
    [Tooltip("포탈을 몇 개째 안정화했는지에 따라 마왕에게 생기는 약화 (위에서부터 1개째, 2개째, 3개째). 어느 구역인지는 상관없음")]
    [SerializeField, InspectorName("안정화 효과 (마왕 약화)")]
    private string[] stabilizeEffects = { "중간보스 소환 봉인", "흡혈 봉인", "방어막 제거" };

    // 지금까지 안정화한 포탈 수 / n개째(1부터) 안정화 효과. 나중에 마왕 스크립트가 이 값을 보고 능력을 끄면 됨
    public int StabilizedCount
    {
        get
        {
            int n = 0;
            foreach (PortalProgress p in portalProgress) if (p.captured) n++;
            return n;
        }
    }
    public int StabilizeTotal => Mathf.Max(portals?.Length ?? 0, stabilizeEffects?.Length ?? 0);
    public IReadOnlyList<string> StabilizeEffects => stabilizeEffects ?? Array.Empty<string>();
    public string StabilizeEffect(int order) =>
        stabilizeEffects != null && order >= 1 && order <= stabilizeEffects.Length ? stabilizeEffects[order - 1] : null;
    // 몇 개째 안정화였는지 (안정화 안 했으면 0)
    public int StabilizeOrder(string zoneName) => TryGetPortal(zoneName, out _, out PortalProgress p) ? p.order : 0;

    // 구역에 처음 들어가 긴급 퀘스트가 시작될 때 / 포탈을 안정화했을 때 (웨이브 시스템 연결용)
    public static event Action<PortalQuest> PortalQuestStarted;
    public static event Action<PortalQuest> PortalCaptured;

    private sealed class PortalProgress
    {
        public bool started, captured, portalBroken;
        public bool[] killed = Array.Empty<bool>();
        public float doneUntil;
        public int order;   // 몇 개째로 안정화했는지 (1부터)
    }

    private PortalProgress[] portalProgress = Array.Empty<PortalProgress>();
    private WaveSystem waveSystem;
    private string urgentShown;

    public IReadOnlyList<PortalQuest> Portals => portals;
    public bool IsPortalActive(string zoneName) => TryGetPortal(zoneName, out _, out PortalProgress p) && p.started && !p.captured;
    public bool IsPortalCaptured(string zoneName) => TryGetPortal(zoneName, out _, out PortalProgress p) && p.captured;

    // 진행 중인 포탈 안정화의 TIP (가장 최근에 들어간 구역 우선). 없으면 null. TutorialGuide가 퀘스트 TIP보다 먼저 보여 줌
    public string CurrentPortalTip
    {
        get
        {
            if (!isActiveAndEnabled || lastPortalIndex < 0) return null;
            EnsurePortalProgress();
            for (int n = 0; n < portals.Length; n++)
            {
                int i = (lastPortalIndex - n + portals.Length) % portals.Length;
                PortalQuest portal = portals[i];
                if (portal == null || !portalProgress[i].started || portalProgress[i].captured) continue;
                return string.IsNullOrWhiteSpace(portal.tip) ? null : portal.tip.Replace("{구역}", portal.zoneName);
            }
            return null;
        }
    }

    private int lastPortalIndex = -1;

    // maybeFinal 호환: 포탈 전투 시작 (AreaEntered 이벤트와 같음, 이미 시작했으면 무시)
    public void BeginPortalSiege(string zoneName)
    {
        int i = PortalIndex(zoneName);
        if (i >= 0 && !portalProgress[i].started) StartPortal(i);
    }

    // 보스 처치와 상관없이 포탈을 안정화 처리 (아직 시작 안 한 포탈이면 시작부터 함)
    public void CapturePortal(string zoneName)
    {
        int i = PortalIndex(zoneName);
        if (i < 0) return;
        if (!portalProgress[i].started) StartPortal(i);
        CapturePortal(i);
    }

    private int PortalIndex(string zoneName)
    {
        EnsurePortalProgress();
        for (int i = 0; i < portals.Length; i++)
            if (portals[i] != null && portals[i].zoneName == zoneName) return i;
        return -1;
    }

    private bool TryGetPortal(string zoneName, out PortalQuest portal, out PortalProgress progress)
    {
        int i = PortalIndex(zoneName);
        portal = i >= 0 ? portals[i] : null;
        progress = i >= 0 ? portalProgress[i] : null;
        return i >= 0;
    }

    // 인스펙터에서 목록 길이가 바뀌어도 맞춰 줌
    private void EnsurePortalProgress()
    {
        if (portals == null) portals = Array.Empty<PortalQuest>();
        if (portalProgress.Length == portals.Length) return;
        var resized = new PortalProgress[portals.Length];
        for (int i = 0; i < resized.Length; i++)
            resized[i] = i < portalProgress.Length ? portalProgress[i] : new PortalProgress();
        portalProgress = resized;
    }

    // ───── 포탈 전투(PortalSiegeManager) 연결 ─────
    // 경계 앞에서 F로 진입 → 긴급 퀘스트 시작 / 포탈 파괴 → 2단계 습격 / 습격을 다 막으면 → 안정화 완료
    // 그 구역이 PortalSiegeManager에 있으면 '지키는 보스'는 그쪽 2단계 습격의 중간보스로 자동으로 맞춤
    private static PortalSiegeManager Siege => PortalSiegeManager.Instance;
    private bool SiegeManages(PortalQuest portal) => portal != null && Siege != null && Siege.HasArea(portal.zoneName);

    private void OnSiegeEntered(string zone)
    {
        int i = PortalIndex(zone);
        if (i >= 0 && !portalProgress[i].started) StartPortal(i);
        dirty = true;
    }

    private void OnSiegePortalDestroyed(string zone)
    {
        int i = PortalIndex(zone);
        if (i >= 0) portalProgress[i].portalBroken = true;
        AudioManager.Instance?.PlayItemPickup();
    }

    private void OnSiegeStabilized(string zone) => CapturePortal(zone);

    // 그 구역 포탈이 아직 살아 있는지 (M 지도 포탈 표시용). 포탈 전투가 없으면 안정화 전까지 살아 있는 것으로 봄
    public bool IsPortalStanding(string zoneName)
    {
        if (!TryGetPortal(zoneName, out PortalQuest portal, out PortalProgress p) || p.captured) return false;
        return !SiegeManages(portal) || Siege.IsPortalAlive(zoneName);
    }

    // 포탈 위치 (QuestManager '포탈' 칸 → 없으면 PortalSiegeManager의 포탈)
    public Transform PortalTransform(PortalQuest portal)
    {
        if (portal == null) return null;
        if (portal.portal != null) return portal.portal;
        return Siege != null ? Siege.PortalOf(portal.zoneName) : null;
    }

    // Update에서 호출: 플레이어가 아직 시작 안 한 포탈 구역에 들어왔는지 (포탈 전투가 맡은 구역은 F 진입 때 시작)
    private void UpdatePortalEntry()
    {
        EnsurePortalProgress();
        if (portals.Length == 0 || PauseManager.IsPaused) return;
        if (player == null) player = GameObject.FindWithTag("Player")?.transform;
        if (player == null) return;

        for (int i = 0; i < portals.Length; i++)
        {
            PortalQuest portal = portals[i];
            if (portal == null || portalProgress[i].started || SiegeManages(portal) ||
                !TryGetZone(portal.zoneName, out Rect zone)) continue;
            if (DistanceToRect(player.position, zone) <= portal.radius) StartPortal(i);
        }
    }

    private void StartPortal(int i)
    {
        PortalProgress p = portalProgress[i];
        if (SiegeManages(portals[i])) portals[i].bosses = Siege.BossesOf(portals[i].zoneName).ToArray();
        p.started = true;
        p.captured = false;
        p.portalBroken = false;
        p.killed = new bool[portals[i].bosses?.Length ?? 0];
        lastPortalIndex = i;
        AudioManager.Instance?.PlayItemPickup();
        PortalQuestStarted?.Invoke(portals[i]);
    }

    private void CapturePortal(int i)
    {
        PortalProgress p = portalProgress[i];
        if (p.captured) return;
        p.order = StabilizedCount + 1;
        p.captured = true;
        p.doneUntil = Time.unscaledTime + portalDoneSeconds;

        if (portals[i].rewards != null)
            foreach (QuestReward r in portals[i].rewards)
                if (r?.item != null && r.amount > 0) pendingRewards.Add(new InventorySlot(r.item, r.amount));
        nextRewardAttempt = 0f;
        AudioManager.Instance?.PlayItemPickup();
        // 마왕 약화(DemonKingBoss)·야간 몬스터 종류(NightEnemySpawner)·마왕 등장 준비는 이 수를 봄
        SurvivalTimeManager.Instance?.SetCapturedZoneCount(StabilizedCount);
        dirty = true;
        PortalCaptured?.Invoke(portals[i]);
    }

    // RecordEnemyDefeat에서 호출: 진행 중인 포탈의 보스면 처치 표시 (같은 보스가 2마리면 1마리씩 따로 셈)
    private void RecordPortalBossDefeat(Enemy enemy)
    {
        if (enemy == null || enemy.SummonedByFinalBoss) return;   // 마왕이 부른 중간보스는 포탈과 상관없음
        EnsurePortalProgress();
        for (int i = 0; i < portals.Length; i++)
        {
            PortalProgress p = portalProgress[i];
            Enemy[] bosses = portals[i]?.bosses;
            if (!p.started || p.captured || bosses == null) continue;

            bool counted = false;
            for (int b = 0; b < bosses.Length && b < p.killed.Length; b++)
            {
                if (p.killed[b] || !IsSameEnemy(enemy, bosses[b])) continue;
                p.killed[b] = true;
                counted = true;
                break;
            }
            if (!counted) continue;
            dirty = true;
            // 포탈 전투가 맡은 구역은 습격을 다 막아야(AreaStabilized) 안정화
            if (!SiegeManages(portals[i]) && Array.TrueForAll(p.killed, k => k)) CapturePortal(i);
            return;   // 한 번 죽은 적은 한 포탈에만 인정
        }
    }

    // 이 보스가 지키는, 진행 중인 포탈 (없으면 null). StoryDirector가 포탈 보스 등장 대사에 사용
    public PortalQuest ActivePortalFor(Enemy boss)
    {
        if (boss == null) return null;
        EnsurePortalProgress();
        for (int n = 0; n < portals.Length; n++)
        {
            int i = lastPortalIndex >= 0 ? (lastPortalIndex - n + portals.Length) % portals.Length : n;   // 최근에 들어간 구역 우선
            PortalQuest portal = portals[i];
            if (portal?.bosses == null || !portalProgress[i].started || portalProgress[i].captured) continue;
            foreach (Enemy b in portal.bosses)
                if (IsSameEnemy(boss, b)) return portal;
        }
        return null;
    }

    public static bool IsSameEnemy(Enemy killed, Enemy prefab)
    {
        if (killed == null || prefab == null) return false;
        if (killed == prefab || killed.QuestSourcePrefab == prefab.gameObject) return true;
        return !string.IsNullOrWhiteSpace(prefab.DisplayName) && killed.DisplayName == prefab.DisplayName;
    }

    private static string BossName(Enemy boss) =>
        boss == null ? "보스" : string.IsNullOrWhiteSpace(boss.DisplayName) ? boss.name : boss.DisplayName;

    // LateUpdate에서 호출: 진행 중 / 방금 안정화한 포탈을 긴급 퀘스트 칸에 표시
    private void UpdateUrgentQuest()
    {
        EnsurePortalProgress();
        var body = new StringBuilder();
        bool anyActive = false;

        for (int i = 0; i < portals.Length; i++)
        {
            PortalQuest portal = portals[i];
            PortalProgress p = portalProgress[i];
            if (portal == null || !p.started) continue;
            bool active = !p.captured;
            if (!active && Time.unscaledTime >= p.doneUntil) continue;
            anyActive |= active;

            if (body.Length > 0) body.Append("\n\n");
            if (!active)
            {
                body.Append($"{portal.zoneName} 포탈 안정화 완료  ({p.order}/{StabilizeTotal})");
                string sealedEffect = StabilizeEffect(p.order);
                if (sealedEffect != null) body.Append($"\n<color=#7fdcff>마왕 약화: {sealedEffect}!</color>");
                string reward = PortalRewardText(portal);
                if (reward != null) body.Append($"\n<color=#ffd166>+ {reward}</color>");
                continue;
            }

            body.Append($"{portal.zoneName} 포탈 안정화");
            Enemy[] bosses = portal.bosses ?? Array.Empty<Enemy>();
            bool siege = SiegeManages(portal);
            if (siege)
            {
                // 1단계: 포탈 파괴 → 2단계: 습격(중간보스 포함)을 모두 막기
                body.Append($"\n1. 포탈 파괴  {(p.portalBroken ? 1 : 0)}/1");
                for (int b = 0; b < bosses.Length; b++)
                {
                    bool dead = b < p.killed.Length && p.killed[b];
                    body.Append($"\n2. {BossName(bosses[b])} 처치  {(dead ? 1 : 0)}/1");
                }
                if (p.portalBroken && Siege.ActiveZone == portal.zoneName)
                    body.Append($"\n2. 습격 막기  남은 적 {Siege.RemainingAttackers}");
                else if (!p.portalBroken)
                    body.Append("\n2. 포탈을 부수면 습격이 시작됩니다");
                if (Siege.ActiveZone == portal.zoneName)
                    body.Append($"\n<color=#ff9a6a>안정화 전까지 {portal.zoneName} 밖으로 나갈 수 없음</color>");
            }
            else
            {
                if (bosses.Length == 0) body.Append("\n포탈을 지키는 적을 물리치세요");
                for (int b = 0; b < bosses.Length; b++)
                {
                    bool dead = b < p.killed.Length && p.killed[b];
                    body.Append($"\n{BossName(bosses[b])} 처치  {(dead ? 1 : 0)}/1");
                }
            }
            // 이번에 안정화하면 생길 마왕 약화 (몇 개째인지로 정해짐)
            int nextOrder = StabilizedCount + 1;
            string nextEffect = StabilizeEffect(nextOrder);
            if (nextEffect != null) body.Append($"\n<color=#7fdcff>안정화 보상: 마왕 {nextEffect} ({nextOrder}/{StabilizeTotal})</color>");
            string rewardLine = PortalRewardText(portal);
            if (rewardLine != null) body.Append($"\n<color=#ffd166>보상: {rewardLine}</color>");
        }

        string title = body.Length == 0 ? null : anyActive ? "긴급 퀘스트" : "긴급 퀘스트 완료!";

        // 진행 중인 포탈이 없을 때: 마왕 등장 준비 중이거나 마왕전이면 '마왕 약화 현황'을 보여 줌
        if (title == null && FinalBossInfoNeeded())
        {
            title = "최종 결전";
            AppendDemonKingStatus(body);
        }

        string key = title == null ? null : title + "\n" + body;
        if (key == urgentShown) return;
        urgentShown = key;
        tracker.ShowUrgent(title, title == null ? null : body.ToString());
    }

    // ───── 마왕 약화 안내 ─────
    private bool FinalBossInfoNeeded()
    {
        if (StabilizeEffects.Count == 0) return false;
        SurvivalTimeManager time = SurvivalTimeManager.Instance;
        if (time != null && time.IsFinalBossPreparing) return true;
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        return waveSystem != null && waveSystem.FinalBossSpawned && !waveSystem.IsCleared && !waveSystem.IsGameOver;
    }

    //   마왕 약화 2/3
    //   ● 중간보스 소환 봉인
    //   ● 흡혈 봉인
    //   ○ 방어막 제거 안 됨
    private void AppendDemonKingStatus(StringBuilder body)
    {
        int done = StabilizedCount;
        body.Append($"마왕 약화  {done}/{StabilizeTotal}");
        for (int i = 0; i < StabilizeEffects.Count; i++)
        {
            bool on = i < done;
            body.Append(on
                ? $"\n<color=#7dfc8a>● {StabilizeEffects[i]}</color>"
                : $"\n<color=#ff8a8a>○ {StabilizeEffects[i]} 안 됨</color>");
        }
        if (done < StabilizeTotal) body.Append("\n<color=#cccccc>안정화하지 못한 포탈만큼 마왕이 강합니다</color>");
    }

    // 퀘스트창 맨 위에 항상 보이는 시간 제한 줄: "마왕 출현까지 12:34 · 포탈 1/3"
    // 튜토리얼 중이거나 시간이 흐르기 전, 마왕 준비·등장 뒤에는 비움 (그때는 최종 결전 칸이 대신 보여 줌)
    private string lastGoalLine = "";
    private string GoalLine()
    {
        SurvivalTimeManager time = SurvivalTimeManager.Instance;
        if (time == null || !time.HasStarted || HoldingWaves || time.IsFinished || time.IsFinalBossPreparing) return "";
        int s = Mathf.Max(0, Mathf.CeilToInt(time.TotalRemaining));
        string color = s <= 60 ? "#ff6a6a" : s <= 300 ? "#ffb35a" : "#ffe0b0";
        return $"<color={color}>마왕 출현까지 {s / 60}:{s % 60:00} · 포탈 {StabilizedCount}/{StabilizeTotal}</color>\n";
    }

    // 다음에 안정화하면 생길 마왕 약화 (진입 안내 등에서 사용). 다 했으면 null
    public string NextStabilizeEffect => StabilizeEffect(StabilizedCount + 1);

    private static string PortalRewardText(PortalQuest portal)
    {
        if (portal?.rewards == null) return null;
        var parts = new List<string>();
        foreach (QuestReward r in portal.rewards)
            if (r?.item != null && r.amount > 0) parts.Add(ItemLabel(r.item) + (r.item.itemType == ItemType.Tower ? "" : $" {r.amount}"));
        return parts.Count > 0 ? string.Join(", ", parts) : null;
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
        RecordPortalBossDefeat(enemy);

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
                return "M 지도에서 아이템 위치 확인";
            case QuestType.ObtainItem:
                return quest.item != null ? $"{quest.item.itemName} 얻기  0/1" : missingTarget;
            case QuestType.ReachZone:
                return !string.IsNullOrWhiteSpace(quest.zoneName) ? $"{quest.zoneName}에 도착" : missingTarget;
            default:
                return missingTarget;
        }
    }
}
