using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class Slot : MonoBehaviour, IPointerClickHandler
{
    public Image iconImage;
    public TextMeshProUGUI countText;

    [HideInInspector] public string itemName = "";
    [HideInInspector] public Sprite itemSprite;
    [HideInInspector] public int itemCount;

    // Fired whenever any inventory slot changes (item, count). RecipeBook listens to refresh instantly.
    public static event System.Action Changed;

    // 슬롯에 아이템 세팅
    public void SetItem(string name, Sprite sprite, int count)
    {
        itemName = name;
        itemSprite = sprite;
        itemCount = count;

        if (iconImage != null)
        {
            iconImage.sprite = itemSprite;
            iconImage.gameObject.SetActive(true);
        }

        RefreshCount();
    }

    public void UpdateSlot(string name, Sprite sprite, int count)
    {
        SetItem(name, sprite, count);
    }

    public void AddCount(int amount)
    {
        itemCount += amount;
        RefreshCount();
    }

    public void UseItem(int amount)
    {
        itemCount -= amount;
        if (itemCount <= 0)
        {
            ClearSlot();
        }
        else
        {
            RefreshCount();
        }
    }

    public void ClearSlot()
    {
        itemName = "";
        itemSprite = null;
        itemCount = 0;

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false);
        }

        RefreshCount();
    }

    // 아이템이 있으면 개수 표시 (1개여도 표시)
    private void RefreshCount()
    {
        Changed?.Invoke();

        if (countText != null)
        {
            countText.text = itemCount > 0 ? itemCount.ToString() : "";
        }
    }

    // 인벤토리 슬롯을 마우스로 클릭했을 때 실행되는 함수 → 제작대 빈 칸으로 1개 이동
    public void OnPointerClick(PointerEventData eventData)
    {
        if (string.IsNullOrEmpty(itemName)) return;

        Crafting crafting = FindFirstObjectByType<Crafting>();
        if (crafting != null)
        {
            crafting.TryPlaceToCraftSlot(this); // slot1 → slot2 → slot3 순서로 채움
            return;
        }

        // Crafting이 없을 때 예비 처리: 비어있는 WorkSlot 아무 곳에나 넣기
        WorkSlot[] workSlots = FindObjectsByType<WorkSlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var ws in workSlots)
        {
            if (string.IsNullOrEmpty(ws.itemName))
            {
                ws.AssignItem(itemName, itemSprite);
                UseItem(1);
                return;
            }
        }
        Debug.LogWarning("제작대 슬롯이 가득 찼습니다!");
    }
}
