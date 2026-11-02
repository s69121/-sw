using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Recipe
{
    public string part1;
    public string part2;
    public string part3;
    public string resultName;   // 인벤토리에 들어갈 아이템 이름 (예: "철판")
    public Sprite resultSprite; // 인벤토리/결과칸에 보여줄 아이콘 이미지
    public bool isTower;
    public GameObject resultPrefab;
}

public class Crafting : MonoBehaviour
{
    [Header("제작대 슬롯 (WorkSlot)")]
    public WorkSlot slot1;
    public WorkSlot slot2;
    public WorkSlot slot3;

    [Header("결과 표시 (Plate/Result)")]
    public SpriteRenderer resultRenderer; // 비워두면 "Result" 오브젝트를 자동으로 찾음

    [Header("인벤토리 부모 오브젝트 (Scroll View/Viewport/Content)")]
    public Transform inventoryParent; // 비워두면 "Content" 오브젝트를 자동으로 찾음

    public Recipe[] recipes;
    public Transform spawnPoint;
    public Transform[] towerPoint;
    public int invenCount = 0;

    [Header("레시피 북 (씬에 RecipeBook이 없으면 자동 생성)")]
    public bool autoCreateRecipeBook = true;

    [Header("타워 인벤토리 (비워두면 씬에서 InvenSlot을 자동으로 찾음)")]
    public InvenSlot towerInventory;

    private void Awake()
    {
        if (resultRenderer == null)
        {
            GameObject resultObj = GameObject.Find("Result");
            if (resultObj != null) resultRenderer = resultObj.GetComponent<SpriteRenderer>();
        }

        if (inventoryParent == null)
        {
            CreateGear gear = FindFirstObjectByType<CreateGear>();
            if (gear != null && gear.contentTransform != null) inventoryParent = gear.contentTransform;
            else
            {
                GameObject content = GameObject.Find("Content");
                if (content != null) inventoryParent = content.transform;
            }
        }

        ClearResult();
    }

    private void Start()
    {
        RecipeBook.EnsureExists();
    }

    // 인벤토리 슬롯을 클릭했을 때 호출되는 함수 (slot1 → slot2 → slot3 순서로 채움)
    public bool TryPlaceToCraftSlot(Slot clickedSlot)
    {
        if (clickedSlot == null || string.IsNullOrEmpty(clickedSlot.itemName)) return false;

        WorkSlot targetWorkSlot = null;

        if (slot1 != null && string.IsNullOrEmpty(slot1.itemName)) targetWorkSlot = slot1;
        else if (slot2 != null && string.IsNullOrEmpty(slot2.itemName)) targetWorkSlot = slot2;
        else if (slot3 != null && string.IsNullOrEmpty(slot3.itemName)) targetWorkSlot = slot3;

        if (targetWorkSlot == null)
        {
            Debug.LogWarning("제작대 슬롯이 가득 찼습니다!");
            return false;
        }

        targetWorkSlot.AssignItem(clickedSlot.itemName, clickedSlot.itemSprite);
        clickedSlot.UseItem(1);
        ClearResult(); // 새 재료를 올리면 이전 결과 표시는 지움
        return true;
    }

    // 제작대 슬롯(WorkSlot)을 클릭했을 때 호출: 올라간 아이템을 인벤토리로 되돌림
    public bool ReturnFromCraftSlot(WorkSlot workSlot)
    {
        if (workSlot == null || string.IsNullOrEmpty(workSlot.itemName)) return false;

        if (!AddToInventory(workSlot.itemName, workSlot.itemSprite))
        {
            Debug.LogWarning("인벤토리가 가득 차서 아이템을 되돌릴 수 없습니다!");
            return false;
        }

        workSlot.ClearSlot();
        ClearResult();
        return true;
    }

    private InvenSlot GetTowerInventory()
    {
        if (towerInventory == null) towerInventory = FindFirstObjectByType<InvenSlot>();
        if (towerInventory == null)
        {
            // InvenSlot을 안 붙였으면 inventoryslotmanger 오브젝트에 자동으로 붙임
            GameObject manager = GameObject.Find("inventoryslotmanger");
            if (manager != null) towerInventory = manager.AddComponent<InvenSlot>();
        }
        return towerInventory;
    }

    // ===== 레시피 북 =====

    // 레시피의 재료 이름 목록 (빈 칸 제외)
    public static List<string> GetRecipeParts(Recipe recipe)
    {
        List<string> parts = new List<string>();
        if (recipe == null) return parts;
        if (!string.IsNullOrEmpty(recipe.part1)) parts.Add(recipe.part1.Trim());
        if (!string.IsNullOrEmpty(recipe.part2)) parts.Add(recipe.part2.Trim());
        if (!string.IsNullOrEmpty(recipe.part3)) parts.Add(recipe.part3.Trim());
        return parts;
    }

    private WorkSlot[] GetWorkSlots()
    {
        List<WorkSlot> list = new List<WorkSlot>();
        if (slot1 != null) list.Add(slot1);
        if (slot2 != null) list.Add(slot2);
        if (slot3 != null) list.Add(slot3);
        return list.ToArray();
    }

    private Slot[] GetInventorySlots()
    {
        if (inventoryParent == null) return new Slot[0];
        return inventoryParent.GetComponentsInChildren<Slot>(true);
    }

    // 사용 가능한 재료 개수 = 인벤토리 + 지금 제작대에 올라가 있는 것 (제작대 것은 되돌린 뒤 다시 쓰므로)
    private Dictionary<string, int> CountAvailable()
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();
        foreach (Slot s in GetInventorySlots())
        {
            if (string.IsNullOrEmpty(s.itemName) || s.itemCount <= 0) continue;
            string key = s.itemName.Trim();
            counts.TryGetValue(key, out int c);
            counts[key] = c + s.itemCount;
        }
        foreach (WorkSlot ws in GetWorkSlots())
        {
            if (string.IsNullOrEmpty(ws.itemName)) continue;
            string key = ws.itemName.Trim();
            counts.TryGetValue(key, out int c);
            counts[key] = c + 1;
        }
        return counts;
    }

    // 부족한 재료 목록 (비어 있으면 채울 수 있음)
    private List<string> GetMissingParts(Recipe recipe)
    {
        List<string> missing = new List<string>();
        Dictionary<string, int> available = CountAvailable();
        foreach (string part in GetRecipeParts(recipe))
        {
            available.TryGetValue(part, out int c);
            if (c > 0) available[part] = c - 1;
            else missing.Add(part);
        }
        return missing;
    }

    public bool CanFillFromRecipe(Recipe recipe)
    {
        List<string> parts = GetRecipeParts(recipe);
        return parts.Count > 0 && parts.Count <= GetWorkSlots().Length && GetMissingParts(recipe).Count == 0;
    }

    // 레시피 북 항목 클릭: 인벤토리에서 재료를 차감해 제작대 슬롯(slot1 → slot2 → slot3)에 채움
    public bool TryFillFromRecipe(Recipe recipe)
    {
        List<string> parts = GetRecipeParts(recipe);
        WorkSlot[] workSlots = GetWorkSlots();

        if (parts.Count == 0)
        {
            Debug.LogWarning("레시피에 재료가 없습니다!");
            return false;
        }
        if (parts.Count > workSlots.Length)
        {
            Debug.LogWarning("제작대 슬롯이 부족합니다!");
            return false;
        }

        List<string> missing = GetMissingParts(recipe);
        if (missing.Count > 0)
        {
            Debug.LogWarning($"[{recipe.resultName}] 재료가 부족합니다: {string.Join(", ", missing)}");
            return false;
        }

        // 제작대에 이미 올라간 아이템은 먼저 인벤토리로 되돌림
        foreach (WorkSlot ws in workSlots)
        {
            if (string.IsNullOrEmpty(ws.itemName)) continue;
            if (!ReturnFromCraftSlot(ws))
            {
                Debug.LogWarning("제작대의 아이템을 인벤토리로 되돌릴 수 없어 레시피를 채우지 못했습니다!");
                return false;
            }
        }

        // 인벤토리에서 하나씩 차감해서 제작대에 배치
        Slot[] inventorySlots = GetInventorySlots();
        int slotIndex = 0;
        foreach (string part in parts)
        {
            Slot source = null;
            foreach (Slot s in inventorySlots)
            {
                if (!string.IsNullOrEmpty(s.itemName) && s.itemCount > 0 && s.itemName.Trim() == part)
                {
                    source = s;
                    break;
                }
            }
            if (source == null)
            {
                Debug.LogWarning($"인벤토리에서 [{part}]을(를) 찾지 못했습니다!");
                return false;
            }

            workSlots[slotIndex].AssignItem(source.itemName, source.itemSprite);
            source.UseItem(1);
            slotIndex++;
        }

        ClearResult();
        Debug.Log($"[{recipe.resultName}] 재료를 제작대에 올렸습니다. 제작 버튼을 누르세요.");
        return true;
    }

    // 제작 버튼 OnClick()에 연결되는 함수
    public void OnCraftButtonClicked()
    {
        List<string> currentIngredients = new List<string>();
        if (slot1 != null && !string.IsNullOrEmpty(slot1.itemName)) currentIngredients.Add(slot1.itemName.Trim());
        if (slot2 != null && !string.IsNullOrEmpty(slot2.itemName)) currentIngredients.Add(slot2.itemName.Trim());
        if (slot3 != null && !string.IsNullOrEmpty(slot3.itemName)) currentIngredients.Add(slot3.itemName.Trim());

        if (currentIngredients.Count == 0)
        {
            Debug.Log("재료가 부족합니다!");
            return;
        }

        foreach (var recipe in recipes)
        {
            List<string> recipeParts = new List<string>();
            if (!string.IsNullOrEmpty(recipe.part1)) recipeParts.Add(recipe.part1.Trim());
            if (!string.IsNullOrEmpty(recipe.part2)) recipeParts.Add(recipe.part2.Trim());
            if (!string.IsNullOrEmpty(recipe.part3)) recipeParts.Add(recipe.part3.Trim());

            if (currentIngredients.Count != recipeParts.Count) continue;
            if (!MatchIngredients(currentIngredients, recipeParts)) continue;

            if (recipe.isTower)
            {
                // 타워: 타워 인벤토리(InvenSlot)에 넣기 (가득 차면 재료를 소모하지 않음)
                InvenSlot towerInven = GetTowerInventory();
                if (towerInven == null)
                {
                    Debug.LogError("타워 인벤토리(InvenSlot)를 찾을 수 없습니다! inventoryslotmanger 오브젝트에 InvenSlot을 붙이세요.");
                    return;
                }
                if (!towerInven.AddTower(recipe.resultName, recipe.resultSprite, recipe.resultPrefab))
                {
                    Debug.LogWarning("타워 인벤토리가 가득 차서 타워를 넣을 수 없습니다!");
                    return;
                }
            }
            else
            {
                if (string.IsNullOrEmpty(recipe.resultName))
                {
                    Debug.LogError($"레시피({string.Join(", ", recipeParts)})의 resultName이 비어 있습니다! 인스펙터에서 결과 이름을 입력하세요.");
                    return;
                }

                // 인벤토리에 넣기 (실패하면 재료를 소모하지 않음)
                if (!AddToInventory(recipe.resultName, recipe.resultSprite))
                {
                    Debug.LogWarning("인벤토리가 가득 차서 결과물을 넣을 수 없습니다!");
                    return;
                }
            }

            // 제작대 재료 슬롯 비우기
            if (slot1 != null) slot1.ClearSlot();
            if (slot2 != null) slot2.ClearSlot();
            if (slot3 != null) slot3.ClearSlot();

            // 결과칸(Result)에 만들어진 아이템 표시
            ShowResult(recipe.resultSprite);
            Debug.Log($"[{recipe.resultName}] 제작 완료!");
            return;
        }

        Debug.Log("일치하는 조합법이 없습니다!");
        Debug.Log($"[Crafting] no recipe match. ingredients: [{string.Join(", ", currentIngredients)}], recipes: {(recipes == null ? 0 : recipes.Length)}");
    }

    // 인벤토리 격자(Content 하위 Slot)에 아이템 추가: 같은 아이템이 있으면 개수 +1, 없으면 첫 빈칸에 넣음
    public bool AddToInventory(string itemName, Sprite itemSprite)
    {
        if (inventoryParent == null)
        {
            Debug.LogError("Crafting의 inventoryParent(Content)가 연결되지 않았습니다!");
            return false;
        }

        // 하이어라키 순서대로(Slot1 (1), Slot1 (2), ...) 가져옴
        Slot[] slots = inventoryParent.GetComponentsInChildren<Slot>(true);

        foreach (Slot s in slots)
        {
            if (!string.IsNullOrEmpty(s.itemName) && s.itemName == itemName)
            {
                s.AddCount(1);
                return true;
            }
        }

        foreach (Slot s in slots)
        {
            if (string.IsNullOrEmpty(s.itemName))
            {
                s.SetItem(itemName, itemSprite, 1);
                return true;
            }
        }

        return false;
    }

    private void ShowResult(Sprite sprite)
    {
        if (resultRenderer == null) return;
        resultRenderer.sprite = sprite;
        resultRenderer.color = Color.white;
        resultRenderer.enabled = sprite != null;
    }

    private void ClearResult()
    {
        if (resultRenderer == null) return;
        resultRenderer.sprite = null;
        resultRenderer.enabled = false;
    }

    private bool MatchIngredients(List<string> current, List<string> required)
    {
        List<string> currentCopy = new List<string>(current);
        foreach (string req in required)
        {
            if (currentCopy.Contains(req))
            {
                currentCopy.Remove(req);
            }
            else
            {
                return false;
            }
        }
        return currentCopy.Count == 0;
    }
}
