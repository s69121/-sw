using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MineItem
{
    public string itemName;          // 아이템 이름 (철, 구리, 금 등)
    public GameObject itemPrefab; // 해당 아이템 프리팹 (스프라이트를 가져오기 위해 사용)
    public Sprite itemSprite;     // ★ UI 인벤토리에 띄울 광석 스프라이트 이미지
    [Range(0, 100)] public float dropRate; // 확률 (가중치)
}

public class CreateGear : MonoBehaviour
{
    public MineItem[] mineItems; // 인스펙터에서 설정할 확률 아이템 목록

    [Header("UI Inventory Connection")]
    public Transform contentTransform; // Scroll View -> Viewport -> Content 오브젝트 연결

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

        // 2. 0부터 총합 사이의 랜덤한 숫자 뽑기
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

        // 4. 선택된 아이템이 있다면 인벤토리(격자 칸)에 집어넣기
        if (selectedItem != null)
        {
            AddInventoryItem(selectedItem.itemName, selectedItem.itemSprite);
        }
    }

    // 인벤토리 슬롯에 아이템을 추가하거나 스택(개수 증가)시키는 함수
    private void AddInventoryItem(string itemName, Sprite itemSprite)
    {
        if (contentTransform == null)
        {
            Debug.LogError("CreateGear에 Content Transform이 연결되지 않았습니다!");
            return;
        }

        // 1단계: 이미 인벤토리에 동일한 아이템이 들어있는 슬롯이 있는지 검사 (스택 기능)
        foreach (Transform child in contentTransform)
        {
            Slot slot = child.GetComponent<Slot>();
            if (slot != null && slot.iconImage != null && slot.iconImage.gameObject.activeSelf && slot.itemName == itemName)
            {
                // 같은 아이템이 있다면 개수만 증가시키고 종료
                int newCount = slot.itemCount + 1;
                slot.UpdateSlot(itemName, itemSprite, newCount);
                Debug.Log($"{itemName} 개수 증가: {newCount}");
                return;
            }
        }

        // 2단계: 같은 아이템이 없다면 비어있는 첫 번째 슬롯을 찾아 채움
        foreach (Transform child in contentTransform)
        {
            Slot slot = child.GetComponent<Slot>();
            if (slot != null && slot.iconImage != null && !slot.iconImage.gameObject.activeSelf)
            {
                // 비어있는 슬롯 발견! 아이템 장착 (개수 1개)
                slot.UpdateSlot(itemName, itemSprite, 1);
                Debug.Log($"{itemName}을(를) 빈 슬롯에 추가완료!");
                return;
            }
        }

        Debug.LogWarning("인벤토리가 가득 찼습니다!");
    }
}