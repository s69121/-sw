using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Recipe
{
    public string part1;
    public string part2;
    public string part3;
    public string resultName;   // 인벤토리에 들어갈 아이템 이름 (예: "철판")
    public Sprite resultSprite; // 인벤토리/레시피 북에 보여줄 아이콘 이미지
    public bool isTower;
    public int towerIndex;
    public GameObject resultPrefab;
    [Tooltip("isTower일 때 맵에 배치될 타워 프리팹")]
    public GameObject towerPrefab;
}

// 레시피 목록 관리 + 제작 (SlotManager 오브젝트에 붙임)
// 제작대 슬롯/결과칸 없이, 레시피 북에서 항목을 클릭하면 인벤토리 재료를 바로 소모해서 제작함.
public class Crafting : MonoBehaviour
{
    [Header("인벤토리 부모 오브젝트 (Scroll View/Viewport/Content)")]
    public Transform inventoryParent; // 비워두면 "Content" 오브젝트를 자동으로 찾음

    [Header("타워 인벤토리 (비워두면 RecipeBook이 인벤토리 아래에 자동 생성)")]
    public Transform towerInventoryParent;

    public Recipe[] recipes;
    public Transform spawnPoint;
    public Transform[] towerPoint;
    public int invenCount = 0;

    [Header("레시피 북 (씬에 RecipeBook이 없으면 자동 생성)")]
    public bool autoCreateRecipeBook = true;

    [Header("타워 인벤토리")]
    public Inventory[] towerInventory;
    public int invenNumb = 0;

    private void Awake()
    {
        if (inventoryParent == null)
        {
            GameObject content = GameObject.Find("Content");
            if (content != null) inventoryParent = content.transform;
        }
    }

    private void Start()
    {
        RecipeBook.EnsureExists();
    }

    // ===== 레시피 =====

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

    private Slot[] GetInventorySlots()
    {
        if (inventoryParent == null) return new Slot[0];
        return inventoryParent.GetComponentsInChildren<Slot>(true);
    }

    // 인벤토리에 있는 재료 개수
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
        return counts;
    }

    // 부족한 재료 목록
    public List<string> GetMissingParts(Recipe recipe)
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

    public bool CanCraft(Recipe recipe)
    {
        return GetRecipeParts(recipe).Count > 0 && GetMissingParts(recipe).Count == 0;
    }

    // 인벤토리 아이템 이름으로 타워 레시피 찾기 (타워가 아니면 null)
    public Recipe FindTowerRecipe(string itemName)
    {
        if (recipes == null || string.IsNullOrEmpty(itemName)) return null;
        string key = itemName.Trim();
        foreach (Recipe r in recipes)
        {
            if (r != null && r.isTower && !string.IsNullOrEmpty(r.resultName) && r.resultName.Trim() == key) return r;
        }
        return null;
    }

    // 레시피 북 항목 클릭: 인벤토리 재료를 소모해서 바로 제작
    public bool TryCraft(Recipe recipe)
    {
        List<string> parts = GetRecipeParts(recipe);
        if (parts.Count == 0)
        {
            Debug.LogWarning("레시피에 재료가 없습니다!");
            return false;
        }

        List<string> missing = GetMissingParts(recipe);
        if (missing.Count > 0)
        {
            Debug.LogWarning($"[{recipe.resultName}] 재료가 부족합니다: {string.Join(", ", missing)}");
            return false;
        }

        if (string.IsNullOrEmpty(recipe.resultName))
        {
            Debug.LogError($"레시피({string.Join(", ", parts)})의 resultName이 비어 있습니다! 인스펙터에서 결과 이름을 입력하세요.");
            return false;
        }

        // 재료 소모 (실패 시 되돌리기 위해 기록)
        List<(string name, Sprite sprite)> consumed = new List<(string, Sprite)>();
        foreach (string part in parts)
        {
            foreach (Slot s in GetInventorySlots())
            {
                if (!string.IsNullOrEmpty(s.itemName) && s.itemCount > 0 && s.itemName.Trim() == part)
                {
                    consumed.Add((s.itemName, s.itemSprite));
                    s.UseItem(1);
                    break;
                }
            }
        }

        // 타워는 타워 인벤토리에, 나머지는 일반 인벤토리에 넣음 (타워는 클릭하면 맵에 배치)
        bool toTowerInventory = recipe.isTower && towerInventoryParent != null;
        bool added = toTowerInventory
            ? InventoryHelper.AddItem(towerInventoryParent, recipe.resultName, recipe.resultSprite, 1)
            : AddToInventory(recipe.resultName, recipe.resultSprite);
        if (!added)
        {
            // 가득 차서 결과물을 못 넣으면 재료를 돌려줌
            foreach (var c in consumed) AddToInventory(c.name, c.sprite);
            Debug.LogWarning(toTowerInventory ? "타워 인벤토리가 가득 찼습니다!" : "인벤토리가 가득 차서 결과물을 넣을 수 없습니다!");
            return false;
        }

        Debug.Log($"[{recipe.resultName}] 제작 완료!");
        return true;
    }

    // 인벤토리 슬롯(Content 하위 Slot)에 아이템 추가: 같은 아이템이 있으면 개수 +1, 없으면 첫 빈칸에 넣음
    public bool AddToInventory(string itemName, Sprite itemSprite)
    {
        if (inventoryParent == null)
        {
            Debug.LogError("Crafting의 inventoryParent(Content)가 연결되지 않았습니다!");
            return false;
        }
        return InventoryHelper.AddItem(inventoryParent, itemName, itemSprite, 1);
    }

    public void selectTower()
    {
        invenNumb--;
    }
}
