using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 미니맵(M) 위에 구역별 재료 아이콘 + 지금 떠 있는 개수를 표시
//   - 목록은 MaterialSpawner의 규칙에서 자동으로 가져옴 (구역 이름이 있는 재료만, 맵 전체 재료는 제외)
//   - 위치는 CityMap 구역 위쪽 가장자리 (MapUIManager.WorldToMapUI로 변환)
//   - MapUIManager가 지도가 열려 있는 동안 Refresh를 호출함. 씬에 따로 붙일 필요 없음
public class MiniMapItemBadges : MonoBehaviour
{
    public float iconSize = 13f;
    public float fontSize = 9f;
    public Color badgeColor = new Color(0.02f, 0.06f, 0.14f, 0.88f);
    public Color frameColor = new Color(0.3f, 0.9f, 1f, 0.8f);
    public Color countColor = new Color(0.86f, 0.96f, 1f);
    public Color emptyColor = new Color(0.45f, 0.55f, 0.62f);

    private class Entry
    {
        public ItemData item;
        public readonly List<MaterialSpawner.SpawnRule> rules = new List<MaterialSpawner.SpawnRule>();
        public TextMeshProUGUI countText;
        public Image icon;
        public int shown = -1;
    }

    private class Badge
    {
        public string zone;
        public RectTransform root;
        public readonly List<Entry> entries = new List<Entry>();
    }

    private readonly List<Badge> badges = new List<Badge>();
    private bool built;
    private TMP_FontAsset font;

    public void Refresh(MapUIManager owner)
    {
        if (!built) Build(owner);
        foreach (Badge b in badges)
        {
            b.root.SetAsLastSibling();
            foreach (Entry e in b.entries)
            {
                int count = 0;
                foreach (var rule in e.rules)
                    foreach (GameObject go in rule.alive)
                        if (go != null) count++;
                if (count == e.shown) continue;
                e.shown = count;
                e.countText.text = "×" + count;
                e.countText.color = count > 0 ? countColor : emptyColor;
                e.icon.color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
        }
    }

    private void Build(MapUIManager owner)
    {
        MaterialSpawner spawner = MaterialSpawner.Instance;
        CityMap map = CityMap.Instance;
        if (spawner == null || map == null || owner.mapPanel == null) return;
        built = true;
        font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");

        // 구역 → 재료 묶기 (같은 재료가 여러 규칙에 있으면 합산)
        var byZone = new Dictionary<string, Badge>();
        foreach (var rule in spawner.rules)
        {
            if (rule == null || rule.prefab == null || string.IsNullOrEmpty(rule.zoneName)) continue;
            ItemPickup pickup = rule.prefab.GetComponent<ItemPickup>();
            ItemData item = pickup != null ? pickup.itemData : null;
            if (item == null || item.icon == null) continue;

            if (!byZone.TryGetValue(rule.zoneName, out Badge badge))
            {
                badge = new Badge { zone = rule.zoneName };
                byZone.Add(rule.zoneName, badge);
                badges.Add(badge);
            }
            Entry entry = badge.entries.Find(x => x.item == item);
            if (entry == null) { entry = new Entry { item = item }; badge.entries.Add(entry); }
            entry.rules.Add(rule);
        }

        foreach (Badge badge in badges)
        {
            Rect zoneRect = default;
            bool found = false;
            foreach (CityMap.Zone z in map.zones)
                if (z.name == badge.zone) { zoneRect = z.rect; found = true; break; }
            if (!found) continue;
            CreateBadge(owner, badge, zoneRect.center);
        }
    }

    // 구역 건물 한가운데에 세로 목록: [아이콘] ×개수
    private void CreateBadge(MapUIManager owner, Badge badge, Vector2 worldCenter)
    {
        const float pad = 2f, rowGap = 1f, textW = 20f;
        float rowH = iconSize;
        float w = pad * 2f + iconSize + 2f + textW;
        float h = pad * 2f + badge.entries.Count * rowH + (badge.entries.Count - 1) * rowGap;

        RectTransform root = NewRect("ItemBadge_" + badge.zone, owner.mapPanel.transform);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(w, h);
        root.anchoredPosition = owner.WorldToMapUI(worldCenter);
        AddImage(root, badgeColor);
        // 얇은 시안 테두리 (위/아래)
        Edge(root, new Vector2(0f, 1f), new Vector2(1f, 1f));
        Edge(root, new Vector2(0f, 0f), new Vector2(1f, 0f));
        badge.root = root;

        float y = -pad;
        foreach (Entry e in badge.entries)
        {
            RectTransform row = NewRect("Row", root);
            row.anchorMin = new Vector2(0f, 1f); row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.sizeDelta = new Vector2(0f, rowH);
            row.anchoredPosition = new Vector2(0f, y);
            float x = pad;

            RectTransform icon = NewRect("Icon", row);
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0f, 0.5f);
            icon.sizeDelta = new Vector2(iconSize, iconSize);
            icon.anchoredPosition = new Vector2(x, 0f);
            e.icon = AddImage(icon, Color.white);
            e.icon.sprite = e.item.icon;
            e.icon.preserveAspect = true;

            RectTransform txt = NewRect("Count", row);
            txt.anchorMin = txt.anchorMax = new Vector2(0f, 0.5f);
            txt.pivot = new Vector2(0f, 0.5f);
            txt.sizeDelta = new Vector2(textW, rowH);
            txt.anchoredPosition = new Vector2(x + iconSize + 2f, 0f);
            var t = txt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = fontSize;
            t.alignment = TextAlignmentOptions.Left;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            e.countText = t;

            y -= rowH + rowGap;
        }
    }

    private void Edge(RectTransform parent, Vector2 aMin, Vector2 aMax)
    {
        RectTransform rt = NewRect("Edge", parent);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, aMin.y);
        rt.sizeDelta = new Vector2(0f, 1.5f);
        rt.anchoredPosition = Vector2.zero;
        AddImage(rt, frameColor);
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
}
