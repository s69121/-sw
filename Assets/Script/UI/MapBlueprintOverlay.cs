using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// M 지도에 '아직 줍지 않은 설계도'가 있는 곳을 금색 지도 핀으로 표시함. MapUIManager가 지도가 열려 있는 동안 매 프레임 Refresh 호출.
//   - 금색 = 설계도 (미니맵·튜토리얼 TIP의 '금색으로 반짝이는 것이 설계도'와 같은 신호). 핀 안에는 공통 "신호" 기호 ((•))
//   - 설계도가 구역(공장·연구소 등) 안에 있으면: 그 구역 오른쪽 위 모서리에 핀 (정확한 위치는 숨김 → 들어가서 찾기)
//   - 구역 밖(길거리 등, 보스가 떨어뜨린 설계도 포함)에 있으면: 핀 끝이 정확한 위치를 가리킴
//   - 칠·글자 없이 핀만. 3초에 한 번 살짝 반짝임. 뜻은 오른쪽 '안내' 칸 아래 범례로 알려 주고, 처음 지도를 열 때 범례를 한 번 반짝임
//     어떤 설계도인지는 보여 주지 않음 → 가까이 가면 미니맵에 실제 설계도 그림이 보이고, 주워야 정체를 앎
//     (설계도 그림이 바뀌어도 지도는 영향 없음)
//   - 설계도를 주우면 다음 갱신 때 핀이 사라짐 (지도 그림은 건드리지 않고 위에 덮기만 함)
[DisallowMultipleComponent]
public sealed class MapBlueprintOverlay : MonoBehaviour
{
    private static readonly Color Gold = new Color(1f, 0.78f, 0.25f, 1f);
    private static readonly Color GoldBright = new Color(1f, 0.95f, 0.65f, 1f);
    private static readonly Color Dark = new Color(0.04f, 0.08f, 0.16f, 1f);
    private static readonly Color LegendText = new Color(0.84f, 0.89f, 0.94f, 1f);   // '안내' 칸 글자와 같은 밝은 회백색

    private const float PinWidth = 22f;
    private const float PinHeight = PinWidth * 80f / 64f;      // 핀 그림 비율 (64 x 80)
    private const float HeadCenterY = PinHeight * 48f / 80f;   // 핀 머리(원) 중심 높이
    private const float ShineEvery = 3f;                       // 몇 초마다 반짝일지
    private const float ShineLength = 0.4f;
    private const float LegendFlashSeconds = 2.2f;
    // 범례: '안내' 칸 제목줄 오른쪽 빈 자리 ("ⓘ 안내" 옆). 지도 패널 기준
    private static readonly Vector2 LegendPosition = new Vector2(343f, 128f);
    private const float LegendWidth = 80f;
    private const float LegendPinScale = 0.62f;   // 안내 칸 아이콘 크기에 맞게 작은 핀
    private const float LegendTextLeft = 18f;     // 범례 왼쪽 끝에서 글자 시작까지
    private const float LegendFontSize = 9.5f;

    private readonly List<RectTransform> zonePins = new List<RectTransform>();     // CityMap.zones 순서와 같음
    private readonly List<RectTransform> streetPins = new List<RectTransform>();
    private readonly Dictionary<int, ItemData> zoneBlueprint = new Dictionary<int, ItemData>();
    private readonly List<ItemPickup> outside = new List<ItemPickup>();
    private Sprite pinSprite, circleSprite, signalSprite;
    private RectTransform legend;
    private TextMeshProUGUI legendLabel;
    private float legendFlashUntil = -1f;
    private bool legendFlashed;

    public void Refresh(MapUIManager ui)
    {
        CityMap map = CityMap.Instance;
        if (ui == null || ui.mapPanel == null || map == null) return;

        // 1) 남아 있는 설계도가 어느 구역에 있는지
        zoneBlueprint.Clear();
        outside.Clear();
        ItemData any = null;
        foreach (ItemPickup p in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
        {
            if (p == null || p.amount <= 0 || p.itemData == null || p.itemData.itemType != ItemType.Tower) continue;
            if (any == null) any = p.itemData;
            int zone = SmallestZoneAt(map, p.transform.position);
            if (zone >= 0) { if (!zoneBlueprint.ContainsKey(zone)) zoneBlueprint[zone] = p.itemData; }
            else outside.Add(p);
        }

        // 3초에 한 번 잠깐 반짝 (0 → 1 → 0)
        float t = Mathf.Repeat(Time.unscaledTime, ShineEvery);
        float shine = t < ShineLength ? Mathf.Sin(t / ShineLength * Mathf.PI) : 0f;

        // 2) 구역 안: 구역 오른쪽 위 모서리 안쪽에 핀
        for (int i = 0; i < map.zones.Count; i++)
        {
            bool show = zoneBlueprint.TryGetValue(i, out ItemData bp);
            if (!show && i >= zonePins.Count) continue;
            RectTransform pin = Pin(ui, zonePins, i);
            if (pin.gameObject.activeSelf != show) pin.gameObject.SetActive(show);
            if (!show) continue;
            Rect r = map.zones[i].rect;
            Vector2 corner = ui.WorldToMapUI(new Vector2(r.xMax, r.yMax));
            Place(pin, corner + new Vector2(-PinWidth * 0.5f - 2f, -PinHeight - 2f), shine);
        }

        // 3) 구역 밖: 핀 끝이 정확한 위치를 가리킴
        for (int i = 0; i < Mathf.Max(outside.Count, streetPins.Count); i++)
        {
            bool show = i < outside.Count;
            if (!show) { streetPins[i].gameObject.SetActive(false); continue; }
            RectTransform pin = Pin(ui, streetPins, i);
            pin.gameObject.SetActive(true);
            Place(pin, ui.WorldToMapUI(outside[i].transform.position), shine);
        }

        // 4) 범례: 표시할 설계도가 있을 때만. 처음 보일 때 한 번 반짝
        UpdateLegend(ui, any);
    }

    private static void Place(RectTransform pin, Vector2 tip, float shine)
    {
        pin.anchoredPosition = tip;
        pin.localScale = Vector3.one * (1f + 0.12f * shine);
        pin.GetComponent<Image>().color = Color.Lerp(Gold, GoldBright, shine);
        pin.SetAsLastSibling();
    }

    // 위치를 포함하는 구역 중 가장 작은 것 (예: 경찰서 안의 감옥). 없으면 -1
    private static int SmallestZoneAt(CityMap map, Vector2 pos)
    {
        int best = -1;
        float bestArea = float.MaxValue;
        for (int i = 0; i < map.zones.Count; i++)
        {
            Rect r = map.zones[i].rect;
            if (!r.Contains(pos)) continue;
            float area = r.width * r.height;
            if (area < bestArea) { bestArea = area; best = i; }
        }
        return best;
    }

    // 핀: 금색 핀 몸통(루트) / 0: 어두운 원 / 1: 신호 기호. 피벗은 핀 끝(아래 가운데)
    private RectTransform Pin(MapUIManager ui, List<RectTransform> pool, int index)
    {
        while (pool.Count <= index)
        {
            var rt = new GameObject("Blueprint Pin", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(ui.mapPanel.transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(PinWidth, PinHeight);
            Image body = rt.gameObject.AddComponent<Image>();
            body.sprite = PinSprite();
            body.color = Gold;
            body.raycastTarget = false;
            var edge = rt.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(Dark.r, Dark.g, Dark.b, 0.85f);
            edge.effectDistance = new Vector2(1f, -1f);

            AddChild(rt, "Hole", CircleSprite(), Dark, PinWidth * 0.74f, false);
            AddChild(rt, "Signal", SignalSprite(), Gold, PinWidth * 0.62f, true);
            rt.gameObject.SetActive(false);
            pool.Add(rt);
        }
        return pool[index];
    }

    private static Image AddChild(RectTransform parent, string name, Sprite sprite, Color color, float size, bool keepAspect)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        img.rectTransform.anchoredPosition = new Vector2(0f, HeadCenterY);
        img.rectTransform.sizeDelta = new Vector2(size, size);
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = keepAspect;
        img.raycastTarget = false;
        return img;
    }

    private void UpdateLegend(MapUIManager ui, ItemData sample)
    {
        bool show = sample != null;
        if (legend == null)
        {
            if (!show) return;
            legend = new GameObject("Blueprint Legend", typeof(RectTransform)).GetComponent<RectTransform>();
            legend.SetParent(ui.mapPanel.transform, false);
            legend.anchorMin = legend.anchorMax = new Vector2(0.5f, 0.5f);
            legend.pivot = new Vector2(0.5f, 0.5f);
            legend.sizeDelta = new Vector2(LegendWidth, PinHeight * LegendPinScale);
            legend.anchoredPosition = LegendPosition;

            // 지도와 똑같은 금색 핀을 작게 (안내 칸의 다른 아이콘과 같은 크기)
            var pinHolder = new GameObject("Pin Slot", typeof(RectTransform)).GetComponent<RectTransform>();
            pinHolder.SetParent(legend, false);
            pinHolder.anchorMin = pinHolder.anchorMax = new Vector2(0f, 0f);
            pinHolder.pivot = new Vector2(0f, 0f);
            pinHolder.sizeDelta = Vector2.zero;
            pinHolder.localScale = Vector3.one * LegendPinScale;
            var temp = new List<RectTransform>();
            RectTransform pin = Pin(ui, temp, 0);
            pin.SetParent(pinHolder, false);
            pin.anchorMin = pin.anchorMax = new Vector2(0f, 0f);
            pin.pivot = new Vector2(0f, 0f);
            pin.anchoredPosition = Vector2.zero;
            pin.gameObject.SetActive(true);

            legendLabel = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            legendLabel.rectTransform.SetParent(legend, false);
            legendLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            legendLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            legendLabel.rectTransform.offsetMin = new Vector2(LegendTextLeft, 0f);
            legendLabel.rectTransform.offsetMax = Vector2.zero;
            KoreanUIFont.Apply(legendLabel);
            legendLabel.text = "설계도 신호";
            legendLabel.fontSize = LegendFontSize;
            legendLabel.color = LegendText;
            legendLabel.alignment = TextAlignmentOptions.MidlineLeft;
            legendLabel.raycastTarget = false;
        }
        if (legend.gameObject.activeSelf != show) legend.gameObject.SetActive(show);
        if (!show) return;

        legend.SetAsLastSibling();

        // 튜토리얼 '지도에서 아이템 확인하기' 퀘스트 중: 범례를 계속 반짝이며 금빛을 깔아 "금색 핀 = 설계도"를 알려 줌.
        // 목록을 눌러 퀘스트가 끝나도 이번에 연 지도를 닫을 때까지는 계속 (바로 눌러도 범례를 볼 수 있게)
        if (TutorialMapQuestActive())
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * 0.9f);
            legend.localScale = Vector3.one * (1f + 0.12f * k);
            legendLabel.color = Color.Lerp(LegendText, GoldBright, 0.4f + 0.6f * k);
            LegendGlow().enabled = true;
            legendGlow.color = new Color(Gold.r, Gold.g, Gold.b, 0.12f + 0.28f * k);
            return;
        }
        if (legendGlow != null) legendGlow.enabled = false;

        // 처음 지도를 열었을 때 한 번만: 범례를 반짝여 눈이 가게
        if (!legendFlashed) { legendFlashed = true; legendFlashUntil = Time.unscaledTime + LegendFlashSeconds; }
        float left = legendFlashUntil - Time.unscaledTime;
        if (left > 0f)
        {
            float k = 0.5f + 0.5f * Mathf.Sin((LegendFlashSeconds - left) * Mathf.PI * 2f * 1.5f - Mathf.PI * 0.5f);
            legend.localScale = Vector3.one * (1f + 0.05f * k);   // 안내 칸 안이라 살짝만
            legendLabel.color = Color.Lerp(LegendText, GoldBright, k);
        }
        else
        {
            legend.localScale = Vector3.one;
            legendLabel.color = LegendText;
        }
    }

    // ---------- 튜토리얼 강조 ----------
    private Image legendGlow;
    private bool mapQuestFlash;
    private float lastRefresh = -1f;

    // '지도에서 아이템 확인하기' 퀘스트 중에 연 지도인지. 지도가 닫히면(Refresh가 멈추면) 초기화
    private bool TutorialMapQuestActive()
    {
        if (Time.unscaledTime - lastRefresh > 0.25f) mapQuestFlash = false;   // 지도를 닫았다 다시 엶
        lastRefresh = Time.unscaledTime;
        QuestDefinition quest = QuestManager.Instance != null ? QuestManager.Instance.CurrentQuest : null;
        if (quest != null && quest.type == QuestType.OpenMap && quest.tutorialOnly) mapQuestFlash = true;
        return mapQuestFlash;
    }

    // 범례 뒤에 까는 부드러운 금빛
    private Image LegendGlow()
    {
        if (legendGlow != null) return legendGlow;
        var rt = new GameObject("Tutorial Glow", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(legend, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-8f, -6f);
        rt.offsetMax = new Vector2(-12f, 6f);   // 오른쪽은 안내 칸 테두리를 넘지 않게 안쪽으로
        legendGlow = rt.gameObject.AddComponent<Image>();
        legendGlow.sprite = SoftRectSprite();
        legendGlow.type = Image.Type.Sliced;
        legendGlow.raycastTarget = false;
        return legendGlow;
    }

    private static Sprite softRect;
    private static Sprite SoftRectSprite()
    {
        if (softRect != null) return softRect;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y)) / 12f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge) * Mathf.Clamp01(edge)));
            }
        tex.Apply();
        softRect = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
        return softRect;
    }

    // ---------- 그림 만들기 ----------
    // 지도 핀 모양 (64 x 80): 위는 원, 아래는 뾰족한 끝
    private Sprite PinSprite()
    {
        if (pinSprite != null) return pinSprite;
        const int w = 64, h = 80;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Vector2 c = new Vector2(32f, 48f);
        const float r = 30f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < 4; sy++)          // 4x4 샘플로 가장자리 부드럽게
                    for (int sx = 0; sx < 4; sx++)
                    {
                        Vector2 p = new Vector2(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f);
                        bool inCircle = (p - c).sqrMagnitude <= r * r;
                        bool inTail = p.y >= 1f && p.y <= c.y && Mathf.Abs(p.x - c.x) <= (p.y - 1f) / (c.y - 1f) * 22f;
                        if (inCircle || inTail) inside++;
                    }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, inside / 16f));
            }
        tex.Apply();
        pinSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);
        return pinSprite;
    }

    // 신호 기호 ((•)): 가운데 점 + 좌우로 물결 두 줄 (금색 한 가지 색, 핀 안에만)
    private Sprite SignalSprite()
    {
        if (signalSprite != null) return signalSprite;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < 4; sy++)          // 4x4 샘플로 가장자리 부드럽게
                    for (int sx = 0; sx < 4; sx++)
                    {
                        Vector2 p = new Vector2(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f) - c;
                        float d = p.magnitude;
                        // 좌우 물결: 수평에서 ±48도 안쪽만
                        float ang = Mathf.Abs(Mathf.Atan2(p.y, Mathf.Abs(p.x))) * Mathf.Rad2Deg;
                        bool side = ang <= 48f;
                        bool dot = d <= 7.5f;
                        bool wave1 = side && d >= 14f && d <= 19.5f;
                        bool wave2 = side && d >= 25f && d <= 30.5f;
                        if (dot || wave1 || wave2) inside++;
                    }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, inside / 16f));
            }
        tex.Apply();
        signalSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return signalSprite;
    }

    private Sprite CircleSprite()
    {
        if (circleSprite != null) return circleSprite;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float rr = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(rr, rr));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(rr - d)));
            }
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return circleSprite;
    }
}
