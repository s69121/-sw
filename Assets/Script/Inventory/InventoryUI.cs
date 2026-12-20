using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class InventoryUI : MonoBehaviour
{
    public GameObject inventoryPanel;
    [Header("지도 UI 연결")]
    public MapUIManager mapUIManager;
    [Header("설정창 연결")]
    public SettingsWindow settingsWindow;
    public bool IsInventoryOpen =>
        inventoryPanel != null && inventoryPanel.activeSelf;
    public TowerCraftUI towerCraftUI;
    public Transform slotParent;
    public InventorySlotUI slotPrefab;

    public ItemType currentType = ItemType.Material;

    private InventorySlotUI[] slotUIs;
    private TMP_Text selectedMaterialName;
    private TMP_Text selectedDescription;

    [Header("선택한 아이템 이미지")]
    public Image selectedItemImage;
    void Start()
    {
        selectedItemImage.enabled = false;
        selectedMaterialName = Instantiate(towerCraftUI.towerName, inventoryPanel.transform, false);
        selectedMaterialName.gameObject.name = "SelectedMaterialName";
        selectedMaterialName.raycastTarget = false;
        KoreanUIFont.Apply(selectedMaterialName);
        selectedMaterialName.gameObject.SetActive(false);

        CreateItemDetails();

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


    private void CreateItemDetails()
    {
        RectTransform listRect =
            (RectTransform)towerCraftUI.materialListParent;

        RectTransform craftButtonRect =
            (RectTransform)towerCraftUI.craftButton.transform;

        selectedDescription = Instantiate(
            selectedMaterialName,
            inventoryPanel.transform,
            false);

        selectedDescription.gameObject.name =
            "SelectedItemDescription";

        RectTransform descriptionRect =
            selectedDescription.rectTransform;

        descriptionRect.anchoredPosition = new Vector2(
            craftButtonRect.anchoredPosition.x,
            listRect.anchoredPosition.y + 10f);

        descriptionRect.sizeDelta = new Vector2(
            craftButtonRect.rect.width, 80f);

        selectedDescription.alignment =
            TextAlignmentOptions.TopLeft;

        selectedDescription.enableAutoSizing = true;
        selectedDescription.fontSizeMin = 10f;
        selectedDescription.fontSizeMax = 18f;
        selectedDescription.richText = false;

        selectedDescription.overflowMode =
            TextOverflowModes.Ellipsis;

        selectedDescription.gameObject.SetActive(false);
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

        // 선택한 아이템 이미지 표시
        selectedItemImage.sprite = item.icon;
        selectedItemImage.enabled = item.icon != null;

        // 타워 설계도를 선택했을 경우
        if (item.itemType == ItemType.Tower)
        {
            selectedMaterialName.gameObject.SetActive(false);

            // 팀원이 추가한 중복 설명 숨기기
            selectedDescription.gameObject.SetActive(false);

            // 제작 재료 목록 항상 표시
            towerCraftUI.materialListParent.gameObject
                .SetActive(true);

            // 기존 타워 제작 및 설명 기능 실행
            towerCraftUI.SelectBlueprint(item);
        }
        else
        {
            // 일반 재료 아이템
            towerCraftUI.craftPanel.SetActive(false);

            selectedMaterialName.text = item.itemName;
            selectedMaterialName.gameObject.SetActive(true);

            selectedDescription.text =
                string.IsNullOrWhiteSpace(item.description)
                    ? "등록된 설명이 없습니다."
                    : item.description;

            selectedDescription.gameObject.SetActive(true);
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
        if (Keyboard.current == null)
            return;

        // 설정창이 열려 있으면 입력 차단
        if (settingsWindow != null &&
            settingsWindow.IsOpen)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            SetOpen(!IsInventoryOpen);
        }
    }
    public void CloseInventory()
    {
        SetOpen(false);
    }

    void SetOpen(bool open)
    {
        if (inventoryPanel == null)
            return;

        if (open && BossEntranceSequence.IsPlaying)
            return;

        if (open && settingsWindow != null &&
            settingsWindow.IsOpen)
            return;

        // 인벤토리를 열 때 지도가 열려 있다면 닫기
        if (open && mapUIManager != null &&
            mapUIManager.IsMapOpen)
        {
            mapUIManager.CloseMap();
        }

        inventoryPanel.SetActive(open);
    }

    public void ShowTower()
    {
        currentType = ItemType.Tower;
        ClearSelection();
        RefreshUI();
    }

    public void ShowMaterial()
    {
        currentType = ItemType.Material;
        ClearSelection();
        RefreshUI();
    }

    private void ClearSelection()
    {
        towerCraftUI.craftPanel.SetActive(false);

        selectedItemImage.enabled = false;

        selectedMaterialName.gameObject.SetActive(false);

        selectedDescription.gameObject.SetActive(false);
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