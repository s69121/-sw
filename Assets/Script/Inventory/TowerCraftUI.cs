using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TowerCraftUI : MonoBehaviour
{
    public GameObject craftPanel;
    public TMP_Text towerName;
    public Transform materialListParent;
    public GameObject materialTextPrefab;
    public Button craftButton;

    private ItemData selectedBlueprint;
    [Header("지도 아이템 추적")]
    public MapTrackingToast mapTrackingToast;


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

        // 기존 재료 UI 삭제
        foreach (Transform child in materialListParent)
        {
            Destroy(child.gameObject);
        }

        bool canCraft = true;

        foreach (CraftMaterial material in selectedBlueprint.requiredMaterials)
        {
            int owned = InventoryManager.Instance.GetItemCount(material.item);

            // GameObject 프리팹 생성
            GameObject materialObj = Instantiate(materialTextPrefab,materialListParent);

            Transform iconTransform = materialObj.transform.Find("MaterialIcon");

            if (iconTransform != null &&iconTransform.TryGetComponent(out Image icon))
            {
                icon.sprite = material.item.icon;
                icon.raycastTarget = true;

                ItemData materialItem = material.item;

                Button iconButton =  iconTransform.GetComponent<Button>();

                if (iconButton != null)
                {
                    iconButton.onClick.AddListener(() =>
                    {
                        TrackMaterialOnMap(materialItem);
                    });
                }
                else
                {
                    Debug.LogWarning( "MaterialIcon에 Button이 없습니다.");
                }
            }

            // 자식에 있는 TMP_Text 가져오기
            TMP_Text materialText = materialObj.GetComponentInChildren<TMP_Text>(true);

            if (materialText != null)
            {
                materialText.text = $"{owned} / {material.amount}";

                // 재료 부족 여부에 따라 색상 변경
                materialText.color = owned < material.amount ? Color.red: Color.green;
            }
            else
            {
                Debug.LogWarning("MaterialPrefab에 TMP_Text가 없습니다.");
            }

            if (owned < material.amount)
            {
                canCraft = false;
            }
        }

        craftButton.interactable = canCraft;

        craftButtonImage.sprite = canCraft ? craftOnSprite : craftOffSprite;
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

        // 재료 확인
        foreach (CraftMaterial material in selectedBlueprint.requiredMaterials)
        {
            if (InventoryManager.Instance.GetItemCount(material.item) < material.amount)
                return;
        }

        // 재료 소비
        foreach (CraftMaterial material in selectedBlueprint.requiredMaterials)
        {
            InventoryManager.Instance.RemoveItem(material.item, material.amount);
        }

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

        // 지도 추적 대상 변경
        MaterialMapTracker.TrackItem(item);

        // 기존 버튼 클릭 효과음
        AudioManager.Instance?.PlayButtonClick();

        // 화면 하단 알림
        if (mapTrackingToast != null)
        {
            mapTrackingToast.ShowMessage(
                "지도에 아이템이 표시되었습니다");
        }

        Debug.Log("지도 추적 아이템: " + item.itemName);
    }

}
