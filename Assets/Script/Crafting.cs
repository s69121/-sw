using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Recipe
{
    public string part1;
    public string part2;
    public string part3;
    public string resultName;   // 인벤토리에 들어갈 아이템 이름 (예: "철판", "철나사")
    public Sprite resultSprite; // 인벤토리에 보여줄 아이콘 이미지
    public bool isTower;
    public GameObject resultPrefab;
}

public class Crafting : MonoBehaviour
{
    [Header("제작대 슬롯 (WorkSlot)")]
    public WorkSlot slot1;
    public WorkSlot slot2;
    public WorkSlot slot3;

    public Recipe[] recipes;
    public Transform spawnPoint;
    public Transform[] towerPoint;
    public int invenCount = 0;

    // 인벤토리 슬롯을 클릭했을 때 호출되는 함수
    public void TryPlaceToCraftSlot(Slot clickedSlot)
    {
        if (clickedSlot == null || string.IsNullOrEmpty(clickedSlot.itemName)) return;

        WorkSlot targetWorkSlot = null;

        if (slot1 != null && string.IsNullOrEmpty(slot1.itemName)) targetWorkSlot = slot1;
        else if (slot2 != null && string.IsNullOrEmpty(slot2.itemName)) targetWorkSlot = slot2;
        else if (slot3 != null && string.IsNullOrEmpty(slot3.itemName)) targetWorkSlot = slot3;

        if (targetWorkSlot != null)
        {
            targetWorkSlot.AssignItem(clickedSlot.itemName, clickedSlot.itemSprite);
            clickedSlot.UseItem(1);
        }
        else
        {
            Debug.LogWarning("제작대 슬롯이 가득 찼습니다!");
        }
    }

    // 제작 버튼 OnClick()에 연결되는 함수
    public void OnCraftButtonClicked()
    {
        List<string> currentIngredients = new List<string>();
        if (slot1 != null && !string.IsNullOrEmpty(slot1.itemName)) currentIngredients.Add(slot1.itemName);
        if (slot2 != null && !string.IsNullOrEmpty(slot2.itemName)) currentIngredients.Add(slot2.itemName);
        if (slot3 != null && !string.IsNullOrEmpty(slot3.itemName)) currentIngredients.Add(slot3.itemName);

        if (currentIngredients.Count == 0)
        {
            Debug.Log("재료가 부족합니다!");
            return;
        }

        bool crafted = false;

        foreach (var recipe in recipes)
        {
            List<string> recipeParts = new List<string>();
            if (!string.IsNullOrEmpty(recipe.part1)) recipeParts.Add(recipe.part1);
            if (!string.IsNullOrEmpty(recipe.part2)) recipeParts.Add(recipe.part2);
            if (!string.IsNullOrEmpty(recipe.part3)) recipeParts.Add(recipe.part3);

            if (currentIngredients.Count != recipeParts.Count) continue;

            if (MatchIngredients(currentIngredients, recipeParts))
            {
                // 1. 제작대 재료 슬롯 비우기
                if (slot1 != null) slot1.ClearSlot();
                if (slot2 != null) slot2.ClearSlot();
                if (slot3 != null) slot3.ClearSlot();

                // 2. 결과물을 플레이어 인벤토리에 확실하게 지급
                bool addedToInventory = false;
                Slot[] allInventorySlots = Object.FindObjectsByType<Slot>(FindObjectsInactive.Exclude);

                // 먼저 같은 이름의 아이템이 있는지 검사해서 갯수 추가
                foreach (Slot invSlot in allInventorySlots)
                {
                    if (invSlot != null && !string.IsNullOrEmpty(invSlot.itemName) && invSlot.itemName == recipe.resultName)
                    {
                        invSlot.AddCount(1);
                        addedToInventory = true;
                        Debug.Log($"기존 인벤토리 슬롯에 {recipe.resultName} 갯수 추가 완료");
                        break;
                    }
                }

                // 없다면 비어 있는 첫 번째 슬롯을 찾아 새로 채우기
                if (!addedToInventory)
                {
                    foreach (Slot invSlot in allInventorySlots)
                    {
                        if (invSlot != null && string.IsNullOrEmpty(invSlot.itemName))
                        {
                            invSlot.SetItem(recipe.resultName, recipe.resultSprite, 1);
                            addedToInventory = true;
                            Debug.Log($"비어있는 인벤토리 슬롯에 {recipe.resultName} 새로 생성 완료");
                            break;
                        }
                    }
                }

                if (!addedToInventory)
                {
                    Debug.LogWarning("인벤토리가 가득 차서 결과물을 넣을 수 없습니다!");
                }

                // 3. (필요시) 프리팹 소환
                if (recipe.resultPrefab != null)
                {
                    if (recipe.isTower)
                    {
                        if (invenCount < towerPoint.Length)
                        {
                            Instantiate(recipe.resultPrefab, towerPoint[invenCount].position, Quaternion.identity);
                            invenCount++;
                        }
                    }
                    else
                    {
                        Instantiate(recipe.resultPrefab, spawnPoint.position, Quaternion.identity);
                    }
                }

                crafted = true;
                break;
            }
        }

        if (!crafted)
        {
            Debug.Log("일치하는 조합법이 없습니다!");
        }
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