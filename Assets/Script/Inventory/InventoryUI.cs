using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class InventoryUI : MonoBehaviour
{
    public GameObject inventoryPanel;
    [Header("¡ˆµµ UI ø¨∞·")]
    public MapUIManager mapUIManager;

    public bool IsInventoryOpen =>
        inventoryPanel != null && inventoryPanel.activeSelf;
    public TowerCraftUI towerCraftUI;
    public Transform slotParent;
    public InventorySlotUI slotPrefab;

    public ItemType currentType = ItemType.Material;

    private InventorySlotUI[] slotUIs;

    [Header("º±≈√«— æ∆¿Ã≈€ ¿ÃπÃ¡ˆ")]
    public Image selectedItemImage;
    void Start()
    {
        selectedItemImage.enabled = false;
        slotUIs = new InventorySlotUI[InventoryManager.Instance.maxSlots];

        for (int i = 0; i < slotUIs.Length; i++)
        {
            slotUIs[i] = Instantiate(slotPrefab, slotParent);

            slotUIs[i].onClick = OnSlotClicked;
        }

        InventoryManager.Instance.OnInventoryChanged += RefreshUI;

        RefreshUI();
        inventoryPanel.SetActive(false);
        gameObject.AddComponent<TowerQuickCraftHUD>().Initialize(inventoryPanel);
    }

    public void PanelOn()
    {
        SetOpen(true);
    }

    public void PanelOff()
    {
        SetOpen(false);
    }
    void OnSlotClicked(ItemData item)
    {
        if (item == null)
            return;

        // º±≈√«— æ∆¿Ã≈€ ¿ÃπÃ¡ˆ «•Ω√
        selectedItemImage.sprite = item.icon;
        selectedItemImage.enabled = item.icon != null;

        // ≈∏øˆ º≥∞Ëµµ∂Û∏È ¡¶¿€ ¡§∫∏ «•Ω√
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
            // ¡ˆµµ∞° ø≠∑¡ ¿÷¿∏∏È E≈∞ ¿‘∑¬ π´Ω√
            if (mapUIManager == null || !mapUIManager.IsMapOpen)
            {
                SetOpen(!inventoryPanel.activeSelf);
            }
        }
    }
    public void CloseInventory()
    {
        SetOpen(false);
    }


    // ?∏Î≤§?†Î¶¨Í∞Ä ?¥Î†§ ?àÎäî ?ôÏïà Í≤åÏûÑ ?ºÏãú?ïÏ?

    void SetOpen(bool open)
    {
        if (open && BossEntranceSequence.IsPlaying)
            return;

        // ¡ˆµµ∞° ø≠∑¡ ¿÷¿∏∏È ¿Œ∫•≈‰∏Æ ø≠±‚ ±›¡ˆ
        if (open &&mapUIManager != null &&mapUIManager.IsMapOpen)
        {
            return;
        }

        inventoryPanel.SetActive(open);
    }

    public void ShowTower()
    {
        currentType = ItemType.Tower;

        selectedItemImage.enabled = false;

        RefreshUI();
    }

    public void ShowMaterial()
    {
        currentType = ItemType.Material;

        selectedItemImage.enabled = false;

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