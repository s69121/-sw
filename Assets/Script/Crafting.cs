using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Recipe
{
    public string part1; // 조합 재료 아이템 이름 (예: "철 주괴")
    public string part2;
    public string part3;
    public GameObject resultPrefab;
    public bool isTower;
}

public class Crafting : MonoBehaviour
{
    [Header("제작대 슬롯 (Plate 하위 Slot1, 2, 3)")]
    public Slot slot1;
    public Slot slot2;
    public Slot slot3;

    public Recipe[] recipes;
    public Transform spawnPoint;
    public Transform[] towerPoint;
    public int invenCount = 0;

    // '제작' 버튼을 눌렀을 때 실행되는 조합 함수
    public void Craft()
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
                if (recipe.isTower)
                {
                    if (invenCount < towerPoint.Length)
                    {
                        Instantiate(recipe.resultPrefab, towerPoint[invenCount].position, Quaternion.identity);
                        invenCount++;
                    }
                    else
                    {
                        Debug.LogWarning("더 이상 타워를 설치할 공간이 없습니다!");
                        return;
                    }
                }
                else
                {
                    Instantiate(recipe.resultPrefab, spawnPoint.position, Quaternion.identity);
                }

                // 제작 성공 시 제작대 슬롯 비우기
                if (slot1 != null) slot1.ClearSlot();
                if (slot2 != null) slot2.ClearSlot();
                if (slot3 != null) slot3.ClearSlot();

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

    // 인벤토리 슬롯을 클릭했을 때 제작대 슬롯으로 아이템을 옮겨주는 함수
    public void TryPlaceToCraftSlot(Slot clickedSlot)
    {
        if (slot1 != null && string.IsNullOrEmpty(slot1.itemName))
        {
            slot1.SetItem(clickedSlot.itemName, clickedSlot.itemSprite, 1);
            return;
        }

        if (slot2 != null && string.IsNullOrEmpty(slot2.itemName))
        {
            slot2.SetItem(clickedSlot.itemName, clickedSlot.itemSprite, 1);
            return;
        }

        if (slot3 != null && string.IsNullOrEmpty(slot3.itemName))
        {
            slot3.SetItem(clickedSlot.itemName, clickedSlot.itemSprite, 1);
            return;
        }

        Debug.LogWarning("제작대 슬롯이 가득 찼습니다!");
    }
}