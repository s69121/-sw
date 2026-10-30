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

    // 슬롯에 아이템 설정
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

        if (countText != null)
        {
            countText.text = itemCount > 1 ? itemCount.ToString() : "";
        }
    }

    public void UpdateSlot(string name, Sprite sprite, int count)
    {
        SetItem(name, sprite, count);
    }

    public void AddCount(int amount)
    {
        itemCount += amount;
        if (countText != null)
        {
            countText.text = itemCount > 1 ? itemCount.ToString() : "";
        }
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
            if (countText != null)
            {
                countText.text = itemCount > 1 ? itemCount.ToString() : "";
            }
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

        if (countText != null)
        {
            countText.text = "";
        }
    }

    // 슬롯을 마우스로 클릭했을 때 실행되는 함수
    public void OnPointerClick(PointerEventData eventData)
    {
        // 빈 슬롯이면 클릭해도 아무 일 안 함
        if (string.IsNullOrEmpty(itemName)) return;

        Debug.Log($"{itemName} 클릭됨! 제작대로 이동 시도");

        // Crafting 매니저를 찾아와서 제작대 슬롯에 아이템 전달
        Crafting craftingManager = FindAnyObjectByType<Crafting>();
        if (craftingManager != null)
        {
            craftingManager.TryPlaceToCraftSlot(this);
        }
    }
}