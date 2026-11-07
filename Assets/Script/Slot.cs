using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class Slot : MonoBehaviour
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
}
