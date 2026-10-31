using UnityEngine;

// Content 하위 Slot 격자에 아이템 추가 (같은 이름이 있으면 스택, 없으면 첫 빈칸)
public static class InventoryHelper
{
    public static bool AddItem(Transform content, string itemName, Sprite sprite, int amount)
    {
        if (content == null || string.IsNullOrEmpty(itemName) || amount <= 0) return false;

        // 하이어라키 순서대로 (Slot1 (1), Slot1 (2), ...)
        Slot[] slots = content.GetComponentsInChildren<Slot>(true);

        foreach (Slot s in slots)
        {
            if (s.itemName == itemName)
            {
                s.AddCount(amount);
                return true;
            }
        }

        foreach (Slot s in slots)
        {
            if (string.IsNullOrEmpty(s.itemName))
            {
                s.SetItem(itemName, sprite, amount);
                return true;
            }
        }

        return false; // 인벤토리 가득 참
    }
}
