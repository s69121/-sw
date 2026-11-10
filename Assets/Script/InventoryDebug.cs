using UnityEngine;
using UnityEngine.InputSystem;

// 테스트용 (에디터/개발 빌드에서만 자동 생성)
//   I         → 인벤토리에 철 주괴 +1   (Shift + I → +10)
//   O         → 플레이어 주변 맵에 철 주괴 떨어뜨리기 (Shift + O → 10개)
// 다른 아이템도 테스트하려면 Play 중 Hierarchy의 "InventoryDebug" 오브젝트에서 items를 수정하세요.
public class InventoryDebug : MonoBehaviour
{
    [System.Serializable]
    public class DebugItem
    {
        public string itemName = "철 주괴";
        public Sprite sprite;               // 비워두면 에디터에서 spritePath의 이미지를 자동으로 불러옴
        public string spritePath = "Assets/Object/재료/철 주괴.png";
        [Tooltip("인벤토리에 바로 넣는 키")]
        public Key addKey = Key.I;
        [Tooltip("맵에 떨어뜨리는 키")]
        public Key dropKey = Key.O;
    }

    public DebugItem[] items = { new DebugItem() };
    public int shiftAmount = 10;

    [Header("맵에 떨어뜨리기")]
    [Tooltip("플레이어로부터 이 거리 범위에 떨어짐")]
    public float dropMinDistance = 2f;
    public float dropMaxDistance = 4f;
    public float pickupWorldSize = 0.5f;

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
        Debug.Log($"[InventoryDebug] I = 인벤토리에 철 주괴 +1 (Shift +{shiftAmount}), O = 맵에 철 주괴 떨어뜨리기 (Shift {shiftAmount}개)");
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        int amount = kb.shiftKey.isPressed ? shiftAmount : 1;

        foreach (DebugItem item in items)
        {
            if (kb[item.addKey].wasPressedThisFrame) AddToInventory(item, amount);
            if (kb[item.dropKey].wasPressedThisFrame)
            {
                for (int i = 0; i < amount; i++) DropOnMap(item);
                Debug.Log($"[InventoryDebug] 맵에 {item.itemName} x{amount} 떨어뜨림");
            }
        }
    }

    private void AddToInventory(DebugItem item, int amount)
    {
        if (crafting != null && crafting.inventoryParent != null &&
            InventoryHelper.AddItem(crafting.inventoryParent, item.itemName, item.sprite, amount))
            Debug.Log($"[InventoryDebug] {item.itemName} +{amount}");
        else
            Debug.LogWarning($"[InventoryDebug] {item.itemName}을(를) 넣지 못했습니다 (인벤토리 가득 참 또는 Content 없음).");
    }

    private void DropOnMap(DebugItem item)
    {
        Vector3 center = GetPlayerPosition();
        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir == Vector2.zero) dir = Vector2.right;
        float dist = Random.Range(dropMinDistance, dropMaxDistance);
        ItemPickup.Spawn(item.itemName, item.sprite, center + (Vector3)(dir * dist), 1, pickupWorldSize);
    }

    private static Vector3 GetPlayerPosition()
    {
        GameObject tagged = GameObject.FindWithTag("Player");
        if (tagged != null) return tagged.transform.position;
        PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
        if (pm != null) return pm.transform.position;
        return Camera.main != null ? Camera.main.transform.position : Vector3.zero;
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
