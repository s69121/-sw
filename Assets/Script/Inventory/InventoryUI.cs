using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class InventoryUI : MonoBehaviour
{
    public GameObject inventoryPanel;
    [Header("¡ˆµµ UI ø¨∞·")]
    public MapUIManager mapUIManager;
    [Header("º≥¡§√¢ ø¨∞·")]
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
    private Button detailToggle;
    private TMP_Text detailArrow;

    [Header("º±≈√«— æ∆¿Ã≈€ ¿ÃπÃ¡ˆ")]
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
        RectTransform listRect = (RectTransform)towerCraftUI.materialListParent;
        RectTransform craftButtonRect = (RectTransform)towerCraftUI.craftButton.transform;

        selectedDescription = Instantiate(selectedMaterialName, inventoryPanel.transform, false);
        selectedDescription.gameObject.name = "SelectedItemDescription";
        RectTransform descriptionRect = selectedDescription.rectTransform;
        descriptionRect.anchoredPosition = new Vector2(craftButtonRect.anchoredPosition.x, listRect.anchoredPosition.y + 10f);
        descriptionRect.sizeDelta = new Vector2(craftButtonRect.rect.width, 80f);
        selectedDescription.alignment = TextAlignmentOptions.TopLeft;
        selectedDescription.enableAutoSizing = true;
        selectedDescription.fontSizeMin = 10f;
        selectedDescription.fontSizeMax = 18f;
        selectedDescription.richText = false;
        selectedDescription.overflowMode = TextOverflowModes.Ellipsis;

        GameObject toggleObject = new GameObject("ItemDetailToggle", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform toggleRect = (RectTransform)toggleObject.transform;
        toggleRect.SetParent(descriptionRect.parent, false);
        toggleRect.anchorMin = descriptionRect.anchorMin;
        toggleRect.anchorMax = descriptionRect.anchorMax;
        toggleRect.anchoredPosition = descriptionRect.anchoredPosition + new Vector2(descriptionRect.sizeDelta.x / 2f + 15f, 0f);
        toggleRect.sizeDelta = new Vector2(26f, 36f);

        Image toggleImage = toggleObject.GetComponent<Image>();
        toggleImage.color = new Color(0.16f, 0.18f, 0.21f, 0.9f);
        detailToggle = toggleObject.GetComponent<Button>();
        detailToggle.targetGraphic = toggleImage;
        detailToggle.onClick.AddListener(() => SetTowerDetailView(!selectedDescription.gameObject.activeSelf));

        detailArrow = Instantiate(selectedMaterialName, toggleRect, false);
        detailArrow.gameObject.name = "Arrow";
        RectTransform arrowRect = detailArrow.rectTransform;
        arrowRect.anchorMin = Vector2.zero;
        arrowRect.anchorMax = Vector2.one;
        arrowRect.offsetMin = Vector2.zero;
        arrowRect.offsetMax = Vector2.zero;
        detailArrow.alignment = TextAlignmentOptions.Center;
        detailArrow.enableAutoSizing = false;
        detailArrow.fontSize = 22f;
        detailArrow.gameObject.SetActive(true);
        detailToggle.gameObject.SetActive(false);
    }

    private void SetTowerDetailView(bool showDescription)
    {
        towerCraftUI.materialListParent.gameObject.SetActive(!showDescription);
        selectedDescription.gameObject.SetActive(showDescription);
        detailArrow.text = showDescription ? "\u2039" : "\u203A";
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
        selectedDescription.text = string.IsNullOrWhiteSpace(item.description)
            ? "\uB4F1\uB85D\uB41C \uC124\uBA85\uC774 \uC5C6\uC2B5\uB2C8\uB2E4."
            : item.description;

        // ≈∏øˆ º≥∞Ëµµ∂Û∏È ¡¶¿€ ¡§∫∏ «•Ω√
        if (item.itemType == ItemType.Tower)
        {
            selectedMaterialName.gameObject.SetActive(false);
            SetTowerDetailView(false);
            towerCraftUI.SelectBlueprint(item);
            detailToggle.gameObject.SetActive(true);
        }
        else
        {
            towerCraftUI.craftPanel.SetActive(false);
            selectedMaterialName.text = item.itemName;
            selectedMaterialName.gameObject.SetActive(true);
            selectedDescription.gameObject.SetActive(true);
            detailToggle.gameObject.SetActive(false);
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

        // º≥¡§√¢¿Ã ø≠∑¡ ¿÷¿∏∏È ¿‘∑¬ ¬˜¥‹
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


    // ?∏Î≤§?†Î¶¨Í∞Ä ?¥Î†§ ?àÎäî ?ôÏïà Í≤åÏûÑ ?ºÏãú?ïÏ?

    void SetOpen(bool open)
    {
        if (inventoryPanel == null)
            return;

        if (open && BossEntranceSequence.IsPlaying)
            return;

        if (open && settingsWindow != null &&
            settingsWindow.IsOpen)
            return;

        // ¿Œ∫•≈‰∏Æ∏¶ ø≠ ∂ß ¡ˆµµ∞° ø≠∑¡ ¿÷¥Ÿ∏È ¥›±‚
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
        detailToggle.gameObject.SetActive(false);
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