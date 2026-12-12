using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// M 지도에서 포탈 구역(경찰서·공장·연구소)의 위험도를 빨간 해골 개수로 보여 줌.
//   - 해골 수 = QuestManager '포탈 목록'의 '위험도 (해골 수)'  (기본: 연구소 3 / 공장 2 / 경찰서 1)
//   - 건물 위쪽 테두리 바로 위 가운데에 작은 어두운 띠 + 해골
//   - 포탈을 안정화하면 사라짐
// MapBlueprintOverlay.Refresh에서 지도가 열려 있는 동안 매 프레임 호출됨.
[DisallowMultipleComponent]
public sealed class MapDangerOverlay : MonoBehaviour
{
    private static readonly Color SkullColor = new Color(1f, 0.27f, 0.22f, 1f);
    private static readonly Color BackColor = new Color(0.1f, 0.02f, 0.03f, 0.88f);
    private static readonly Color EdgeColor = new Color(1f, 0.27f, 0.22f, 0.75f);

    private const float SkullSize = 13f;
    private const float Spacing = 2f;
    private const float Padding = 3f;
    private const float Lift = 2f;   // 건물 위 테두리에서 띄우는 거리(px)

    private readonly Dictionary<QuestManager.PortalQuest, RectTransform> badges = new Dictionary<QuestManager.PortalQuest, RectTransform>();
    private Sprite skullSprite, boxSprite;

    public void Refresh(MapUIManager ui)
    {
        QuestManager qm = QuestManager.Instance;
        CityMap map = CityMap.Instance;
        if (ui == null || ui.mapPanel == null || qm == null || map == null) return;

        foreach (QuestManager.PortalQuest portal in qm.Portals)
        {
            if (portal == null) continue;
            CityMap.Zone zone = map.zones.Find(z => z != null && z.name == portal.zoneName);
            bool show = zone != null && portal.danger > 0 && !qm.IsPortalCaptured(portal.zoneName);

            badges.TryGetValue(portal, out RectTransform badge);
            if (!show)
            {
                if (badge != null && badge.gameObject.activeSelf) badge.gameObject.SetActive(false);
                continue;
            }
            if (badge == null || badge.childCount != portal.danger)
            {
                if (badge != null) Destroy(badge.gameObject);
                badge = BuildBadge(ui, portal.danger);
                badges[portal] = badge;
            }
            if (!badge.gameObject.activeSelf) badge.gameObject.SetActive(true);
            badge.anchoredPosition = ui.WorldToMapUI(new Vector2(zone.rect.center.x, zone.rect.yMax)) + new Vector2(0f, Lift);
            badge.SetAsLastSibling();
        }

        UpdatePortalMarkers(ui, qm);
        UpdateStabilizeList(ui, qm);
    }

    // ───── 포탈 위치: 보라·빨강 소용돌이 고리 (포탈이 부서지거나 안정화하면 사라짐) ─────
    private const float PortalMarkerSize = 22f;
    private static readonly Color PortalColor = new Color(0.86f, 0.36f, 1f, 1f);
    private readonly Dictionary<QuestManager.PortalQuest, Image> portalMarkers = new Dictionary<QuestManager.PortalQuest, Image>();
    private Sprite portalSprite;

    private void UpdatePortalMarkers(MapUIManager ui, QuestManager qm)
    {
        float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
        foreach (QuestManager.PortalQuest portal in qm.Portals)
        {
            if (portal == null) continue;
            Transform target = qm.PortalTransform(portal);
            bool show = target != null && qm.IsPortalStanding(portal.zoneName);
            portalMarkers.TryGetValue(portal, out Image marker);
            if (!show)
            {
                if (marker != null && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
                continue;
            }
            if (marker == null)
            {
                marker = new GameObject("Portal Marker " + portal.zoneName, typeof(RectTransform)).AddComponent<Image>();
                marker.rectTransform.SetParent(ui.mapPanel.transform, false);
                marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                marker.sprite = PortalSprite();
                marker.raycastTarget = false;
                var outline = marker.gameObject.AddComponent<Outline>();   // 설계도 핀·건물 위에서도 잘 보이게
                outline.effectColor = new Color(0.08f, 0f, 0.1f, 0.95f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                portalMarkers[portal] = marker;
            }
            if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
            marker.rectTransform.anchoredPosition = ui.WorldToMapUI(target.position);
            marker.rectTransform.sizeDelta = Vector2.one * PortalMarkerSize * Mathf.Lerp(0.92f, 1.12f, beat);
            marker.rectTransform.localEulerAngles = new Vector3(0f, 0f, -Time.unscaledTime * 60f);
            marker.color = Color.Lerp(PortalColor, new Color(1f, 0.35f, 0.3f, 1f), beat * 0.6f);
            marker.rectTransform.SetAsLastSibling();
        }
    }

    // 11 x 11 픽셀 소용돌이 고리 (흰색, Image 색으로 칠함)
    private Sprite PortalSprite()
    {
        if (portalSprite != null) return portalSprite;
        string[] rows =
        {
            "...XXXXX...",
            "..XX...XXX.",
            ".XX......XX",
            "XX..XXX...X",
            "X..XX.XX..X",
            "X..X...X..X",
            "X..XX..X..X",
            "X...XXX..XX",
            "XX......XX.",
            ".XXX...XX..",
            "...XXXXX...",
        };
        int size = rows.Length;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, size - 1 - y, rows[y][x] == 'X' ? Color.white : Color.clear);
        tex.Apply();
        portalSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return portalSprite;
    }

    // ───── 포탈 안정화 목록: 오른쪽 '안내' 칸 바로 아래 ─────
    //   포탈 안정화  1/3
    //   ■ 1개  중간보스 소환 봉인     (안정화한 만큼 초록 체크)
    //   □ 2개  흡혈 봉인
    //   □ 3개  방어막 제거
    private static readonly Vector2 ListCenter = new Vector2(289f, -54f);   // 지도 패널 기준 ('안내' 칸 아래 빈 자리)
    private const float ListWidth = 177f;
    private const float RowHeight = 13f;
    private static readonly Color MapCyan = new Color(0.35f, 0.85f, 1f, 1f);
    private static readonly Color ListBack = new Color(0.02f, 0.07f, 0.13f, 0.9f);
    private static readonly Color DoneGreen = new Color(0.49f, 0.99f, 0.54f, 1f);
    private static readonly Color TodoText = new Color(0.84f, 0.89f, 0.94f, 1f);

    private RectTransform list;
    private TMPro.TextMeshProUGUI listTitle;
    private readonly List<(Image box, TMPro.TextMeshProUGUI label)> rows = new List<(Image, TMPro.TextMeshProUGUI)>();
    private string listShown;

    private void UpdateStabilizeList(MapUIManager ui, QuestManager qm)
    {
        IReadOnlyList<string> effects = qm.StabilizeEffects;
        if (effects.Count == 0) { if (list != null) list.gameObject.SetActive(false); return; }

        int done = qm.StabilizedCount;
        string key = done + "|" + string.Join("|", effects);
        if (list == null || rows.Count != effects.Count) BuildList(ui, effects.Count);
        if (!list.gameObject.activeSelf) list.gameObject.SetActive(true);
        list.SetAsLastSibling();
        if (key == listShown) return;
        listShown = key;

        listTitle.text = $"포탈 안정화  <color=#ffffff>{done}/{qm.StabilizeTotal}</color>";
        for (int i = 0; i < rows.Count; i++)
        {
            bool isDone = i < done;
            rows[i].box.color = isDone ? DoneGreen : new Color(0.02f, 0.07f, 0.13f, 1f);
            rows[i].label.color = isDone ? DoneGreen : TodoText;
            rows[i].label.text = $"{i + 1}개  마왕 {effects[i]}";
        }
    }

    private void BuildList(MapUIManager ui, int count)
    {
        if (list != null) Destroy(list.gameObject);
        rows.Clear();
        listShown = null;

        float height = 6f + 14f + count * RowHeight + 5f;
        list = new GameObject("Stabilize List", typeof(RectTransform)).GetComponent<RectTransform>();
        list.SetParent(ui.mapPanel.transform, false);
        list.anchorMin = list.anchorMax = new Vector2(0.5f, 0.5f);
        list.pivot = new Vector2(0.5f, 1f);
        list.sizeDelta = new Vector2(ListWidth, height);
        list.anchoredPosition = ListCenter + new Vector2(0f, height * 0.5f);

        Image back = list.gameObject.AddComponent<Image>();
        back.sprite = BoxSprite();
        back.type = Image.Type.Sliced;
        back.color = ListBack;
        back.raycastTarget = false;
        var edge = list.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(MapCyan.r, MapCyan.g, MapCyan.b, 0.8f);
        edge.effectDistance = new Vector2(1f, -1f);

        listTitle = Label(list, new Vector2(7f, -5f), ListWidth - 14f, 10f, MapCyan);

        for (int i = 0; i < count; i++)
        {
            float y = -5f - 15f - i * RowHeight;
            // 체크 칸: 하늘색 테두리 + 안쪽 (안정화하면 초록으로 채움)
            var frame = new GameObject("Check", typeof(RectTransform)).AddComponent<Image>();
            frame.rectTransform.SetParent(list, false);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0f, 1f);
            frame.rectTransform.pivot = new Vector2(0f, 1f);
            frame.rectTransform.sizeDelta = new Vector2(8f, 8f);
            frame.rectTransform.anchoredPosition = new Vector2(9f, y - 2f);
            frame.sprite = BoxSprite();
            frame.color = MapCyan;
            frame.raycastTarget = false;

            var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
            fill.rectTransform.SetParent(frame.rectTransform, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(1.2f, 1.2f);
            fill.rectTransform.offsetMax = new Vector2(-1.2f, -1.2f);
            fill.sprite = BoxSprite();
            fill.raycastTarget = false;

            TMPro.TextMeshProUGUI label = Label(list, new Vector2(21f, y), ListWidth - 28f, 8.5f, TodoText);
            rows.Add((fill, label));
        }
    }

    private static TMPro.TextMeshProUGUI Label(RectTransform parent, Vector2 topLeft, float width, float size, Color color)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
        t.rectTransform.SetParent(parent, false);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 1f);
        t.rectTransform.pivot = new Vector2(0f, 1f);
        t.rectTransform.sizeDelta = new Vector2(width, size + 4f);
        t.rectTransform.anchoredPosition = topLeft;
        KoreanUIFont.Apply(t);
        t.fontSize = size;
        t.color = color;
        t.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
        t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        t.overflowMode = TMPro.TextOverflowModes.Overflow;   // Ellipsis는 줄 높이가 조금만 넘쳐도 글자를 통째로 숨김
        t.raycastTarget = false;
        return t;
    }

    private RectTransform BuildBadge(MapUIManager ui, int count)
    {
        var rt = new GameObject("Danger Badge", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ui.mapPanel.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0f);   // 띠 아래 가운데가 건물 위 테두리에 붙음
        rt.sizeDelta = new Vector2(Padding * 2f + count * SkullSize + (count - 1) * Spacing, SkullSize + Padding * 2f);

        Image back = rt.gameObject.AddComponent<Image>();
        back.sprite = BoxSprite();
        back.type = Image.Type.Sliced;
        back.color = BackColor;
        back.raycastTarget = false;
        var edge = rt.gameObject.AddComponent<Outline>();
        edge.effectColor = EdgeColor;
        edge.effectDistance = new Vector2(1f, -1f);

        for (int i = 0; i < count; i++)
        {
            var img = new GameObject("Skull", typeof(RectTransform)).AddComponent<Image>();
            img.rectTransform.SetParent(rt, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            img.rectTransform.pivot = new Vector2(0f, 0.5f);
            img.rectTransform.sizeDelta = new Vector2(SkullSize, SkullSize);
            img.rectTransform.anchoredPosition = new Vector2(Padding + i * (SkullSize + Spacing), 0f);
            img.sprite = SkullSprite();
            img.color = SkullColor;
            img.raycastTarget = false;
        }
        return rt;
    }

    // 9 x 9 픽셀 해골 (흰색, Image 색으로 빨갛게)
    private Sprite SkullSprite()
    {
        if (skullSprite != null) return skullSprite;
        string[] rows =
        {
            ".XXXXXXX.",
            "XXXXXXXXX",
            "XX..X..XX",
            "XX..X..XX",
            "XXXXXXXXX",
            ".XXX.XXX.",
            "..XXXXX..",
            "..X.X.X..",
            ".........",
        };
        int size = rows.Length;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, size - 1 - y, rows[y][x] == 'X' ? Color.white : Color.clear);
        tex.Apply();
        skullSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return skullSprite;
    }

    private Sprite BoxSprite()
    {
        if (boxSprite != null) return boxSprite;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        boxSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
        return boxSprite;
    }
}
