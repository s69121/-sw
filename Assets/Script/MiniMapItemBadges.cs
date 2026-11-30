using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 미니맵(M) 아래쪽에 아이템 목록(철광석, 화약 ...)을 표시.
//   - 목록: MaterialSpawner 규칙의 아이템 + 지금 맵에 떨어져 있는 모든 ItemPickup
//   - 아이템을 클릭하면 맵 위에 그 아이템의 실제 위치를 실제 모양(스프라이트)으로 표시. 다시 클릭하면 끔
//   - MapUIManager가 지도가 열려 있는 동안 Refresh를 호출함. 씬에 따로 붙일 필요 없음
public class MiniMapItemBadges : MonoBehaviour
{
    [Header("아이템 목록 (지도 왼쪽 '스폰 아이템' 칸)")]
    [Tooltip("목록 영역 중심 - 지도 패널 중심 기준 UI 좌표")]
    public Vector2 listAreaCenter = new Vector2(-282.5f, -18f);
    public Vector2 listAreaSize = new Vector2(151f, 258f);
    public int columns = 3;
    public float slotSize = 47f;
    public float iconSize = 30f;
    public float slotGap = 3f;
    public Color slotColor = new Color(0.02f, 0.06f, 0.14f, 0.9f);
    public Color selectedColor = new Color(0.1f, 0.35f, 0.5f, 0.95f);
    public Color frameColor = new Color(0.3f, 0.9f, 1f, 0.8f);
    public Color countColor = new Color(0.86f, 0.96f, 1f);
    public Color emptyColor = new Color(0.45f, 0.55f, 0.62f);

    [Header("지도 위 위치 표시")]
    public float markerSize = 18f;
    public Color markerGlow = new Color(1f, 0.85f, 0.25f, 0.85f);

    private class Entry
    {
        public ItemData item;
        public Image slotBg, icon, frame;
        public TextMeshProUGUI countText, nameText;
        public int shown = -1;
    }

    private readonly List<Entry> entries = new List<Entry>();
    private readonly List<ItemPickup> found = new List<ItemPickup>();
    private readonly List<RectTransform> markers = new List<RectTransform>();
    private MapUIManager owner;
    private RectTransform listRoot;
    private CanvasGroup listGroup;
    private MapRegionHover[] hovers = new MapRegionHover[0];
    private Entry selected;
    private float nextScan;
    private TMP_FontAsset font;
    private Sprite glowSprite;

    public void Refresh(MapUIManager mapUI)
    {
        owner = mapUI;
        if (listRoot == null) Build();
        if (listRoot == null) return;
        // 구역에 마우스를 올리면 같은 칸에 구역 아이템 정보가 뜨므로 그동안 목록은 숨김
        bool hovering = false;
        foreach (MapRegionHover h in hovers)
            if (h != null && h.itemPanel != null && h.itemPanel.activeInHierarchy) { hovering = true; break; }
        listGroup.alpha = hovering ? 0f : 1f;
        listGroup.blocksRaycasts = !hovering;
        // 인벤토리 또는 지도에서 선택한 아이템
        ItemData trackedItem = MaterialMapTracker.SelectedItem;

        ItemData currentItem =
            selected != null ? selected.item : null;

        // 추적 대상이 변경되었는지 확인
        bool selectionChanged = currentItem != trackedItem;

        if (selectionChanged)
        {
            // 목록에 없는 재료라면 목록에 추가
            if (trackedItem != null &&
                entries.Find(e => e.item == trackedItem) == null)
            {
                AddEntry(trackedItem);
            }

            selected = trackedItem != null
                ? entries.Find(e => e.item == trackedItem)
                : null;

            UpdateSelectionVisuals();
        }

        // 선택이 바뀌면 즉시 스폰 위치 갱신
        if (selectionChanged || Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.25f;
            Scan();
        }

        UpdateMarkers();
    }

    // ───────── 맵의 아이템 찾기 ─────────
    private void Scan()
    {
        found.Clear();
        foreach (ItemPickup p in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
            if (p != null && p.itemData != null && p.itemData.itemType == ItemType.Material && p.amount > 0 && p.isActiveAndEnabled) found.Add(p);

        foreach (ItemPickup p in found)
            if (entries.Find(e => e.item == p.itemData) == null) AddEntry(p.itemData);

        foreach (Entry e in entries)
        {
            int count = 0;
            foreach (ItemPickup p in found) if (p.itemData == e.item) count++;
            if (count == e.shown) continue;
            e.shown = count;
            e.countText.text = "×" + count;
            e.countText.color = count > 0 ? countColor : emptyColor;
            e.icon.color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        }
        RebuildMarkers();
    }

    // ───────── 지도 위 실제 위치 표시 ─────────
    private void RebuildMarkers()
    {
        foreach (RectTransform m in markers)
        {
            if (m != null)
            {
                m.gameObject.SetActive(false);
                Destroy(m.gameObject);
            }
        }

        markers.Clear();
        if (selected == null || owner == null || owner.mapPanel == null) return;

        foreach (ItemPickup p in found)
        {
            if (p.itemData != selected.item) continue;
            Sprite sprite = ActualSprite(p);
            if (sprite == null) continue;

            RectTransform m = NewRect("ItemMarker_" + p.itemData.itemName, owner.mapPanel.transform);
            m.anchorMin = m.anchorMax = new Vector2(0.5f, 0.5f);
            m.pivot = new Vector2(0.5f, 0.5f);
            m.sizeDelta = new Vector2(markerSize, markerSize);
            m.anchoredPosition = owner.WorldToMapUI(p.transform.position);

            RectTransform glow = NewRect("Glow", m);
            glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 0.5f);
            AddImage(glow, markerGlow).sprite = GlowSprite();

            RectTransform icon = NewRect("Icon", m);
            icon.anchorMin = Vector2.zero; icon.anchorMax = Vector2.one;
            icon.offsetMin = icon.offsetMax = Vector2.zero;
            Image img = AddImage(icon, Color.white);
            img.sprite = sprite;
            img.preserveAspect = true;
            markers.Add(m);
        }
    }

    private void UpdateMarkers()
    {
        float t = Mathf.Repeat(Time.unscaledTime * 1.4f, 1f);
        float s = markerSize * Mathf.Lerp(1.3f, 2.4f, t);
        foreach (RectTransform m in markers)
        {
            if (m == null) continue;
            m.SetAsLastSibling();
            var glow = (RectTransform)m.GetChild(0);
            glow.sizeDelta = new Vector2(s, s);
            var g = glow.GetComponent<Image>();
            g.color = new Color(markerGlow.r, markerGlow.g, markerGlow.b, markerGlow.a * (1f - t));
        }
    }

    // 맵에 놓인 실제 모양: 오브젝트의 SpriteRenderer 스프라이트, 없으면 아이템 아이콘
    private static Sprite ActualSprite(ItemPickup p)
    {
        SpriteRenderer sr = p.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null) return sr.sprite;
        return p.itemData.icon;
    }


    private void Select(Entry e)
    {
        // 이미 선택한 아이템을 다시 클릭하면 해제
        if (selected == e)
        {
            selected = null;
            MaterialMapTracker.ClearTracking();
        }
        else
        {
            selected = e;
            MaterialMapTracker.TrackItem(e.item);
        }

        UpdateSelectionVisuals();

        // 현재 스폰된 아이템 위치 즉시 갱신
        Scan();

        nextScan = Time.unscaledTime + 0.25f;
    }

    private void UpdateSelectionVisuals()
    {
        foreach (Entry x in entries)
        {
            bool on = x == selected;

            x.slotBg.color =
                on ? selectedColor : slotColor;

            x.frame.color =
                on ? Color.white : frameColor;

            x.nameText.color =
                on ? Color.white : countColor;
        }
    }



    // ───────── 목록 UI ─────────
    private void Build()
    {
        if (owner == null || owner.mapPanel == null) return;
        Canvas canvas = owner.mapPanel.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        canvas = canvas.rootCanvas;
        font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");

        // 지도 왼쪽 '스폰 아이템' 칸 안 (지도 패널 중심 기준 UI 좌표)
        listRoot = NewRect("MapItemList", owner.mapPanel.transform);
        listRoot.anchorMin = listRoot.anchorMax = new Vector2(0.5f, 0.5f);
        listRoot.pivot = new Vector2(0.5f, 0.5f);
        listRoot.sizeDelta = listAreaSize;
        listRoot.anchoredPosition = listAreaCenter;
        var grid = listRoot.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(slotSize, slotSize + 13f);
        grid.spacing = new Vector2(slotGap, slotGap);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.childAlignment = TextAnchor.UpperCenter;
        listGroup = listRoot.gameObject.AddComponent<CanvasGroup>();
        hovers = owner.mapPanel.GetComponentsInChildren<MapRegionHover>(true);

        // 스포너에 등록된 아이템은 처음부터 (0개여도) 목록에 표시
        MaterialSpawner spawner = MaterialSpawner.Instance;
        if (spawner != null)
            foreach (var rule in spawner.rules)
            {
                if (rule == null || rule.prefab == null) continue;
                ItemPickup pickup = rule.prefab.GetComponent<ItemPickup>();
                if (pickup != null && pickup.itemData != null && pickup.itemData.itemType == ItemType.Material && entries.Find(e => e.item == pickup.itemData) == null)
                    AddEntry(pickup.itemData);
            }
    }

    private void AddEntry(ItemData item)
    {
        if (listRoot == null) return;
        var e = new Entry { item = item };

        RectTransform slot = NewRect("Item_" + item.itemName, listRoot);
        slot.sizeDelta = new Vector2(slotSize, slotSize + 10f);
        e.slotBg = AddImage(slot, slotColor);
        e.slotBg.raycastTarget = true;
        slot.gameObject.AddComponent<SlotClick>().onClick = () => Select(e);

        RectTransform frame = NewRect("Frame", slot);
        frame.anchorMin = new Vector2(0f, 1f); frame.anchorMax = new Vector2(1f, 1f);
        frame.pivot = new Vector2(0.5f, 1f);
        frame.sizeDelta = new Vector2(0f, 2f);
        frame.anchoredPosition = Vector2.zero;
        e.frame = AddImage(frame, frameColor);

        RectTransform icon = NewRect("Icon", slot);
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1f);
        icon.pivot = new Vector2(0.5f, 1f);
        icon.sizeDelta = new Vector2(iconSize, iconSize);
        icon.anchoredPosition = new Vector2(0f, -4f);
        e.icon = AddImage(icon, Color.white);
        e.icon.sprite = item.icon;
        e.icon.preserveAspect = true;

        e.countText = Label(slot, "×0", 9f, new Vector2(1f, 1f), new Vector2(-1f, -1f), TextAlignmentOptions.TopRight);
        e.nameText = Label(slot, item.itemName, 8f, new Vector2(0.5f, 0f), new Vector2(0f, 2f), TextAlignmentOptions.Bottom);
        e.nameText.color = countColor;

        entries.Add(e);
    }

    private TextMeshProUGUI Label(RectTransform parent, string text, float size, Vector2 anchor, Vector2 pos, TextAlignmentOptions align)
    {
        RectTransform rt = NewRect("Text", parent);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.sizeDelta = new Vector2(slotSize + 6f, 12f);
        rt.anchoredPosition = pos;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    private Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)));
            }
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return glowSprite;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static Image AddImage(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;   // 구역 마우스오버(MapRegionHover)를 가리지 않게
        return img;
    }

    private void OnDestroy()
    {
        if (listRoot != null) Destroy(listRoot.gameObject);
    }

    // 목록 칸 클릭 처리
    private class SlotClick : MonoBehaviour, IPointerClickHandler
    {
        public System.Action onClick;
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) onClick?.Invoke();
        }
    }
}
