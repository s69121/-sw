using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// M 지도에서 위치를 찍으면 그곳에 핀을 꽂고, 플레이어 옆에 그쪽을 가리키는 흰 화살표를 띄움 (자동 이동 없음).
//   - 찍기   : M 지도의 지도 그림 위를 좌클릭 → 핀 (핀은 1개, 새로 찍으면 이전 핀은 사라짐)
//   - 지우기 : 핀 근처를 다시 좌클릭 / 지도 위 우클릭 / 핀 근처(arriveRadius 칸)에 도착하면 자동으로
//   - 표시   : M 지도 핀 + 미니맵 핀(미니맵 밖이면 가장자리) + 플레이어 옆 흰 화살표
//              (퀘스트 화살표는 하늘색, 설계도 신호는 금색, 플레이어는 흰 점이라 모양을 다르게: 흰 마름모 + 진한 테두리)
// MapBlueprintOverlay가 처음 지도를 열 때 자동으로 붙여 줌. 지도가 열려 있는 동안 MapRefresh가 매 프레임 호출됨.
[DisallowMultipleComponent]
public sealed class MapWaypoint : MonoBehaviour
{
    private static readonly Color PinColor = new Color(0.97f, 0.98f, 1f, 1f);
    private static readonly Color PinEdge = new Color(0.04f, 0.08f, 0.16f, 1f);

    private const float MapPinWidth = 18f;        // M 지도 압정 크기 (지도 패널 기준, 세로는 그림 비율대로)
    private const float MiniPinSize = 9f;         // 미니맵 핀 크기
    private const float ClearClickRadius = 3f;    // 핀에서 이 거리(칸) 안을 다시 클릭하면 지움
    private const float ArriveRadius = 2.5f;      // 핀에서 이 거리(칸) 안에 도착하면 자동으로 지움
    private const float ArrowDistance = 64f;      // 플레이어에서 화살표까지 거리 (화면 px, 1280x720 기준)
    private const float ArrowPadding = 24f;

    public static bool HasWaypoint => instance != null && instance.hasPoint;
    public static Vector2 Point => instance != null ? instance.point : default;

    private static MapWaypoint instance;
    private bool hasPoint;
    private Vector2 point;
    private float setTime = -10f;

    private MapUIManager ui;
    private RectTransform mapPin, miniPin, arrow;
    private Canvas arrowCanvas;
    private Transform player;
    private HUDMiniMap minimap;
    private static Sprite diamond;

    private void Awake() => instance = this;

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (arrowCanvas != null) Destroy(arrowCanvas.gameObject);
        if (miniPin != null) Destroy(miniPin.gameObject);
    }

    // ───── 지도가 열려 있는 동안: 클릭 처리 + 지도 핀 ─────
    public void MapRefresh(MapUIManager mapUI)
    {
        ui = mapUI;
        if (ui == null || ui.mapPanel == null) return;
        Mouse mouse = Mouse.current;
        if (mouse != null && TryMouseOnMap(mouse.position.ReadValue(), out Vector2 world))
        {
            if (mouse.rightButton.wasPressedThisFrame) Clear();
            else if (mouse.leftButton.wasPressedThisFrame)
            {
                if (hasPoint && (world - point).sqrMagnitude <= ClearClickRadius * ClearClickRadius) Clear();
                else Set(world);
            }
        }

        if (!hasPoint)
        {
            if (mapPin != null) mapPin.gameObject.SetActive(false);
            return;
        }
        if (mapPin == null) mapPin = MakePushpin("Waypoint Pin", ui.mapPanel.transform);
        mapPin.gameObject.SetActive(true);
        // 압정 바늘 끝이 찍은 위치에 오도록 (피벗 = 바늘 끝). 꽂을 때 위에서 툭 떨어지는 연출
        float drop = Mathf.Clamp01(1f - (Time.unscaledTime - setTime) / 0.18f);
        mapPin.anchoredPosition = ui.WorldToMapUI(point) + new Vector2(0f, drop * drop * 14f);
        mapPin.SetAsLastSibling();
    }

    public void Set(Vector2 world)
    {
        CityMap map = CityMap.Instance;
        if (map != null)
        {
            Rect b = map.Bounds;
            world = new Vector2(Mathf.Clamp(world.x, b.xMin, b.xMax), Mathf.Clamp(world.y, b.yMin, b.yMax));
        }
        point = world;
        hasPoint = true;
        setTime = Time.unscaledTime;
        AudioManager.Instance?.PlayItemPickup();
    }

    public void Clear() => hasPoint = false;

    // 마우스가 M 지도의 지도 그림 위에 있으면 그 월드 좌표
    private bool TryMouseOnMap(Vector2 screen, out Vector2 world)
    {
        world = default;
        CityMap map = CityMap.Instance;
        var panel = ui.mapPanel.transform as RectTransform;
        if (map == null || panel == null) return false;

        Canvas canvas = panel.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, cam, out Vector2 local)) return false;

        // 지도 패널 중심 기준 좌표 (WorldToMapUI와 같은 기준)
        Vector2 ui2 = local - panel.rect.center;
        Vector2 n = (ui2 - ui.mapAreaCenter);
        n = new Vector2(n.x / ui.mapAreaSize.x, n.y / ui.mapAreaSize.y);
        if (Mathf.Abs(n.x) > 0.5f || Mathf.Abs(n.y) > 0.5f) return false;   // 지도 그림 밖 (아이템 목록·안내 칸 등)

        Rect b = map.Bounds;
        world = b.center + Vector2.Scale(n, b.size);
        return true;
    }

    // ───── 매 프레임: 도착 검사 + 플레이어 옆 화살표 + 미니맵 핀 ─────
    private void LateUpdate()
    {
        if (player == null)
        {
            GameObject go = GameObject.FindWithTag("Player");
            player = go != null ? go.transform : null;
        }

        if (hasPoint && player != null && !PauseManager.IsPaused &&
            ((Vector2)player.position - point).sqrMagnitude <= ArriveRadius * ArriveRadius)
            Clear();

        UpdateArrow();
        UpdateMiniPin();
    }

    private void UpdateArrow()
    {
        bool mapOpen = ui != null && ui.IsMapOpen;
        Camera camera = Camera.main;
        bool show = hasPoint && player != null && camera != null && !mapOpen && !BossEntranceSequence.IsPlaying;
        if (!show)
        {
            if (arrow != null) arrow.gameObject.SetActive(false);
            return;
        }
        if (arrow == null) BuildArrow();

        var canvasRect = (RectTransform)arrowCanvas.transform;
        Vector3 playerScreen = camera.WorldToScreenPoint(player.position);
        Vector3 targetScreen = camera.WorldToScreenPoint(new Vector3(point.x, point.y, player.position.z));
        Vector2 dir = targetScreen - playerScreen;
        if (playerScreen.z <= 0f || dir.sqrMagnitude < 0.01f ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, playerScreen, null, out Vector2 playerLocal))
        {
            arrow.gameObject.SetActive(false);
            return;
        }

        float bob = Mathf.Sin(Time.unscaledTime * 5f) * 4f;   // 살짝 앞뒤로 움직여 눈에 띄게
        Vector2 pos = playerLocal + dir.normalized * (ArrowDistance + bob);
        Rect r = canvasRect.rect;
        pos.x = Mathf.Clamp(pos.x, r.xMin + ArrowPadding, r.xMax - ArrowPadding);
        pos.y = Mathf.Clamp(pos.y, r.yMin + ArrowPadding, r.yMax - ArrowPadding);
        arrow.localPosition = pos;
        arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        arrow.gameObject.SetActive(true);
    }

    private void UpdateMiniPin()
    {
        if (minimap == null) minimap = FindAnyObjectByType<HUDMiniMap>();
        RectTransform layer = minimap != null ? minimap.DotLayer : null;
        if (!hasPoint || layer == null)
        {
            if (miniPin != null) miniPin.gameObject.SetActive(false);
            return;
        }
        if (miniPin == null || miniPin.parent != layer)
        {
            if (miniPin != null) Destroy(miniPin.gameObject);
            miniPin = MakePin("Waypoint Mini Pin", layer, MiniPinSize);
        }
        miniPin.gameObject.SetActive(true);
        // 미니맵 밖이면 가장자리 안쪽에 (테두리에 반쯤 잘리지 않게)
        Vector2 pos = minimap.WorldToMiniMap(point, true);
        Vector2 half = layer.rect.size * 0.5f - Vector2.one * (MiniPinSize * 0.8f);
        miniPin.anchoredPosition = new Vector2(Mathf.Clamp(pos.x, -half.x, half.x), Mathf.Clamp(pos.y, -half.y, half.y));
        miniPin.localScale = Vector3.one * Pulse(0.2f);
        miniPin.SetAsLastSibling();
    }

    private static float Pulse(float amount) => 1f + amount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));

    // ───── 그림 ─────
    private RectTransform MakePin(string name, Transform parent, float size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);

        Image edge = rt.gameObject.AddComponent<Image>();   // 진한 테두리 (조금 큰 마름모)
        edge.sprite = Diamond();
        edge.color = PinEdge;
        edge.raycastTarget = false;

        var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<Image>();
        fill.rectTransform.SetParent(rt, false);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        float inset = Mathf.Max(1.5f, size * 0.16f);
        fill.rectTransform.offsetMin = new Vector2(inset, inset);
        fill.rectTransform.offsetMax = new Vector2(-inset, -inset);
        fill.sprite = Diamond();
        fill.color = PinColor;
        fill.raycastTarget = false;

        rt.gameObject.SetActive(false);
        return rt;
    }

    // M 지도용 압정: 흰 머리 + 회색 바늘, 피벗은 바늘 끝
    private RectTransform MakePushpin(string name, Transform parent)
    {
        Sprite sprite = Pushpin();
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        RectTransform rt = image.rectTransform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
        rt.sizeDelta = new Vector2(MapPinWidth, MapPinWidth * sprite.rect.height / sprite.rect.width);
        image.sprite = sprite;
        image.raycastTarget = false;
        rt.gameObject.SetActive(false);
        return rt;
    }

    private static Sprite pushpin;
    private static Sprite Pushpin()
    {
        if (pushpin != null) return pushpin;
        const int w = 32, h = 44;
        var head = new Color(0.97f, 0.98f, 1f);
        var headShade = new Color(0.72f, 0.78f, 0.86f);
        var shine = Color.white;
        var needle = new Color(0.68f, 0.72f, 0.78f);
        var outline = PinEdge;

        // 1) 모양 칠하기 (위에서부터: 둥근 윗머리 → 몸통 → 아래 받침 → 바늘)
        var col = new Color[w * h];
        bool[] mask = new bool[w * h];
        void Put(int x, int y, Color c) { if (x >= 0 && x < w && y >= 0 && y < h) { col[y * w + x] = c; mask[y * w + x] = true; } }
        bool InEllipse(float x, float y, float cx, float cy, float rx, float ry) => Sq((x - cx) / rx) + Sq((y - cy) / ry) <= 1f;

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                // 바늘 (아래 끝이 찍은 위치)
                if (py < 18f && Mathf.Abs(px - 16f) <= 1.2f - (18f - py) * 0.035f) Put(x, y, needle);
                // 아래 받침 (넓고 납작)
                if (InEllipse(px, py, 16f, 19f, 11f, 3.2f)) Put(x, y, px < 16f ? head : headShade);
                // 몸통
                if (py >= 19f && py <= 31f && Mathf.Abs(px - 16f) <= 5.5f) Put(x, y, px < 14f ? head : headShade);
                // 둥근 윗머리
                if (InEllipse(px, py, 16f, 33f, 11f, 6.5f)) Put(x, y, px + (py - 33f) * 0.6f < 17f ? head : headShade);
                // 반짝이
                if (InEllipse(px, py, 12f, 35f, 2.6f, 1.6f)) Put(x, y, shine);
            }

        // 2) 바깥 테두리 (모양 바로 바깥 1칸을 진하게)
        var outlined = (Color[])col.Clone();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (mask[y * w + x]) continue;
                bool edge = false;
                for (int dy = -1; dy <= 1 && !edge; dy++)
                    for (int dx = -1; dx <= 1 && !edge; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        edge = nx >= 0 && nx < w && ny >= 0 && ny < h && mask[ny * w + nx];
                    }
                outlined[y * w + x] = edge ? outline : Color.clear;
            }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        tex.SetPixels(outlined);
        tex.Apply();
        pushpin = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);   // 피벗 = 바늘 끝
        return pushpin;
    }

    private static float Sq(float v) => v * v;

    // 퀘스트 화살표(하늘색 '>')와 같은 모양, 흰색
    private void BuildArrow()
    {
        arrowCanvas = ScreenKit.CreateCanvas("Waypoint Arrow", 390);
        arrow = new GameObject("Waypoint Direction Arrow", typeof(RectTransform)).GetComponent<RectTransform>();
        arrow.SetParent(arrowCanvas.transform, false);
        AddStroke(7f, -45f);
        AddStroke(-7f, 45f);
        arrow.gameObject.SetActive(false);
    }

    private void AddStroke(float y, float angle)
    {
        var stroke = new GameObject("Arrow Stroke", typeof(RectTransform), typeof(Image), typeof(Outline));
        var image = stroke.GetComponent<Image>();
        image.rectTransform.SetParent(arrow, false);
        image.rectTransform.sizeDelta = new Vector2(19f, 4.5f);
        image.rectTransform.anchoredPosition = new Vector2(1f, y * 0.85f);
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        image.color = PinColor;
        image.raycastTarget = false;
        var outline = stroke.GetComponent<Outline>();
        outline.effectColor = PinEdge;
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static Sprite Diamond()
    {
        if (diamond != null) return diamond;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float c = s * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Abs(x + 0.5f - c) + Mathf.Abs(y + 0.5f - c);   // 마름모 거리
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(c - d)));
            }
        tex.Apply();
        diamond = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return diamond;
    }
}
