using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public ItemData itemData;
    public int amount = 1;
    [Tooltip("Show a paused acquisition scene when a tower blueprint is collected.")]
    public bool showTowerAcquisition = true;
    private bool collecting;
    private float nextAttempt;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider2D other)
    {
        if (collecting || amount <= 0 || itemData == null || PauseManager.IsPaused ||
            Time.unscaledTime < nextAttempt || !other.CompareTag("Player"))
            return;

        if (InventoryManager.Instance == null)
            return;

        nextAttempt = Time.unscaledTime + 0.25f;
        collecting = true;
        int added;
        try { added = InventoryManager.Instance.AddItem(itemData, amount); }
        finally { collecting = false; }

        amount -= added;

        if (added > 0)
        {
            QuestManager.Instance?.RecordMaterialPickup(itemData, added);
            AudioManager.Instance?.PlayItemPickup();
        }

        if (added > 0 && showTowerAcquisition && itemData.itemType == ItemType.Tower)
            TowerAcquisitionPopup.Show(itemData, added);

        if (amount <= 0)
        {
            Destroy(gameObject);
        }
    }
}
