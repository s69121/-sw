using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class InventoryUI : MonoBehaviour
{
    public GameObject inventoryPanel;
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
        inventoryPanel.SetActive(true);
    }
    public void PanelOff()
    {
        inventoryPanel.SetActive(false);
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
            SetOpen(!inventoryPanel.activeSelf);
        }

        // Îã§Î•∏ Ïä§ÌÅ¨Î¶ΩÌä∏Í∞Ä Ï∞ΩÏùÑ ÏßÅÏ†ë ÍªêÏùÑ Îïå(Ïòà: TowerCraftUIÍ∞Ä Ï†úÏûë ÌõÑ Îã´Ïùå)ÎèÑ ÏùºÏãúÏ†ïÏßÄ Ìï¥Ï†ú
        if (pausing && !inventoryPanel.activeSelf) SetPause(false);
    }

    private bool pausing;

    void SetPause(bool pause)
    {
        pausing = pause;
        if (pause) PauseManager.Request(this);
        else PauseManager.Release(this);
    }

    // Ïù∏Î≤§ÌÜ†Î¶¨Í∞Ä Ïó¥Î†§ ÏûàÎäî ÎèôÏïà Í≤åÏûÑ ÏùºÏãúÏ†ïÏßÄ
    void SetOpen(bool open)
    {
        if (open && BossEntranceSequence.IsPlaying) return; // Î≥¥Ïä§ Îì±Ïû• Ïó∞Ï∂ú Ï§ëÏóêÎäî Ïó¥ Ïàò ÏóÜÏùå
        inventoryPanel.SetActive(open);
    }

    void OnDisable()
    {
        SetPause(false);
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