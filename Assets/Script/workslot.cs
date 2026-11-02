using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class WorkSlot : MonoBehaviour
{
    public Image iconImage; // 아이콘을 띄울 이미지 컴포넌트

    [HideInInspector] public string itemName = "";
    [HideInInspector] public Sprite itemSprite;

    // Fired whenever a workbench slot gets or loses an item. RecipeBook listens to refresh instantly.
    public static event System.Action Changed;

    private Collider2D myCollider;
    private Crafting crafting;

    private void Awake()
    {
        // 만약 인스펙터에서 연결을 안 했다면 자기 자신이나 자식에서 Image를 자동으로 찾음
        if (iconImage == null)
        {
            iconImage = GetComponentInChildren<Image>(true);
        }

        myCollider = GetComponent<Collider2D>();

        // 시작할 때는 비워두기
        ClearSlot();
    }

    private void Update()
    {
        // 아이템이 올라가 있을 때만 클릭(좌클릭/우클릭) 검사
        if (string.IsNullOrEmpty(itemName) || myCollider == null) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || Camera.main == null) return;
        if (!mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.wasPressedThisFrame) return;

        Vector2 screenPos = mouse.position.ReadValue();
        if (RecipeBook.IsPointerOver(screenPos)) return; // 레시피 북 UI를 클릭한 경우는 무시
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -Camera.main.transform.position.z));

        if (myCollider.OverlapPoint(worldPos))
        {
            ReturnToInventory();
        }
    }

    // 제작대 슬롯의 아이템을 인벤토리로 되돌림 (취소)
    public void ReturnToInventory()
    {
        if (string.IsNullOrEmpty(itemName)) return;

        if (crafting == null) crafting = FindFirstObjectByType<Crafting>();
        if (crafting == null)
        {
            Debug.LogWarning("Crafting을 찾을 수 없어 아이템을 되돌릴 수 없습니다!");
            return;
        }

        crafting.ReturnFromCraftSlot(this);
    }

    // 아이템을 제작대 슬롯에 배치
    public void AssignItem(string name, Sprite sprite)
    {
        itemName = name;
        itemSprite = sprite;

        if (iconImage != null)
        {
            iconImage.sprite = itemSprite;
            iconImage.gameObject.SetActive(true); // 이미지 켜기
        }
        Changed?.Invoke();
    }

    // 슬롯 비우기
    public void ClearSlot()
    {
        itemName = "";
        itemSprite = null;

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false); // 이미지 끄기
        }
        Changed?.Invoke();
    }
}
