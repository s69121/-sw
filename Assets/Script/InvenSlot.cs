using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// 타워 인벤토리 관리 (inventoryslotmanger 오브젝트에 붙임)
// Inventory 아래의 칸 7개(인벤_0 ~ 인벤_0 (6))에 Crafting에서 isTower가 체크된 생성물만 모음.
// 한 칸에 타워 1개씩 들어감.
public class InvenSlot : MonoBehaviour
{
    [System.Serializable]
    public class TowerItem
    {
        public string name;
        public Sprite sprite;
        public GameObject prefab;
    }

    [Header("타워 인벤토리 부모 (비워두면 'Inventory' 오브젝트를 자동으로 찾음)")]
    public Transform inventoryRoot;
    public string inventoryRootName = "Inventory";

    [Header("인벤토리 칸 (비워두면 inventoryRoot의 자식들을 순서대로 사용)")]
    public List<Transform> slots = new List<Transform>();

    [Header("아이콘이 칸을 채우는 비율")]
    [Range(0.1f, 1f)] public float iconFill = 0.8f;

    private TowerItem[] items;
    private GameObject[] icons;

    public int SlotCount => slots.Count;

    private void Awake()
    {
        if (inventoryRoot == null && !string.IsNullOrEmpty(inventoryRootName))
        {
            GameObject root = GameObject.Find(inventoryRootName);
            if (root != null) inventoryRoot = root.transform;
        }

        if (slots.Count == 0 && inventoryRoot != null)
        {
            foreach (Transform child in inventoryRoot) slots.Add(child);
        }

        if (slots.Count == 0)
        {
            Debug.LogWarning("[InvenSlot] 타워 인벤토리 칸을 찾지 못했습니다. inventoryRoot 또는 slots를 연결하세요.");
        }

        items = new TowerItem[slots.Count];
        icons = new GameObject[slots.Count];
        for (int i = 0; i < slots.Count; i++)
        {
            icons[i] = CreateIcon(slots[i]);
            Refresh(i);
        }
    }

    private void Update()
    {
        // 타워가 들어 있는 칸을 클릭하면 그 타워를 삭제
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        Vector2 screenPos = mouse.position.ReadValue();
        if (RecipeBook.IsPointerOver(screenPos)) return; // 레시피 북 창 위 클릭은 무시

        int index = GetSlotIndexAt(screenPos);
        if (index < 0 || items[index] == null) return;

        TowerItem removed = TakeTower(index);
        Debug.Log($"[InvenSlot] [{removed.name}] 타워를 삭제했습니다. (칸 {index + 1})");
    }

    // 화면 좌표에 있는 칸 번호 (없으면 -1)
    private int GetSlotIndexAt(Vector2 screenPos)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            Transform slot = slots[i];
            if (slot == null || !slot.gameObject.activeInHierarchy) continue;

            if (slot is RectTransform rt)
            {
                Canvas c = rt.GetComponentInParent<Canvas>();
                Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam)) return i;
            }
            else
            {
                Camera cam = Camera.main;
                if (cam == null) continue;
                Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z - slot.position.z)));

                Collider2D col = slot.GetComponent<Collider2D>();
                if (col != null)
                {
                    if (col.OverlapPoint(world)) return i;
                    continue;
                }

                SpriteRenderer sr = slot.GetComponent<SpriteRenderer>();
                if (sr == null) continue;
                Bounds b = sr.bounds;
                if (world.x >= b.min.x && world.x <= b.max.x && world.y >= b.min.y && world.y <= b.max.y) return i;
            }
        }
        return -1;
    }

    // 타워 추가: 첫 빈칸에 넣음. 가득 차면 false
    public bool AddTower(string towerName, Sprite sprite, GameObject prefab)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (items[i] != null) continue;
            items[i] = new TowerItem { name = towerName, sprite = sprite, prefab = prefab };
            Refresh(i);
            return true;
        }
        return false;
    }

    public bool IsFull()
    {
        for (int i = 0; i < slots.Count; i++) if (items[i] == null) return false;
        return true;
    }

    public TowerItem GetItem(int index)
    {
        return (index >= 0 && index < slots.Count) ? items[index] : null;
    }

    // 칸에서 타워를 꺼냄 (나중에 배치 기능 등에서 사용)
    public TowerItem TakeTower(int index)
    {
        TowerItem item = GetItem(index);
        if (item == null) return null;
        items[index] = null;
        Refresh(index);
        return item;
    }

    private void Refresh(int index)
    {
        GameObject icon = icons[index];
        if (icon == null) return;

        TowerItem item = items[index];
        Sprite sprite = item != null ? item.sprite : null;

        Image img = icon.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = sprite;
        }
        else
        {
            SpriteRenderer sr = icon.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            FitWorldIcon(slots[index], icon.transform, sprite);
        }

        icon.SetActive(sprite != null);
    }

    // 칸 안에 아이콘 오브젝트 생성 (UI 칸이면 Image, 스프라이트 칸이면 SpriteRenderer)
    private GameObject CreateIcon(Transform slot)
    {
        GameObject icon;
        if (slot is RectTransform)
        {
            icon = new GameObject("TowerIcon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(slot, false);
            RectTransform rt = (RectTransform)icon.transform;
            rt.anchorMin = new Vector2((1f - iconFill) * 0.5f, (1f - iconFill) * 0.5f);
            rt.anchorMax = new Vector2(1f - (1f - iconFill) * 0.5f, 1f - (1f - iconFill) * 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image img = icon.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
        }
        else
        {
            icon = new GameObject("TowerIcon", typeof(SpriteRenderer));
            icon.transform.SetParent(slot, false);
            icon.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            SpriteRenderer sr = icon.GetComponent<SpriteRenderer>();
            SpriteRenderer slotRenderer = slot.GetComponent<SpriteRenderer>();
            if (slotRenderer != null)
            {
                sr.sortingLayerID = slotRenderer.sortingLayerID;
                sr.sortingOrder = slotRenderer.sortingOrder + 1;
            }
        }
        icon.SetActive(false);
        return icon;
    }

    // 스프라이트 칸: 아이콘이 칸 크기의 iconFill 비율에 맞도록 크기 조절
    private void FitWorldIcon(Transform slot, Transform icon, Sprite sprite)
    {
        if (sprite == null) return;

        SpriteRenderer slotRenderer = slot.GetComponent<SpriteRenderer>();
        Vector2 slotSize = slotRenderer != null && slotRenderer.sprite != null
            ? (Vector2)slotRenderer.bounds.size
            : new Vector2(Mathf.Abs(slot.lossyScale.x), Mathf.Abs(slot.lossyScale.y));
        Vector2 spriteSize = sprite.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;

        float worldScale = Mathf.Min(slotSize.x / spriteSize.x, slotSize.y / spriteSize.y) * iconFill;
        Vector3 parentScale = slot.lossyScale;
        icon.localScale = new Vector3(
            worldScale / Mathf.Max(Mathf.Abs(parentScale.x), 0.0001f),
            worldScale / Mathf.Max(Mathf.Abs(parentScale.y), 0.0001f),
            1f);
    }
}
