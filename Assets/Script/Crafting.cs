using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Recipe
{
    public string part1;
    public string part2;
    public string part3;
    public GameObject resultPrefab;
    public bool isTower;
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

    // ★ 인벤토리 슬롯(Slot)을 클릭했을 때 호출되는 핵심 연결 함수!
    public void TryPlaceToCraftSlot(Slot clickedSlot)
    {
        if (string.IsNullOrEmpty(clickedSlot.itemName)) return;

        WorkSlot targetWorkSlot = null;

        // 비어있는 제작대 슬롯(WorkSlot) 찾기
        if (slot1 != null && string.IsNullOrEmpty(slot1.itemName)) targetWorkSlot = slot1;
        else if (slot2 != null && string.IsNullOrEmpty(slot2.itemName)) targetWorkSlot = slot2;
        else if (slot3 != null && string.IsNullOrEmpty(slot3.itemName)) targetWorkSlot = slot3;

        if (targetWorkSlot != null)
        {
            // 1. 제작대 슬롯(WorkSlot)에 아이템 이름과 이미지 전달해서 띄우기
            targetWorkSlot.AssignItem(clickedSlot.itemName, clickedSlot.itemSprite);

            // 2. 인벤토리 슬롯 개수를 1개 줄이기 (0개가 되면 슬롯이 알아서 비워짐)
            clickedSlot.UseItem(1);
        }
        else
        {
            Debug.LogWarning("제작대 슬롯이 가득 찼습니다!");
        }
    }

    // 유니티 버튼의 OnClick()에 연결되어 있는 '제작' 실행 함수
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
}