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
                // 타워: 타워 위치에 프리팹 소환
                if (recipe.resultPrefab != null && invenCount < towerPoint.Length)
                {
                    Instantiate(recipe.resultPrefab, towerPoint[invenCount].position, Quaternion.identity);
                    invenCount++;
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
