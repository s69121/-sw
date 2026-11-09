using UnityEngine;

// 맵에 떨어진 아이템 (예: 철 주괴). 플레이어가 가까이 가면 끌려오고, 닿으면 인벤토리에 들어감.
public class ItemPickup : MonoBehaviour
{
    public string itemName = "철 주괴";
    public Sprite itemSprite;          // 비워두면 SpriteRenderer의 스프라이트 사용
    public int amount = 1;

    [Header("줍기")]
    [Tooltip("플레이어와 이 거리 안이면 인벤토리에 들어감")]
    public float pickupRadius = 0.5f;
    [Tooltip("플레이어와 이 거리 안이면 플레이어 쪽으로 끌려옴 (0이면 끌려오지 않음)")]
    public float magnetRadius = 1.5f;
    public float magnetSpeed = 6f;

    private static Transform player;
    private static Crafting crafting;
    private float fullWarnTime = -999f;

    // 코드로 픽업 생성 (worldSize: 화면에 보일 크기, 월드 단위)
    public static ItemPickup Spawn(string name, Sprite sprite, Vector3 position, int amount = 1, float worldSize = 0.5f)
    {
        GameObject obj = new GameObject("Pickup_" + name);
        position.z = 0f;
        obj.transform.position = position;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 15;
        if (sprite != null)
        {
            Vector2 size = sprite.bounds.size;
            float max = Mathf.Max(size.x, size.y);
            if (max > 0f) obj.transform.localScale = Vector3.one * (worldSize / max);
        }

        ItemPickup pickup = obj.AddComponent<ItemPickup>();
        pickup.itemName = name;
        pickup.itemSprite = sprite;
        pickup.amount = amount;
        return pickup;
    }

    private void Start()
    {
        if (itemSprite == null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) itemSprite = sr.sprite;
        }
    }

    private void Update()
    {
        Transform p = FindPlayer();
        if (p == null) return;

        Vector2 toPlayer = p.position - transform.position;
        float dist = toPlayer.magnitude;

        if (dist <= pickupRadius)
        {
            TryCollect();
            return;
        }

        if (magnetRadius > 0f && dist <= magnetRadius)
        {
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(p.position.x, p.position.y, 0f), magnetSpeed * Time.deltaTime);
        }
    }

    private void TryCollect()
    {
        if (crafting == null) crafting = FindAnyObjectByType<Crafting>();
        if (crafting == null || crafting.inventoryParent == null) return;

        if (InventoryHelper.AddItem(crafting.inventoryParent, itemName, itemSprite, amount))
        {
            Destroy(gameObject);
        }
        else if (Time.time - fullWarnTime > 2f)
        {
            fullWarnTime = Time.time;
            Debug.LogWarning($"[ItemPickup] 인벤토리가 가득 차서 [{itemName}]을(를) 주울 수 없습니다.");
        }
    }

    private static Transform FindPlayer()
    {
        if (player != null) return player;
        GameObject tagged = GameObject.FindWithTag("Player");
        if (tagged != null) player = tagged.transform;
        else
        {
            PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
            if (pm != null) player = pm.transform;
        }
        return player;
    }
}
