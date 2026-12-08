using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class MapUIManager : MonoBehaviour
{
    public GameObject mapPanel;

    [Header("미니맵 플레이어 위치 표시")]
    [Tooltip("비우면 WaveSystem의 playerTarget, 없으면 Player 태그 오브젝트를 자동으로 찾음")]
    public Transform player;
    [Tooltip("미니맵 이미지에서 실제 맵(CityMap 경계)이 차지하는 영역 - 지도 패널 중심 기준 위치")]
    public Vector2 mapAreaCenter = new Vector2(0.25f, 2.6f);
    [Tooltip("미니맵 이미지에서 실제 맵이 차지하는 영역 크기 (UI 픽셀)")]
    public Vector2 mapAreaSize = new Vector2(371f, 368f);
    public float markerSize = 12f;
    public Color markerColor = new Color(0.96f, 0.99f, 1f, 1f);   // 흰색 (금색 설계도 신호 핀과 헷갈리지 않게)
    public Color markerRingColor = new Color(0.3f, 0.9f, 1f, 0.9f);

    private bool isMapOpen = false;
    [Header("인벤토리 UI 연결")]
    public InventoryUI inventoryUI;
    [Header("설정창 연결")]
    public SettingsWindow settingsWindow;

    public bool IsMapOpen => isMapOpen;
    private RectTransform marker, markerRing;
    private Image ringImage;
    private Camera mapCamera;
    private RenderTexture mapTexture;

    private void Awake()
    {
        isMapOpen = false;

        if (mapPanel != null)
            mapPanel.SetActive(false);
    }
    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.mKey.wasPressedThisFrame)
        {
            // E와 M을 동시에 누르면 E키 우선
            if (!Keyboard.current.eKey.wasPressedThisFrame)
            {
                // 설정창이 닫혀 있을 때만 지도 전환
                if (settingsWindow == null ||
                    !settingsWindow.IsOpen)
                {
                    ToggleMap();
                }
            }
        }

        if (isMapOpen)
        {
            UpdateItemBadges();
            UpdateMarker();
        }
    }


    // 구역별 재료 아이콘 + 개수 (MiniMapItemBadges)
    private MiniMapItemBadges itemBadges;
    private void UpdateItemBadges()
    {
        if (itemBadges == null)
        {
            itemBadges = GetComponent<MiniMapItemBadges>();
            if (itemBadges == null) itemBadges = gameObject.AddComponent<MiniMapItemBadges>();
        }
        itemBadges.Refresh(this);

        // 아직 줍지 않은 설계도: 구역 안이면 구역 칠하기, 구역 밖이면 정확한 위치 아이콘
        if (blueprintOverlay == null)
        {
            blueprintOverlay = GetComponent<MapBlueprintOverlay>();
            if (blueprintOverlay == null) blueprintOverlay = gameObject.AddComponent<MapBlueprintOverlay>();
        }
        blueprintOverlay.Refresh(this);
    }
    private MapBlueprintOverlay blueprintOverlay;

    void ToggleMap()
    {
        if (isMapOpen)
        {
            CloseMap();
        }
        else
        {
            OpenMap();
        }
    }

    public void OpenMap()
    {
        if (mapPanel == null || isMapOpen)
            return;

        if (BossEntranceSequence.IsPlaying)
            return;

        if (settingsWindow != null &&
            settingsWindow.IsOpen)
            return;

        // 인벤토리가 열려 있으면 닫기
        if (inventoryUI != null &&
            inventoryUI.IsInventoryOpen)
        {
            inventoryUI.CloseInventory();
        }

        isMapOpen = true;
        mapPanel.SetActive(true);
        ShowCityMap();

        // 지도 열림 → 게임 일시정지
        PauseManager.Request(this);

        // 기존 아이템 및 플레이어 위치 갱신
        UpdateItemBadges();
        UpdateMarker();
    }
    public void CloseMap()
    {
        isMapOpen = false;

        if (mapPanel != null)
        {
            mapPanel.SetActive(false);
        }

        // 지도가 요청한 일시정지 해제
        PauseManager.Release(this);
    }
    private void OnDisable()
    {
        CloseMap();
    }

    private void OnDestroy()
    {
        if (mapTexture != null) Destroy(mapTexture);
    }

    private void ShowCityMap()
    {
        CityMap city = CityMap.Instance;
        if (city == null) return;

        Rect bounds = city.Bounds;
        if (bounds.width <= 0f || bounds.height <= 0f) return;

        if (mapCamera == null)
        {
            var cameraObject = new GameObject("CityMapCamera");
            cameraObject.transform.SetParent(transform, false);
            mapCamera = cameraObject.AddComponent<Camera>();
            mapCamera.enabled = false;
            mapCamera.orthographic = true;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.07f, 0.07f, 0.08f);
            mapCamera.cullingMask = ~LayerMask.GetMask("UI", CityMap.PlayerLayer, CityMap.EnemyLayer);
            mapCamera.allowHDR = false;
            mapCamera.allowMSAA = false;
            mapCamera.useOcclusionCulling = false;

            mapTexture = new RenderTexture(1024, 1024, 24) { name = "CityMapView" };
            mapCamera.targetTexture = mapTexture;

            // The panel sprite also contains the frame and instructions.
            var view = new GameObject("CityMapView", typeof(RectTransform), typeof(RawImage));
            RectTransform rect = (RectTransform)view.transform;
            rect.SetParent(mapPanel.transform, false);
            Transform background = mapPanel.transform.Find("MapImage");
            rect.SetSiblingIndex(background != null ? background.GetSiblingIndex() + 1 : 0);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = mapAreaCenter;
            rect.sizeDelta = mapAreaSize;
            var image = view.GetComponent<RawImage>();
            image.texture = mapTexture;
            image.raycastTarget = false;
        }

        mapCamera.transform.SetPositionAndRotation(new Vector3(bounds.center.x, bounds.center.y, -50f), Quaternion.identity);
        mapCamera.orthographicSize = bounds.height * 0.5f;
        mapCamera.aspect = bounds.width / bounds.height;
        mapCamera.Render();
    }

    // ===================== 플레이어 마커 =====================
    private void UpdateMarker()
    {
        if (player == null) player = FindPlayer();
        CityMap map = CityMap.Instance;
        if (player == null || map == null || mapPanel == null) return;
        if (marker == null) BuildMarker();

        marker.anchoredPosition = WorldToMapUI(player.position);
        marker.SetAsLastSibling();

        // 일시정지 중에도 깜빡이도록 unscaledTime 사용
        float t = Mathf.Repeat(Time.unscaledTime * 1.2f, 1f);
        float s = Mathf.Lerp(1f, 2.6f, t);
        markerRing.sizeDelta = new Vector2(markerSize * s, markerSize * s);
        ringImage.color = new Color(markerRingColor.r, markerRingColor.g, markerRingColor.b, markerRingColor.a * (1f - t));
    }

    // 월드 좌표 → 미니맵 UI 좌표 (지도 패널 중심 기준). 맵 밖은 가장자리로 붙임
    public Vector2 WorldToMapUI(Vector2 world)
    {
        CityMap map = CityMap.Instance;
        if (map == null) return mapAreaCenter;
        Rect b = map.Bounds;
        Vector2 n = new Vector2((world.x - b.center.x) / b.width, (world.y - b.center.y) / b.height);
        n.x = Mathf.Clamp(n.x, -0.5f, 0.5f);
        n.y = Mathf.Clamp(n.y, -0.5f, 0.5f);
        return mapAreaCenter + Vector2.Scale(n, mapAreaSize);
    }

    private Transform FindPlayer()
    {
        WaveSystem ws = FindAnyObjectByType<WaveSystem>();
        if (ws != null && ws.playerTarget != null) return ws.playerTarget;
        GameObject go = GameObject.FindWithTag("Player");
        return go != null ? go.transform : null;
    }

    private void BuildMarker()
    {
        Sprite circle = MakeCircleSprite();

        var go = new GameObject("PlayerMarker", typeof(RectTransform));
        marker = go.GetComponent<RectTransform>();
        marker.SetParent(mapPanel.transform, false);
        marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
        marker.pivot = new Vector2(0.5f, 0.5f);
        marker.sizeDelta = new Vector2(markerSize, markerSize);

        // 퍼져 나가는 고리
        var ringGo = new GameObject("Ring", typeof(RectTransform));
        markerRing = ringGo.GetComponent<RectTransform>();
        markerRing.SetParent(marker, false);
        markerRing.anchorMin = markerRing.anchorMax = new Vector2(0.5f, 0.5f);
        ringImage = ringGo.AddComponent<Image>();
        ringImage.sprite = circle;
        ringImage.raycastTarget = false;

        // 테두리 + 점
        var edge = new GameObject("Edge", typeof(RectTransform)).GetComponent<RectTransform>();
        edge.SetParent(marker, false);
        edge.anchorMin = edge.anchorMax = new Vector2(0.5f, 0.5f);
        edge.sizeDelta = new Vector2(markerSize + 4f, markerSize + 4f);
        var edgeImg = edge.gameObject.AddComponent<Image>();
        edgeImg.sprite = circle; edgeImg.color = new Color(0.02f, 0.06f, 0.14f, 1f); edgeImg.raycastTarget = false;

        var dot = new GameObject("Dot", typeof(RectTransform)).GetComponent<RectTransform>();
        dot.SetParent(marker, false);
        dot.anchorMin = dot.anchorMax = new Vector2(0.5f, 0.5f);
        dot.sizeDelta = new Vector2(markerSize, markerSize);
        var dotImg = dot.gameObject.AddComponent<Image>();
        dotImg.sprite = circle; dotImg.color = markerColor; dotImg.raycastTarget = false;
    }

    private static Sprite MakeCircleSprite()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float a = Mathf.Clamp01(r - d);   // 가장자리 부드럽게
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
