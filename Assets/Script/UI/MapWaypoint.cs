using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// M 지도에서 위치를 찍으면 그곳에 핀을 꽂고, 플레이어 옆에 그쪽을 가리키는 흰 화살표를 띄움 (자동 이동 없음).
//   - 찍기   : M 지도의 지도 그림 위를 좌클릭 → 핀 (핀은 1개, 새로 찍으면 이전 핀은 사라짐)
//   - 지우기 : 핀 근처를 다시 좌클릭 / 지도 위 우클릭 / 핀 근처(arriveRadius 칸)에 도착하면 자동으로
//   - 표시   : M 지도 핀 + 미니맵 핀(미니맵 밖이면 가장자리) + 플레이어 옆 흰 화살표
//              (퀘스트 화살표는 하늘색, 설계도 신호는 금색, 플레이어는 흰 점이라 모양을 다르게: 흰 마름모 + 진한 테두리)
//              M 지도·미니맵 모두 같은 흰 마름모. M 지도에서 꽂을 때는 고리가 퍼지는 '핑' 연출 (홀로그램 지도 스타일에 맞춤)
// MapBlueprintOverlay가 처음 지도를 열 때 자동으로 붙여 줌. 지도가 열려 있는 동안 MapRefresh가 매 프레임 호출됨.
[DisallowMultipleComponent]
public sealed class MapWaypoint : MonoBehaviour
{
    private static readonly Color PinColor = new Color(0.97f, 0.98f, 1f, 1f);
    private static readonly Color PinEdge = new Color(0.04f, 0.08f, 0.16f, 1f);

    private const float MapPinSize = 15f;         // M 지도 핀 크기 (지도 패널 기준). 미니맵 핀과 같은 흰 마름모
    private const float PingDuration = 0.55f;     // 핀을 꽂을 때 퍼지는 고리(핑) 시간
    private const float PingScale = 3.2f;         // 핑 고리가 퍼지는 최대 배율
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
    private RectTransform mapPin, mapPing, miniPin, arrow;
    private Image mapPingImage;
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
            if (mapPing != null) mapPing.gameObject.SetActive(false);
            return;
        }
        if (mapPin == null) mapPin = MakePin("Waypoint Pin", ui.mapPanel.transform, MapPinSize);
        if (mapPing == null) mapPing = MakeRing("Waypoint Ping", ui.mapPanel.transform, MapPinSize, out mapPingImage);

        // 마름모 중심이 찍은 위치. 미니맵 핀처럼 은은하게 맥동
        Vector2 pos = ui.WorldToMapUI(point);
        mapPin.gameObject.SetActive(true);
        mapPin.anchoredPosition = pos;
        mapPin.localScale = Vector3.one * Pulse(0.15f);

        // 꽂을 때: 고리가 퍼지며 사라지는 '핑' (홀로그램 지도 느낌)
        float t = (Time.unscaledTime - setTime) / PingDuration;
        bool ping = t < 1f;
        mapPing.gameObject.SetActive(ping);
        if (ping)
        {
            float ease = 1f - (1f - t) * (1f - t);
            mapPing.anchoredPosition = pos;
            mapPing.localScale = Vector3.one * Mathf.Lerp(1f, PingScale, ease);
            Color c = PinColor;
            c.a = 1f - t;
            mapPingImage.color = c;
            mapPing.SetAsLastSibling();
        }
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

    // 핑 고리: 마름모와 같은 크기에서 시작해 퍼지며 사라짐 (테두리만 있는 마름모)
    private RectTransform MakeRing(string name, Transform parent, float size, out Image image)
    {
        image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        RectTransform rt = image.rectTransform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        image.sprite = DiamondRing();
        image.color = PinColor;
        image.raycastTarget = false;
        rt.gameObject.SetActive(false);
        return rt;
    }

    private static Sprite diamondRing;
    private static Sprite DiamondRing()
    {
        if (diamondRing != null) return diamondRing;
        const int s = 64;
        const float thickness = 3f;   // 고리 두께 (텍스처 px)
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float c = s * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Abs(x + 0.5f - c) + Mathf.Abs(y + 0.5f - c);   // 마름모 거리
                float outer = Mathf.Clamp01(c - 1f - d);                        // 바깥 가장자리
                float inner = Mathf.Clamp01(d - (c - 1f - thickness));          // 안쪽 비우기
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, outer * inner));
            }
        tex.Apply();
        diamondRing = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return diamondRing;
    }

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
