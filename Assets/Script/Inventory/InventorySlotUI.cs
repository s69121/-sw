using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class InventorySlotUI : MonoBehaviour
{
    public Image itemIcon;
    public TMP_Text countText;
    public Button button;

    private ItemData currentItem;

    public Action<ItemData> onClick;

    void Awake()
    {
        button.onClick.AddListener(OnClick);
    }

    public void SetSlot(InventorySlot slot)
    {
        currentItem = slot.item;

        itemIcon.sprite = slot.item.icon;
        itemIcon.enabled = true;

        countText.text = slot.count > 1
            ? slot.count.ToString()
            : "";
    }

    public void ClearSlot()
    {
        currentItem = null;

        itemIcon.sprite = null;
        itemIcon.enabled = false;
        countText.text = "";
    }

    void OnClick()
    {
        if (currentItem != null)
            onClick?.Invoke(currentItem);
    }
}