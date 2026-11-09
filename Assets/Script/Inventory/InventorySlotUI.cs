using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventorySlotUI : MonoBehaviour
{
    public Image itemIcon;
    public TMP_Text countText;

    public void SetSlot(InventorySlot slot)
    {
        itemIcon.sprite = slot.item.icon;
        itemIcon.enabled = slot.item.icon != null;

        countText.text = slot.count > 1 ? slot.count.ToString() : "";
    }

    public void ClearSlot()
    {
        itemIcon.sprite = null;
        itemIcon.enabled = false;
        countText.text = "";
    }
}