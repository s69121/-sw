using UnityEngine;

public enum ItemType
{
    Tower,
    Material
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public ItemType itemType;
    public Sprite icon;
    public int maxStack = 99;

    [TextArea]
    public string description;
}
