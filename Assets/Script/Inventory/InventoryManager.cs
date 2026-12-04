using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    public int maxSlots = 30;

    public List<InventorySlot> slots = new List<InventorySlot>();

    public event Action OnInventoryChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public int AddItem(ItemData item, int amount)
    {
        int added = AddToSlots(item, amount, maxSlots);
        if (added > 0)
            OnInventoryChanged?.Invoke();
        return added;
    }

    public void RefundMaterials(Dictionary<ItemData, int> costs)
    {
        if (costs == null || costs.Count == 0) return;

        foreach (var cost in costs)
            AddToSlots(cost.Key, cost.Value, int.MaxValue);

        OnInventoryChanged?.Invoke();
    }

    private int AddToSlots(ItemData item, int amount, int slotLimit)
    {
        if (item == null || amount <= 0)
            return 0;

        int remaining = amount;
        int maxStack = Mathf.Max(1, item.maxStack);

        // ±âÁ¸ ½½·Ô¿¡ Ãß°¡
        foreach (InventorySlot slot in slots)
        {
            if (slot.item != item)
                continue;

            int space = maxStack - slot.count;

            if (space <= 0)
                continue;

            int add = Mathf.Min(space, remaining);

            slot.count += add;
            remaining -= add;

            if (remaining == 0)
                break;
        }

        // ºó ½½·ÔÀÌ ÀÖÀ¸¸é »õ ½½·Ô »ý¼º
        while (remaining > 0 && slots.Count < slotLimit)
        {
            int add = Mathf.Min(maxStack, remaining);

            slots.Add(new InventorySlot(item, add));

            remaining -= add;
        }

        return amount - remaining;
    }

    public bool RemoveItem(ItemData item, int amount)
    {
        if (item == null || amount <= 0)
            return false;

        if (GetItemCount(item) < amount)
            return false;

        RemoveFromSlots(item, amount);
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool TryConsumeMaterials(CraftMaterial[] materials, out Dictionary<ItemData, int> costs)
    {
        costs = new Dictionary<ItemData, int>();
        if (materials == null || materials.Length == 0)
            return true;

        foreach (CraftMaterial material in materials)
        {
            if (material == null || material.item == null || material.amount <= 0)
                return false;

            costs.TryGetValue(material.item, out int amount);
            if (material.amount > GetItemCount(material.item) - amount)
                return false;

            costs[material.item] = amount + material.amount;
        }

        foreach (var cost in costs)
            RemoveFromSlots(cost.Key, cost.Value);

        OnInventoryChanged?.Invoke();
        return true;
    }

    private void RemoveFromSlots(ItemData item, int amount)
    {
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i].item != item)
                continue;

            int remove = Mathf.Min(slots[i].count, amount);

            slots[i].count -= remove;
            amount -= remove;

            if (slots[i].count == 0)
                slots.RemoveAt(i);

            if (amount == 0)
                break;
        }
    }

    public int GetItemCount(ItemData item)
    {
        int total = 0;

        foreach (InventorySlot slot in slots)
        {
            if (slot.item == item)
                total += slot.count;
        }

        return total;
    }
}