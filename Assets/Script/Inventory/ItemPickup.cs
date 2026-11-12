using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public ItemData itemData;
    public int amount = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (InventoryManager.Instance == null)
            return;

        int added = InventoryManager.Instance.AddItem(itemData, amount);

        amount -= added;

        if (amount <= 0)
        {
            Destroy(gameObject);
        }
    }
}
