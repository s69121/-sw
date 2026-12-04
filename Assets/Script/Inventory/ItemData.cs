using UnityEngine;

public enum ItemType
{
    Tower, Material
}

[System.Serializable]
public class CraftMaterial
{
    public ItemData item;
    public int amount = 1;
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public ItemType itemType;
    public Sprite icon;
    public int maxStack = 99;

    //[TextArea]
    [TextArea(2, 4)]
    public string description;

    [Header("타워 설계도 전용")]
    public CraftMaterial[] requiredMaterials;

    [Header("타워 배치 전용")]
    public GameObject towerPrefab;
    public GameObject previewPrefab;
}