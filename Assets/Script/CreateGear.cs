using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public enum MineType { Normal, Special }

[Serializable]
public class MineItem
{
    public string itemName;         // 아이템 이름 (철 주괴, 화염 마나타이트 등)
    public GameObject itemPrefab;   // 해당 아이템 프리팹
    public Sprite itemSprite;       // UI 인벤토리에 띄울 스프라이트 이미지
    [Range(0, 100)] public float dropRate; // 확률 (가중치)
    [Tooltip("체크하면 희귀 재료: 확률 업그레이드 레벨마다 등장 가중치가 증가")]
    public bool isRare;
}

// 광산 1개 (일반 광산 = Mine 버튼, 특수 광산 = specialmine 버튼)
public class CreateGear : MonoBehaviour
{
    [Header("광산 종류")]
    public MineType mineType = MineType.Normal;
    public string mineDisplayName = "광산";

    public MineItem[] mineItems; // 인스펙터에서 설정할 확률 아이템 목록

    [Header("UI Inventory Connection")]
    public Transform contentTransform; // Scroll View -> Viewport -> Content 오브젝트 연결

    [Header("골드 해금 (특수 광산용)")]
    public bool requiresUnlock = false;
    public int unlockCost = 100;
    [SerializeField] private bool isUnlocked = false;

    [Header("확률 업그레이드 (희귀 재료 확률 증가)")]
    public int chanceLevel = 0;
    public int chanceMaxLevel = 10;
    public int chanceBaseCost = 50;
    public int chanceCostPerLevel = 50;
    [Tooltip("레벨당 희귀 재료 가중치 증가율 (0.25 = 레벨당 +25%)")]
    public float rareBonusPerLevel = 0.25f;

    [Header("수량 업그레이드 (1회 채굴 개수 증가)")]
    public int quantityLevel = 0;
    public int quantityMaxLevel = 10;
    public int quantityBaseCost = 80;
    public int quantityCostPerLevel = 80;
    public int baseMineAmount = 1;

    [Header("버튼 (비워두면 자동 연결/생성)")]
    [Tooltip("비워두면 OnClick에 이 컴포넌트가 연결된 버튼을 자동으로 찾음")]
    public Button mineButton;
    public bool autoAddTooltip = true;
    [Tooltip("업그레이드 버튼 2개를 광산 버튼 위에 자동 생성 (직접 만든 버튼을 쓰면 끄고 OnClick에 UpgradeChance / UpgradeQuantity 연결)")]
    public bool autoCreateUpgradeButtons = true;

    public event Action OnMineStateChanged;

    private Button chanceButton, quantityButton;
    private Text chanceLabel, quantityLabel;

    public bool IsUnlocked => !requiresUnlock || isUnlocked;
    public int MineAmount => baseMineAmount + quantityLevel;
    public int ChanceUpgradeCost => chanceBaseCost + chanceCostPerLevel * chanceLevel;
    public int QuantityUpgradeCost => quantityBaseCost + quantityCostPerLevel * quantityLevel;

    // 게임 시작 시 인벤토리 슬롯들을 깨끗하게 초기화
    private void Start()
    {
        if (contentTransform != null)
        {
            foreach (Slot slot in contentTransform.GetComponentsInChildren<Slot>(true))
            {
                slot.ClearSlot();
            }
        }

        SetupButtons();
        WarnIfChanceUpgradeHasNoEffect();
        RefreshUI();
    }

    // 인스펙터에서 플레이 중 레벨/확률 값을 바꿔도 UI·툴팁이 즉시 갱신되도록
    private void OnValidate()
    {
        if (Application.isPlaying && isActiveAndEnabled) RefreshUI();
    }

    // 확률(%)은 전체 가중치 대비 비율이므로, 희귀 재료가 하나도 없거나 전부 희귀면
    // 업그레이드해도 모든 가중치가 같은 비율로 변해 확률이 그대로 유지됨
    private void WarnIfChanceUpgradeHasNoEffect()
    {
        if (mineItems == null || mineItems.Length == 0 || chanceMaxLevel <= 0) return;
        int rare = 0, normal = 0;
        foreach (var item in mineItems)
        {
            if (item.dropRate <= 0f) continue;
            if (item.isRare) rare++; else normal++;
        }
        if (rare == 0 || normal == 0)
            Debug.LogWarning($"[{mineDisplayName}] 확률 업그레이드가 표시 확률을 바꾸지 못합니다: " +
                             (rare == 0 ? "isRare 재료가 없습니다." : "모든 재료가 isRare입니다.") +
                             " 일부 재료만 isRare로 체크하세요.", this);
    }

    // ===== 채굴 버튼 OnClick =====
    public void Spawn()
    {
        // 잠긴 광산은 첫 클릭 시 골드로 해금 시도
        if (!IsUnlocked)
        {
            TryUnlock();
            return;
        }

        if (mineItems == null || mineItems.Length == 0)
        {
            Debug.LogWarning("채굴할 아이템 목록이 비어있습니다!");
            return;
        }

        // 수량 레벨만큼 여러 번 뽑아서 아이템별로 합산
        Dictionary<MineItem, int> results = new Dictionary<MineItem, int>();
        for (int i = 0; i < MineAmount; i++)
        {
            MineItem picked = RollItem();
            if (picked == null) continue;
            results.TryGetValue(picked, out int c);
            results[picked] = c + 1;
        }

        // 인벤토리에 스택해서 추가
        foreach (var pair in results)
        {
            if (!InventoryHelper.AddItem(contentTransform, pair.Key.itemName, pair.Key.itemSprite, pair.Value))
            {
                Debug.LogWarning($"인벤토리가 가득 차서 [{pair.Key.itemName}] x{pair.Value} 을(를) 넣지 못했습니다!");
            }
        }
    }

    // ===== 해금 / 업그레이드 (버튼 OnClick에 연결 가능) =====
    public bool TryUnlock()
    {
        if (IsUnlocked) return true;
        if (!GoldManager.Instance.UseGold(unlockCost)) return false;

        isUnlocked = true;
        Debug.Log($"[{mineDisplayName}] 해금 완료! (-{unlockCost}G)");
        RefreshUI();
        return true;
    }

    public void UpgradeChance()
    {
        if (!CanUpgrade(chanceLevel, chanceMaxLevel)) return;
        if (!GoldManager.Instance.UseGold(ChanceUpgradeCost)) return;
        chanceLevel++;
        Debug.Log($"[{mineDisplayName}] 확률 업그레이드 Lv.{chanceLevel}");
        RefreshUI();
    }

    public void UpgradeQuantity()
    {
        if (!CanUpgrade(quantityLevel, quantityMaxLevel)) return;
        if (!GoldManager.Instance.UseGold(QuantityUpgradeCost)) return;
        quantityLevel++;
        Debug.Log($"[{mineDisplayName}] 수량 업그레이드 Lv.{quantityLevel} (1회 {MineAmount}개)");
        RefreshUI();
    }

    private bool CanUpgrade(int level, int maxLevel)
    {
        if (!IsUnlocked)
        {
            Debug.Log($"[{mineDisplayName}] 먼저 광산을 해금하세요! ({unlockCost}G)");
            return false;
        }
        if (level >= maxLevel)
        {
            Debug.Log($"[{mineDisplayName}] 이미 최대 레벨입니다.");
            return false;
        }
        return true;
    }

    // ===== 확률 계산 =====
    private float GetWeight(MineItem item)
    {
        float w = Mathf.Max(0f, item.dropRate);
        if (item.isRare) w *= 1f + chanceLevel * rareBonusPerLevel;
        return w;
    }

    private MineItem RollItem()
    {
        float total = 0f;

        foreach (MineItem item in mineItems)
        {
            if (item.dropRate <= 0f) continue;

            total += GetWeight(item);
        }

        if (total <= 0f) return null;

        float r = UnityEngine.Random.Range(0f, total);
        float sum = 0f;

        foreach (MineItem item in mineItems)
        {
            if (item.dropRate <= 0f) continue;

            sum += GetWeight(item);

            if (r < sum)
                return item;
        }

        return null;
    }

    // 현재 레벨 기준 재료별 등장 확률(%)
    public float GetProbability(MineItem item)
    {
        float total = 0f;
        foreach (var i in mineItems) total += GetWeight(i);
        return total > 0f ? GetWeight(item) / total * 100f : 0f;
    }

    public string GetTooltipText()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"<b>{mineDisplayName}</b>");

        if (!IsUnlocked)
            sb.AppendLine($"<color=#ff8080>잠김 - 클릭하면 {unlockCost}G로 해금</color>");

        sb.AppendLine($"확률 Lv.{chanceLevel}/{chanceMaxLevel}   수량 Lv.{quantityLevel}/{quantityMaxLevel}");
        sb.AppendLine($"1회 채굴: {MineAmount}개");
        sb.AppendLine("──────────");

        if (mineItems != null)
        {
            foreach (var item in mineItems)
            {
                string rare = item.isRare ? " <color=#ffd700>★</color>" : "";
                sb.AppendLine($"{item.itemName}{rare} : {GetProbability(item):0.0}%");
            }
        }
        return sb.ToString().TrimEnd();
    }

    // ===== 버튼 / UI =====
    private void SetupButtons()
    {
        if (mineButton == null) mineButton = FindMyButton();
        if (mineButton == null) return;

        if (autoAddTooltip) AttachTooltip(mineButton);

        if (autoCreateUpgradeButtons)
        {
            RectTransform mineRt = (RectTransform)mineButton.transform;
            Vector2 size = new Vector2(Mathf.Max(mineRt.rect.width, 48f) + 8f, 28f);

            chanceButton = CreateUpgradeButton("ChanceUpgrade", mineRt, size, 0, out chanceLabel);
            chanceButton.onClick.AddListener(UpgradeChance);

            quantityButton = CreateUpgradeButton("QuantityUpgrade", mineRt, size, 1, out quantityLabel);
            quantityButton.onClick.AddListener(UpgradeQuantity);

            // 업그레이드 버튼으로 마우스를 옮기면 채굴 버튼의 툴팁이 꺼지므로, 업그레이드 버튼에도 툴팁을 달아
            // 클릭 직후 OnMineStateChanged로 확률이 바로 갱신되는 것을 볼 수 있게 함
            if (autoAddTooltip)
            {
                AttachTooltip(chanceButton);
                AttachTooltip(quantityButton);
            }
        }
    }

    private void AttachTooltip(Button b)
    {
        MineTooltip tt = b.GetComponent<MineTooltip>();
        if (tt == null) tt = b.gameObject.AddComponent<MineTooltip>();
        tt.mine = this;
    }

    // 광산 버튼 위쪽으로 차례대로 쌓아서 생성
    private Button CreateUpgradeButton(string name, RectTransform mineRt, Vector2 size, int index, out Text label)
    {
        Button b = UIFactory.CreateButton(mineRt.parent, $"{name}_{mineDisplayName}", size, out label);
        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = mineRt.anchorMin;
        rt.anchorMax = mineRt.anchorMax;
        rt.pivot = new Vector2(0.5f, 0f);
        float top = mineRt.anchoredPosition.y + mineRt.rect.height * (1f - mineRt.pivot.y);
        rt.anchoredPosition = new Vector2(mineRt.anchoredPosition.x, top + 4f + index * (size.y + 3f));
        return b;
    }

    // OnClick 이벤트에 이 CreateGear가 연결된 버튼 찾기
    private Button FindMyButton()
    {
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
            {
                if (b.onClick.GetPersistentTarget(i) == this) return b;
            }
        }
        return null;
    }

    private void RefreshUI()
    {
        if (mineButton != null && mineButton.image != null)
            mineButton.image.color = IsUnlocked ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);

        UpdateUpgradeButton(chanceButton, chanceLabel, "확률", chanceLevel, chanceMaxLevel, ChanceUpgradeCost);
        UpdateUpgradeButton(quantityButton, quantityLabel, "수량", quantityLevel, quantityMaxLevel, QuantityUpgradeCost);

        OnMineStateChanged?.Invoke();
    }

    private void UpdateUpgradeButton(Button b, Text label, string title, int level, int maxLevel, int cost)
    {
        if (b == null) return;
        b.gameObject.SetActive(IsUnlocked); // 해금 전에는 숨김
        b.interactable = level < maxLevel;
        if (label != null)
            label.text = level < maxLevel ? $"{title} Lv{level}\n{cost}G" : $"{title} MAX";
    }

    // 인스펙터 컴포넌트 우클릭(점 3개) 메뉴 → 마나타이트 5종 기본값 채우기 (스프라이트는 직접 연결)
    [ContextMenu("마나타이트 5종 기본값으로 채우기")]
    private void FillManatiteDefaults()
    {
        mineType = MineType.Special;
        mineDisplayName = "마나타이트 광산";
        requiresUnlock = true;
        mineItems = new MineItem[]
        {
            new MineItem { itemName = "화염 마나타이트", dropRate = 30f, isRare = false },
            new MineItem { itemName = "얼음 마나타이트", dropRate = 30f, isRare = false },
            new MineItem { itemName = "전기 마나타이트", dropRate = 25f, isRare = false },
            new MineItem { itemName = "어둠 마나타이트", dropRate = 10f, isRare = true },
            new MineItem { itemName = "빛 마나타이트",   dropRate = 5f,  isRare = true },
        };
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log("마나타이트 5종 기본값을 채웠습니다. 각 항목의 itemSprite를 연결하세요.");
    }
}
