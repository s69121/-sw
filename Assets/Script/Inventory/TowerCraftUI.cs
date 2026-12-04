using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TowerCraftUI : MonoBehaviour
{
    public GameObject craftPanel;
    public TMP_Text towerName;

    [Header("타워 설명 UI")]
    public TMP_Text towerDescription;

    public Transform materialListParent;
    public GameObject materialTextPrefab;
    public Button craftButton;

    private ItemData selectedBlueprint;
    [Header("지도 아이템 추적")]
    public InventoryUI inventoryUI;
    public MapUIManager mapUIManager;


    [Header("제작 버튼 이미지")]
    public Image craftButtonImage;
    public Sprite craftOnSprite;
    public Sprite craftOffSprite;

    [Header("프리뷰 생성")]
    public GameObject inventoryPanel;
    public Transform previewSpawnPoint;
    void Start()
    {
        craftPanel.SetActive(false);

        craftButton.onClick.AddListener(CraftTower);

        InventoryManager.Instance.OnInventoryChanged += Refresh;
    }

    void OnDestroy()
    {
        if (InventoryManager.Instance != null) 
            InventoryManager.Instance.OnInventoryChanged -= Refresh;
    }

    public void SelectBlueprint(ItemData blueprint)
    {
        if (blueprint.itemType != ItemType.Tower)
            return;

        selectedBlueprint = blueprint;
        craftPanel.SetActive(true);

        Refresh();
    }


    public void Refresh()
    {
        if (selectedBlueprint == null)
            return;

        towerName.text = selectedBlueprint.itemName;
        if (towerDescription != null)
        {
            towerDescription.text = selectedBlueprint.description;
        }

        // 기존 재료 UI 삭제
        foreach (Transform child in materialListParent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        bool canCraft = true;

        foreach (CraftMaterial material
                 in selectedBlueprint.requiredMaterials)
        {
            int owned = InventoryManager.Instance
                .GetItemCount(material.item);

            // 기존 재료 프리팹 생성
            GameObject materialObj = Instantiate(
                materialTextPrefab,
                materialListParent);

            // 기존 재료 이미지 설정
            Transform iconTransform =
                materialObj.transform.Find("MaterialIcon");

            if (iconTransform != null &&
                iconTransform.TryGetComponent(out Image icon))
            {
                icon.sprite = material.item.icon;

                // 최상위 슬롯에서 클릭을 처리
                icon.raycastTarget = false;
            }

            // 재료 슬롯 전체에 클릭 기능 연결
            Button materialButton =
                materialObj.GetComponent<Button>();

            if (materialButton != null)
            {
                ItemData materialItem = material.item;

                materialButton.interactable = true;

                materialButton.transition =
                    Selectable.Transition.None;

                materialButton.onClick.AddListener(() =>
                {
                    TrackMaterialOnMap(materialItem);
                });
            }
            else
            {
                Debug.LogWarning(
                    "MaterialTextPrefab에 Button이 없습니다.");
            }

            // 기존 재료 개수 표시
            TMP_Text materialText =
                materialObj.GetComponentInChildren<TMP_Text>(true);

            if (materialText != null)
            {
                materialText.text =
                    $"{owned} / {material.amount}";

                materialText.color =
                    owned < material.amount
                    ? Color.red
                    : Color.green;

                materialText.raycastTarget = false;
            }
            else
            {
                Debug.LogWarning(
                    "MaterialPrefab에 TMP_Text가 없습니다.");
            }

            if (owned < material.amount)
            {
                canCraft = false;
            }
        }

        craftButton.interactable = canCraft;

        craftButtonImage.sprite =
            canCraft ? craftOnSprite : craftOffSprite;
    }


    public void CraftTower()
    {
        if (selectedBlueprint == null)
            return;

        if (selectedBlueprint.previewPrefab == null)
        {
            Debug.LogWarning("프리뷰 프리팹이 지정되지 않았습니다.");
            return;
        }

        if (!InventoryManager.Instance.TryConsumeMaterials(selectedBlueprint.requiredMaterials))
            return;

        // 인벤토리 닫기
        inventoryPanel.SetActive(false);

        // 선택한 설계도의 프리뷰 프리팹 생성
        Vector3 spawnPosition = previewSpawnPoint != null ? previewSpawnPoint.position : Vector3.zero;

        Instantiate(selectedBlueprint.previewPrefab, spawnPosition,Quaternion. identity);

        Refresh();
    }


    private void TrackMaterialOnMap(ItemData item)
    {
        if (item == null)
            return;

        if (BossEntranceSequence.IsPlaying)
            return;

        // Inspector 연결 확인
        if (inventoryUI == null || mapUIManager == null)
        {
            Debug.LogWarning(
                "InventoryUI 또는 MapUIManager가 연결되지 않았습니다.");
            return;
        }

        // 지도 추적 대상 변경
        MaterialMapTracker.TrackItem(item);

        // 인벤토리 닫기
        inventoryUI.CloseInventory();

        // 선택한 재료가 표시된 지도 열기
        mapUIManager.OpenMap();

        // 기존 버튼 클릭 효과음
        AudioManager.Instance?.PlayButtonClick();

        Debug.Log("지도 추적 아이템: " + item.itemName);
    }


}
