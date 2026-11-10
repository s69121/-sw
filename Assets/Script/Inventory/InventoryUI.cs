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
            SetOpen(!inventoryPanel.activeSelf);
        }

        // 다른 스크립트가 창을 직접 껐을 때(예: TowerCraftUI가 제작 후 닫음)도 일시정지 해제
        if (pausing && !inventoryPanel.activeSelf) SetPause(false);
    }

    private bool pausing;

    void SetPause(bool pause)
    {
        pausing = pause;
        if (pause) PauseManager.Request(this);
        else PauseManager.Release(this);
    }

    // 인벤토리가 열려 있는 동안 게임 일시정지
    void SetOpen(bool open)
    {
        if (open && BossEntranceSequence.IsPlaying) return; // 보스 등장 연출 중에는 열 수 없음
        inventoryPanel.SetActive(open);
        SetPause(open);
    }

    void OnDisable()
    {
        SetPause(false);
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