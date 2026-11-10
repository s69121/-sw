using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TowerCraftUI : MonoBehaviour
{
    public GameObject craftPanel;
    public TMP_Text towerName;
    public Transform materialListParent;
    public TMP_Text materialTextPrefab;
    public Button craftButton;

    private ItemData selectedBlueprint;

    void Start()
    {
        craftPanel.SetActive(false);

        craftButton.onClick.AddListener(CraftTower);

        InventoryManager.Instance.OnInventoryChanged
            += Refresh;
    }

    void OnDestroy()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged
                -= Refresh;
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

        foreach (Transform child in materialListParent)
        {
            Destroy(child.gameObject);
        }

        bool canCraft = true;

        foreach (CraftMaterial material
                 in selectedBlueprint.requiredMaterials)
        {
            int owned = InventoryManager.Instance
                .GetItemCount(material.item);

            TMP_Text text = Instantiate(
                materialTextPrefab,
                materialListParent
            );

            text.text =
                $"{material.item.itemName} : " +
                $"{owned} / {material.amount}";

            if (owned < material.amount)
            {
                canCraft = false;
                text.color = Color.red;
            }
            else
            {
                text.color = Color.green;
            }
        }

        craftButton.interactable = canCraft;
    }

    public void CraftTower()
    {
        if (selectedBlueprint == null)
            return;

        // 제작 가능 여부 재검사
        foreach (CraftMaterial material
                 in selectedBlueprint.requiredMaterials)
        {
            int owned = InventoryManager.Instance
                .GetItemCount(material.item);

            if (owned < material.amount)
                return;
        }

        // 재료 소비
        foreach (CraftMaterial material
                 in selectedBlueprint.requiredMaterials)
        {
            InventoryManager.Instance.RemoveItem(
                material.item,
                material.amount
            );
        }

        Debug.Log(
            selectedBlueprint.itemName + " 제작 완료!"
        );

        // TODO: 제작된 타워를 지급하는 코드 추가
        Refresh();
    }
}
