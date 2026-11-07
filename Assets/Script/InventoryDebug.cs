using UnityEngine;
using UnityEngine.InputSystem;

// 테스트용: 키를 누르면 인벤토리에 아이템을 바로 넣음 (에디터/개발 빌드에서만 자동 생성)
//   I         → 철 주괴 +1
//   Shift + I → 철 주괴 +10
// 다른 아이템도 테스트하려면 Play 중 Hierarchy의 "InventoryDebug" 오브젝트에서 items를 수정하세요.
public class InventoryDebug : MonoBehaviour
{
    [System.Serializable]
    public class DebugItem
    {
        public string itemName = "철 주괴";
        public Sprite sprite;               // 비워두면 에디터에서 spritePath의 이미지를 자동으로 불러옴
        public string spritePath = "Assets/Object/재료/철 주괴.png";
        public Key key = Key.I;
    }

    public DebugItem[] items = { new DebugItem() };
    public int shiftAmount = 10;

    private Crafting crafting;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindAnyObjectByType<InventoryDebug>() != null) return;
        if (FindAnyObjectByType<Crafting>() == null) return;
        new GameObject("InventoryDebug").AddComponent<InventoryDebug>();
    }
#endif

    private void Start()
    {
        crafting = FindAnyObjectByType<Crafting>();
        foreach (DebugItem item in items) LoadSprite(item);
        Debug.Log("[InventoryDebug] I = 철 주괴 +1, Shift+I = +" + shiftAmount);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || crafting == null) return;

        foreach (DebugItem item in items)
        {
            if (!kb[item.key].wasPressedThisFrame) continue;

            int amount = kb.shiftKey.isPressed ? shiftAmount : 1;
            if (crafting.inventoryParent != null &&
                InventoryHelper.AddItem(crafting.inventoryParent, item.itemName, item.sprite, amount))
                Debug.Log($"[InventoryDebug] {item.itemName} +{amount}");
            else
                Debug.LogWarning($"[InventoryDebug] {item.itemName}을(를) 넣지 못했습니다 (인벤토리 가득 참 또는 Content 없음).");
        }
    }

    private static void LoadSprite(DebugItem item)
    {
#if UNITY_EDITOR
        if (item.sprite != null || string.IsNullOrEmpty(item.spritePath)) return;
        foreach (Object asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(item.spritePath))
        {
            if (asset is Sprite s) { item.sprite = s; return; }
        }
        Debug.LogWarning($"[InventoryDebug] 스프라이트를 찾지 못했습니다: {item.spritePath}");
#endif
    }
}
