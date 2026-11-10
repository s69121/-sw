using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    public GameObject inventoryPanel;
    public TowerCraftUI towerCraftUI;
    public Transform slotParent;
    public InventorySlotUI slotPrefab;

    public ItemType currentType = ItemType.Material;

    private InventorySlotUI[] slotUIs;

    void Start()
    {
        slotUIs = new InventorySlotUI[InventoryManager.Instance.maxSlots];

        for (int i = 0; i < slotUIs.Length; i++)
        {
            slotUIs[i] = Instantiate(slotPrefab, slotParent);

            slotUIs[i].onClick = OnSlotClicked;
        }

        InventoryManager.Instance.OnInventoryChanged += RefreshUI;

        RefreshUI();
        inventoryPanel.SetActive(false);
    }

    public void PanelOn()
    {
        inventoryPanel.SetActive(true);
    }
    void OnSlotClicked(ItemData item)
    {
        if (currentType == ItemType.Tower)
        {
            towerCraftUI.SelectBlueprint(item);
        }
    }
    void OnDestroy()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
        }
    }

    public void ShowTower()
    {
        currentType = ItemType.Tower;
        RefreshUI();
    }

    public void ShowMaterial()
    {
        currentType = ItemType.Material;
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (slotUIs == null)
            return;

        foreach (InventorySlotUI ui in slotUIs)
        {
            ui.ClearSlot();
        }

        int index = 0;

        foreach (InventorySlot slot in InventoryManager.Instance.slots)
        {
            if (slot.item.itemType != currentType)
                continue;

            if (index >= slotUIs.Length)
                break;

            slotUIs[index].SetSlot(slot);
            index++;
        }
    }
}