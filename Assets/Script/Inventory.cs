using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class Inventory : MonoBehaviour
{
    public GameObject[] previewPrefabs;
    public GameObject[] towerPrefabs;
    public SpriteRenderer inventoryImage;
    public int selectedIndex;
    public Crafting invent;

    void Update()
    {
        if (selectedIndex != -1 && previewPrefabs[selectedIndex] != null)
        {
            inventoryImage.sprite = towerPrefabs[selectedIndex].GetComponent<SpriteRenderer>().sprite;
            inventoryImage.enabled = true;
        }
        else
        {
            inventoryImage.sprite = null;
            inventoryImage.enabled = false;
        }

    }
    public void OnMouseDown()
    {
        if (previewPrefabs[selectedIndex] == null) return;

        Instantiate(previewPrefabs[selectedIndex]);
        invent.selectTower();
        selectedIndex = -1;

    }
}
