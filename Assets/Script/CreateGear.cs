using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MineItem
{
    public string itemName;         // 아이템 이름 (철 주괴, 구리 주괴 등)
    public GameObject itemPrefab;   // 해당 아이템 프리팹
    public Sprite itemSprite;       // UI 인벤토리에 띄울 스프라이트 이미지
    [Range(0, 100)] public float dropRate; // 확률 (가중치)
}

public class CreateGear : MonoBehaviour
{
    public MineItem[] mineItems; // 인스펙터에서 설정할 확률 아이템 목록

    [Header("UI Inventory Connection")]
    public Transform contentTransform; // Scroll View -> Viewport -> Content 오브젝트 연결

    // 게임 시작 시 인벤토리 슬롯들을 깨끗하게 초기화
    private void Start()
    {
        if (contentTransform != null)
        {
            foreach (Transform child in contentTransform)
            {
                Slot slot = child.GetComponent<Slot>();
                if (slot != null)
                {
                    slot.ClearSlot();
                }
            }
        }
    }

    public void Spawn()
    {
        if (mineItems == null || mineItems.Length == 0)
        {
            Debug.LogWarning("채굴할 아이템 목록이 비어있습니다!");
            return;
        }

        // 1. 모든 아이템의 확률(가중치) 총합 구하기
        float totalRate = 0f;
        foreach (var item in mineItems)
        {
            totalRate += item.dropRate;
        }

        // 2. 랜덤 값 추출
        float randomValue = Random.Range(0f, totalRate);
        float currentSum = 0f;

        MineItem selectedItem = null;

        // 3. 확률에 따라 당첨된 아이템 선택
        foreach (var item in mineItems)
        {
            currentSum += item.dropRate;
            if (randomValue <= currentSum)
            {
                selectedItem = item;
                break;
            }
        }

        // 4. 선택된 아이템을 인벤토리에 추가
        if (selectedItem != null)
        {
            AddInventoryItem(selectedItem.itemName, selectedItem.itemSprite);
        }
    }

    private void AddInventoryItem(string itemName, Sprite itemSprite)
    {
        if (contentTransform == null)
        {
            Debug.LogError("CreateGear에 Content Transform이 연결되지 않았습니다!");
            return;
        }

        // 1단계: 동일한 아이템이 있다면 개수(스택) 증가
        foreach (Transform child in contentTransform)
        {
            Slot slot = child.GetComponent<Slot>();
            if (slot != null && slot.iconImage != null && slot.iconImage.gameObject.activeSelf && slot.itemName == itemName)
            {
                int newCount = slot.itemCount + 1;
                slot.UpdateSlot(itemName, itemSprite, newCount);
                return;
            }
        }

        // 2단계: 비어있는 첫 번째 슬롯을 찾아 채움
        foreach (Transform child in contentTransform)
        {
            Slot slot = child.GetComponent<Slot>();
            if (slot != null && slot.iconImage != null && !slot.iconImage.gameObject.activeSelf)
            {
                slot.UpdateSlot(itemName, itemSprite, 1);
                return;
            }
        }

        Debug.LogWarning("인벤토리가 가득 찼습니다!");
    }
}