using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 화면 구석에 항상 떠 있는 미니맵 (M 키 전체 지도와 별개)
//   - 맵 모양: CityMap 범위를 1칸 단위로 검사해 벽(BuildingWall/MapBounds)을 텍스처로 그림 (시작할 때 한 번)
//   - 확대: 플레이어 주변(viewRadius)만 보여 주며 플레이어를 따라감. 맵 끝에서는 화면이 맵 밖으로 나가지 않음
//   - 표시: 플레이어(노랑) · 적(빨강, 보스는 크게) · 타워(시안) · 주변 아이템(실제 모양) · 현재 카메라가 보는 영역(테두리)
//   - 설계도는 금색으로 반짝임. 지도/제작창에서 위치 표시한 재료는 범위 밖이어도 가장자리에 표시
// 씬에 CityMap이 있으면 자동으로 생성됨. 위치/크기를 바꾸려면 플레이 중 생긴 "HUDMiniMap" 오브젝트 대신
// 씬에 빈 오브젝트를 만들어 이 컴포넌트를 직접 붙이고 값을 조정하면 됨 (그러면 자동 생성은 건너뜀)
public class HUDMiniMap : MonoBehaviour
{
    [Header("배치")]
    [Tooltip("화면 기준 위치 (1,1 = 오른쪽 위)")]
    public Vector2 screenAnchor = new Vector2(1f, 1f);
    [Tooltip("구석에서 떨어진 거리 (1920x1080 기준 픽셀)")]
    public Vector2 margin = new Vector2(16f, 14f);
    [Tooltip("미니맵 한 변 길이 (긴 쪽 기준, 1920x1080 기준 픽셀)")]
    public float size = 240f;

    [Header("표시")]
    public float playerDotSize = 9f;
    public float enemyDotSize = 5f;
    public float bossDotSize = 11f;
    public float towerDotSize = 7f;
    public bool showCameraView = true;

    [Header("확대 (플레이어 주변만 보기)")]
    [Tooltip("켜면 플레이어 주변만 확대해서 보여 줌. 끄면 예전처럼 맵 전체")]
    public bool followPlayer = true;
    [Tooltip("플레이어에서 미니맵 가장자리까지 보이는 거리 (월드 칸). 작을수록 더 확대")]
    [Min(3f)] public float viewRadius = 16f;

    [Header("주변 아이템")]
    public bool showItems = true;
    public float itemIconSize = 14f;
    public float blueprintIconSize = 18f;
    [Tooltip("설계도 / 위치 표시한 재료 주변의 반짝임 색")]
    public Color itemGlowColor = new Color(1f, 0.95f, 0.45f, 0.9f);   // 주황 테두리와 구분되게 밝은 노랑

    [Header("M 지도에서 고른 재료 (추적)")]
    [Tooltip("추적 중인 재료 아이콘 크기 (다른 재료보다 크게)")]
    public float trackedIconSize = 26f;
    [Tooltip("추적 중인 재료 중 가장 가깝지 않은 것들의 아이콘 크기")]
    public float trackedMinorIconSize = 22f;
    [Tooltip("추적 중인 재료의 링·화살표 색 (설계도 금색과 구분되게 청록)")]
    public Color trackedColor = new Color(0.3f, 0.92f, 1f, 0.95f);
    [Tooltip("추적 중일 때 다른 아이템 아이콘의 투명도 (찾는 재료가 튀어 보이게)")]
    [Range(0.1f, 1f)] public float dimOthersAlpha = 0.3f;

    [Header("색 (홀로그램 테마)")]
    public Color panelColor = ScreenKit.Hex(0x1b100c, 0.88f);
    public Color frameColor = ScreenKit.Hex(0xff772b, 0.62f);
    public Color cornerColor = ScreenKit.Hex(0xff9b45);
    public Color floorColor = ScreenKit.Hex(0x282023);
    public Color wallColor = ScreenKit.Hex(0x796050);
    public Color safeZoneColor = ScreenKit.Hex(0x44372c);   // 적이 못 들어오는 구역
    public Color playerColor = new Color(1f, 0.85f, 0.25f, 1f);
    public Color enemyColor = new Color(1f, 0.3f, 0.26f, 1f);
    public Color bossColor = new Color(1f, 0.15f, 0.55f, 1f);
    public Color towerColor = new Color(0.35f, 0.92f, 1f, 1f);
    public Color cameraViewColor = new Color(1f, 1f, 1f, 0.5f);

    private GameObject canvasRoot;
    public RectTransform Panel { get; private set; }
    private RectTransform mapRect, dotLayer, cameraView, tutorialArea;
    private RawImage mapImage;
    private Texture2D mapTexture;
    private Sprite circle;
    private Vector2 mapSizePx;
    private bool built;

    private RectTransform playerDot;
    private readonly List<Image> enemyDots = new List<Image>();
    private readonly List<Image> towerDots = new List<Image>();
    private TowerStat[] towers = new TowerStat[0];
    private float nextTowerScan;
    private Transform player;
    private WaveSystem waveSystem;

    private Rect view;   // 지금 미니맵에 보이는 월드 영역
    private Sprite glowSprite;
    private sealed class ItemMarker { public RectTransform root, arrow; public Image glow, back, icon, arrowImage; }
    private Sprite arrowSprite;
    private readonly List<ItemMarker> itemMarkers = new List<ItemMarker>();
    private readonly List<ItemPickup> pickups = new List<ItemPickup>();
    private float nextItemScan;

    // ===================== 자동 생성 =====================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { TryCreate(); }

    private static void TryCreate()
    {
        if (FindAnyObjectByType<CityMap>() == null) return;          // 도시 맵이 있는 게임 씬에서만
        if (FindAnyObjectByType<HUDMiniMap>() != null) return;       // 씬에 직접 붙인 게 있으면 그걸 사용
        new GameObject("HUDMiniMap").AddComponent<HUDMiniMap>();
    }

    // ===================== 화면 구성 =====================
    private void Update()
    {
        if (!built)
        {
            if (CityMap.Instance == null) return;
            Build();
        }
        if (CityMap.Instance == null) return;   // 씬 종료 중 (도시 맵이 먼저 사라짐)

        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        if (waveSystem != null && waveSystem.IsGameOver)
        {
            if (canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        FindPlayer();
        UpdateView();
        UpdatePlayer();
        UpdateItems();
        UpdateEnemies();
        UpdateTowers();
        UpdateCameraView();
        UpdateTutorialArea();
        playerDot.SetAsLastSibling();   // 플레이어가 항상 맨 위
    }

    private void Build()
    {
        built = true;
        circle = MakeCircleSprite();
        Rect b = CityMap.Instance.Bounds;

        // 확대 모드는 정사각형 창. 전체 모드는 맵 비율을 유지하면서 긴 쪽을 size에 맞춤
        float aspect = b.width / Mathf.Max(0.01f, b.height);
        mapSizePx = followPlayer ? new Vector2(size, size)
            : aspect >= 1f ? new Vector2(size, size / aspect) : new Vector2(size * aspect, size);
        view = b;

        var canvasGo = new GameObject("HUDMiniMapCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        canvasRoot = canvasGo;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;   // 전체 지도·인벤토리 같은 전체 화면 UI 뒤에 그려짐
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 테두리 패널
        const float pad = 6f;
        RectTransform panel = NewRect("Panel", canvasGo.transform);
        Panel = panel;
        panel.anchorMin = panel.anchorMax = screenAnchor;
        panel.pivot = screenAnchor;
        panel.sizeDelta = mapSizePx + Vector2.one * pad * 2f;
        panel.anchoredPosition = new Vector2(screenAnchor.x >= 0.5f ? -margin.x : margin.x,
                                             screenAnchor.y >= 0.5f ? -margin.y : margin.y);
        var bg = panel.gameObject.AddComponent<Image>(); bg.color = panelColor; bg.raycastTarget = false;
        BuildFrame(panel);

        // 맵 그림
        mapRect = NewRect("Map", panel);
        mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = new Vector2(0.5f, 0.5f);
        mapRect.sizeDelta = mapSizePx;
        mapImage = mapRect.gameObject.AddComponent<RawImage>();
        mapImage.raycastTarget = false;
        mapTexture = BakeMapTexture(b);
        mapImage.texture = mapTexture;
        mapRect.gameObject.AddComponent<RectMask2D>();   // 점이 맵 밖으로 삐져나가지 않게

        // 카메라 시야 테두리
        cameraView = NewRect("CameraView", mapRect);
        cameraView.anchorMin = cameraView.anchorMax = cameraView.pivot = new Vector2(0.5f, 0.5f);
        BuildOutline(cameraView, cameraViewColor, 1.5f);

        // 튜토리얼 이동 제한 범위 (TutorialBoundary가 켜져 있을 때만)
        tutorialArea = NewRect("TutorialArea", mapRect);
        tutorialArea.anchorMin = tutorialArea.anchorMax = tutorialArea.pivot = new Vector2(0.5f, 0.5f);
        BuildOutline(tutorialArea, cornerColor, 1.5f);
        tutorialArea.gameObject.SetActive(false);

        // 점 레이어
        dotLayer = NewRect("Dots", mapRect);
        dotLayer.anchorMin = Vector2.zero; dotLayer.anchorMax = Vector2.one;
        dotLayer.offsetMin = dotLayer.offsetMax = Vector2.zero;

        playerDot = NewDot("Player", playerColor, playerDotSize, true).rectTransform;
    }

    // 맵 범위를 칸 단위로 검사해 벽/바닥/안전 구역을 그린 텍스처 (시작할 때 한 번만)
    private Texture2D BakeMapTexture(Rect b)
    {
        int w = Mathf.Clamp(Mathf.CeilToInt(b.width), 8, 512);
        int h = Mathf.Clamp(Mathf.CeilToInt(b.height), 8, 512);
        float cw = b.width / w, ch = b.height / h;
        int wallMask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        Vector2 probe = new Vector2(cw, ch) * 0.8f;
        CityMap map = CityMap.Instance;

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(b.xMin + (x + 0.5f) * cw, b.yMin + (y + 0.5f) * ch);
                Color c = floorColor;
                if (map.IsEnemyBlocked(p)) c = safeZoneColor;
                if (wallMask != 0 && Physics2D.OverlapBox(p, probe, 0f, wallMask) != null) c = wallColor;
                pixels[x + y * w] = c;
            }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    // ===================== 매 프레임 갱신 =====================
    private void FindPlayer()
    {
        if (player != null) return;
        if (waveSystem != null && waveSystem.playerTarget != null) player = waveSystem.playerTarget;
        else
        {
            GameObject go = GameObject.FindWithTag("Player");
            if (go != null) player = go.transform;
        }
    }

    // 플레이어 주변 영역을 정하고 맵 그림에서 그 부분만 잘라 보여 줌
    private void UpdateView()
    {
        Rect b = CityMap.Instance.Bounds;
        if (!followPlayer || player == null)
        {
            view = b;
        }
        else
        {
            float r = viewRadius;
            Vector2 c = player.position;
            // 맵 끝에서는 화면이 맵 밖으로 나가지 않게 (대신 플레이어 점이 가운데에서 벗어남)
            c.x = 2f * r >= b.width ? b.center.x : Mathf.Clamp(c.x, b.xMin + r, b.xMax - r);
            c.y = 2f * r >= b.height ? b.center.y : Mathf.Clamp(c.y, b.yMin + r, b.yMax - r);
            view = new Rect(c.x - r, c.y - r, 2f * r, 2f * r);
        }
        mapImage.uvRect = new Rect((view.xMin - b.xMin) / b.width, (view.yMin - b.yMin) / b.height,
                                   view.width / b.width, view.height / b.height);
    }

    private void UpdatePlayer()
    {
        playerDot.gameObject.SetActive(player != null);
        if (player != null) playerDot.anchoredPosition = WorldToMap(player.position, true);
    }

    // 미니맵 범위 안의 아이템을 실제 모양으로 표시
    //   설계도: 크게 + 금색 반짝임 / 위치 표시한 재료: 반짝임 + 범위 밖이면 가장자리에 붙여 방향 안내
    private void UpdateItems()
    {
        if (!showItems) { HideItemsFrom(0); return; }
        if (Time.unscaledTime >= nextItemScan)
        {
            nextItemScan = Time.unscaledTime + 0.25f;
            pickups.Clear();
            foreach (ItemPickup p in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
                if (p != null && p.isActiveAndEnabled && p.itemData != null && p.amount > 0) pickups.Add(p);
        }

        ItemData trackedItem = MaterialMapTracker.SelectedItem;
        bool tracking = trackedItem != null;
        Vector2 half = mapSizePx * 0.5f;
        float pulse = Mathf.Repeat(Time.unscaledTime * 1.4f, 1f);
        int used = 0;
        bool trackedInside = false;
        ItemPickup nearestOutside = null;
        float nearestDist = float.MaxValue;

        // 미니맵 안 추적 재료 중 가장 가까운 1개만 크게 + 퍼지는 링 (나머지는 작은 링만 → 덜 복잡하고 '어디부터 갈지' 보임)
        ItemPickup nearestInside = null;
        if (tracking)
        {
            float best = float.MaxValue;
            foreach (ItemPickup p in pickups)
            {
                if (p == null || p.itemData != trackedItem) continue;
                Vector2 mp = WorldToMap(p.transform.position);
                if (Mathf.Abs(mp.x) > half.x || Mathf.Abs(mp.y) > half.y) continue;
                float d = player != null ? ((Vector2)(p.transform.position - player.position)).sqrMagnitude : mp.sqrMagnitude;
                if (d < best) { best = d; nearestInside = p; }
            }
        }

        ItemMarker nearestMarker = null;
        foreach (ItemPickup p in pickups)
        {
            if (p == null) continue;
            bool blueprint = p.itemData.itemType == ItemType.Tower;
            bool tracked = tracking && p.itemData == trackedItem;
            Vector2 pos = WorldToMap(p.transform.position);
            bool inside = Mathf.Abs(pos.x) <= half.x && Mathf.Abs(pos.y) <= half.y;
            if (!inside)
            {
                // 화면 밖 추적 재료는 가장 가까운 1개만 (아래에서 가장자리 + 화살표로 표시)
                if (tracked && player != null)
                {
                    float d = ((Vector2)(p.transform.position - player.position)).sqrMagnitude;
                    if (d < nearestDist) { nearestDist = d; nearestOutside = p; }
                }
                continue;
            }

            ItemMarker m = GetItemMarker(used++);
            if (tracked)
            {
                trackedInside = true;
                if (p == nearestInside) { ShowTracked(m, p, pos, null, pulse); nearestMarker = m; }
                else ShowTrackedMinor(m, p, pos);
                continue;
            }

            float iconSize = blueprint ? blueprintIconSize : itemIconSize;
            ShowPlain(m, p, pos, iconSize);
            // 추적 중이면 다른 아이템은 흐리게 → 찾는 재료가 튀어 보이게
            float alpha = tracking ? dimOthersAlpha : 1f;
            m.icon.color = new Color(1f, 1f, 1f, alpha);

            m.glow.enabled = blueprint;
            if (blueprint)
            {
                float s = iconSize * Mathf.Lerp(1.2f, 2.3f, pulse);
                m.glow.rectTransform.sizeDelta = new Vector2(s, s);
                m.glow.color = new Color(itemGlowColor.r, itemGlowColor.g, itemGlowColor.b, itemGlowColor.a * (1f - pulse) * alpha);
            }
        }

        if (nearestMarker != null) nearestMarker.root.SetAsLastSibling();   // 가장 가까운 것이 맨 위

        // 미니맵 안에 추적 재료가 하나도 없으면: 가장 가까운 것을 가장자리에 크게 + 그쪽을 가리키는 화살표
        if (!trackedInside && nearestOutside != null)
        {
            Vector2 raw = WorldToMap(nearestOutside.transform.position);
            Vector2 from = player != null ? WorldToMap(player.position, true) : Vector2.zero;
            float edge = trackedIconSize * 0.5f + 16f;   // 화살표가 들어갈 자리만큼 안쪽으로 (미니맵 밖으로 잘리지 않게)
            Vector2 pos = new Vector2(Mathf.Clamp(raw.x, -half.x + edge, half.x - edge),
                                      Mathf.Clamp(raw.y, -half.y + edge, half.y - edge));
            Vector2 dir = raw - from;
            ShowTracked(GetItemMarker(used++), nearestOutside, pos, dir.sqrMagnitude > 0.01f ? dir.normalized : (Vector2?)null, pulse);
        }
        HideItemsFrom(used);
    }

    private void ShowPlain(ItemMarker m, ItemPickup p, Vector2 pos, float iconSize)
    {
        m.root.anchoredPosition = pos;
        m.root.sizeDelta = Vector2.one * iconSize;
        m.root.localScale = Vector3.one;
        Sprite sprite = ItemSprite(p);
        if (m.icon.sprite != sprite) m.icon.sprite = sprite;
        m.icon.rectTransform.offsetMin = m.icon.rectTransform.offsetMax = Vector2.zero;
        if (m.back.gameObject.activeSelf) m.back.gameObject.SetActive(false);   // 안쪽 어두운 원(자식)까지 같이 숨김
        m.arrow.gameObject.SetActive(false);
    }

    // 얇은 청록 링 + 그 안 어두운 원 (HUD의 얇은 선 스타일에 맞춤)
    private void SetRing(ItemMarker m, float size, float alpha)
    {
        if (!m.back.gameObject.activeSelf) m.back.gameObject.SetActive(true);
        m.back.rectTransform.sizeDelta = Vector2.one * (size + 2.5f);
        m.back.color = new Color(trackedColor.r, trackedColor.g, trackedColor.b, alpha);
        Image inner = m.back.rectTransform.GetChild(0).GetComponent<Image>();
        inner.rectTransform.sizeDelta = Vector2.one * size;
        inner.color = new Color(0.06f, 0.05f, 0.08f, 0.85f * alpha);
    }

    // 가장 가깝지 않은 추적 재료: 조금 작게 + 진한 링만 (반짝임·화살표 없음). 흐린 다른 아이콘보다 위에 그림
    private void ShowTrackedMinor(ItemMarker m, ItemPickup p, Vector2 pos)
    {
        float size = trackedMinorIconSize;
        ShowPlain(m, p, pos, size);
        m.root.SetAsLastSibling();
        m.icon.color = Color.white;
        m.icon.rectTransform.offsetMin = Vector2.one * 2.5f;
        m.icon.rectTransform.offsetMax = -Vector2.one * 2.5f;
        SetRing(m, size, 1f);
        m.glow.enabled = false;
    }

    // 추적 재료: 크게 + 어두운 원 바탕 + 청록 링. dir이 있으면(화면 밖) 그쪽을 가리키는 화살표
    private void ShowTracked(ItemMarker m, ItemPickup p, Vector2 pos, Vector2? dir, float pulse)
    {
        float size = trackedIconSize;
        m.root.anchoredPosition = pos;
        m.root.sizeDelta = Vector2.one * size;
        m.root.SetAsLastSibling();
        Sprite sprite = ItemSprite(p);
        if (m.icon.sprite != sprite) m.icon.sprite = sprite;
        m.icon.color = Color.white;
        m.icon.rectTransform.offsetMin = Vector2.one * 3f;      // 바탕 원 안쪽에 그림
        m.icon.rectTransform.offsetMax = -Vector2.one * 3f;

        SetRing(m, size, 1f);

        m.glow.enabled = true;
        float s = size * Mathf.Lerp(1.1f, 2.2f, pulse);
        m.glow.rectTransform.sizeDelta = new Vector2(s, s);
        m.glow.color = new Color(trackedColor.r, trackedColor.g, trackedColor.b, trackedColor.a * (1f - pulse));

        bool showArrow = dir.HasValue;
        if (m.arrow.gameObject.activeSelf != showArrow) m.arrow.gameObject.SetActive(showArrow);
        if (showArrow)
        {
            Vector2 d = dir.Value;
            float bob = Mathf.Sin(Time.unscaledTime * 6f) * 1.5f;
            m.arrow.anchoredPosition = d * (size * 0.5f + 6f + bob);
            m.arrow.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            m.arrowImage.color = trackedColor;
        }
    }

    private static Sprite ItemSprite(ItemPickup p)
    {
        SpriteRenderer sr = p.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null) return sr.sprite;
        return p.itemData.icon;
    }

    private ItemMarker GetItemMarker(int index)
    {
        while (itemMarkers.Count <= index)
        {
            var m = new ItemMarker { root = NewRect("Item", dotLayer) };
            m.root.anchorMin = m.root.anchorMax = m.root.pivot = new Vector2(0.5f, 0.5f);

            RectTransform glow = NewRect("Glow", m.root);
            glow.anchorMin = glow.anchorMax = glow.pivot = new Vector2(0.5f, 0.5f);
            m.glow = glow.gameObject.AddComponent<Image>();
            m.glow.sprite = GlowSprite();
            m.glow.raycastTarget = false;

            // 추적 재료용 바탕: 청록 테두리 원 + 그 안 어두운 원 (평소엔 꺼 둠)
            RectTransform back = NewRect("Back", m.root);
            back.anchorMin = back.anchorMax = back.pivot = new Vector2(0.5f, 0.5f);
            m.back = back.gameObject.AddComponent<Image>();
            m.back.sprite = circle;
            m.back.raycastTarget = false;
            RectTransform inner = NewRect("Inner", back);
            inner.anchorMin = inner.anchorMax = inner.pivot = new Vector2(0.5f, 0.5f);
            Image innerImg = inner.gameObject.AddComponent<Image>();
            innerImg.sprite = circle;
            innerImg.color = new Color(0.06f, 0.05f, 0.08f, 0.95f);
            innerImg.raycastTarget = false;
            back.gameObject.SetActive(false);   // Image만 끄면 자식 'Inner'(어두운 원, 기본 100x100)가 남아 까만 원이 보임

            // 화면 밖 추적 재료 방향 화살표 (오른쪽을 가리키는 삼각형, 회전해서 사용)
            m.arrow = NewRect("Arrow", m.root);
            m.arrow.anchorMin = m.arrow.anchorMax = m.arrow.pivot = new Vector2(0.5f, 0.5f);
            m.arrow.sizeDelta = new Vector2(10f, 12f);
            m.arrowImage = m.arrow.gameObject.AddComponent<Image>();
            m.arrowImage.sprite = ArrowSprite();
            m.arrowImage.raycastTarget = false;
            m.arrow.gameObject.SetActive(false);

            RectTransform icon = NewRect("Icon", m.root);
            icon.anchorMin = Vector2.zero; icon.anchorMax = Vector2.one;
            icon.offsetMin = icon.offsetMax = Vector2.zero;
            m.icon = icon.gameObject.AddComponent<Image>();
            m.icon.preserveAspect = true;
            m.icon.raycastTarget = false;
            itemMarkers.Add(m);
        }
        ItemMarker marker = itemMarkers[index];
        if (!marker.root.gameObject.activeSelf) marker.root.gameObject.SetActive(true);
        return marker;
    }

    private void HideItemsFrom(int used)
    {
        for (int i = used; i < itemMarkers.Count; i++)
            if (itemMarkers[i].root.gameObject.activeSelf) itemMarkers[i].root.gameObject.SetActive(false);
    }

    // 오른쪽을 가리키는 삼각형
    private Sprite ArrowSprite()
    {
        if (arrowSprite != null) return arrowSprite;
        const int w = 20, h = 24;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float px = x + (sx + 0.5f) / 4f, py = y + (sy + 0.5f) / 4f;
                        float halfH = (1f - px / w) * h * 0.5f;   // 왼쪽 넓고 오른쪽 뾰족
                        if (Mathf.Abs(py - h * 0.5f) <= halfH) inside++;
                    }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, inside / 16f));
            }
        tex.Apply();
        arrowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return arrowSprite;
    }

    private Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float r = s * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
            }
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return glowSprite;
    }

    private void UpdateEnemies()
    {
        int used = 0;
        List<Enemy> enemies = Enemy.ActiveEnemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy e = enemies[i];
            if (e == null || !e.IsTargetable) continue;   // 죽었거나 투명화 중이면 숨김
            bool boss = e.IsFinalBoss || e.IsMidBoss;
            Image dot = GetDot(enemyDots, used++, "Enemy");
            dot.color = boss ? bossColor : enemyColor;
            dot.rectTransform.sizeDelta = Vector2.one * (boss ? bossDotSize : enemyDotSize);
            dot.rectTransform.anchoredPosition = WorldToMap(e.transform.position);
        }
        HideRest(enemyDots, used);
    }

    private void UpdateTowers()
    {
        if (Time.unscaledTime >= nextTowerScan)
        {
            nextTowerScan = Time.unscaledTime + 0.5f;
            towers = FindObjectsByType<TowerStat>(FindObjectsSortMode.None);
        }
        int used = 0;
        foreach (TowerStat t in towers)
        {
            if (t == null || !t.isActiveAndEnabled) continue;
            Image dot = GetDot(towerDots, used++, "Tower");
            dot.color = towerColor;
            dot.rectTransform.sizeDelta = Vector2.one * towerDotSize;
            dot.rectTransform.anchoredPosition = WorldToMap(t.transform.position);
        }
        HideRest(towerDots, used);
    }

    private void UpdateTutorialArea()
    {
        bool show = TutorialBoundary.Active;
        if (tutorialArea.gameObject.activeSelf != show) tutorialArea.gameObject.SetActive(show);
        if (!show) return;
        Rect a = TutorialBoundary.Area;
        tutorialArea.anchoredPosition = WorldToMap(a.center);
        tutorialArea.sizeDelta = new Vector2(a.width / view.width * mapSizePx.x, a.height / view.height * mapSizePx.y);
    }

    private void UpdateCameraView()
    {
        Camera cam = Camera.main;
        bool show = showCameraView && cam != null && cam.orthographic;
        cameraView.gameObject.SetActive(show);
        if (!show) return;
        float hh = cam.orthographicSize, hw = hh * cam.aspect;
        cameraView.anchoredPosition = WorldToMap(cam.transform.position);
        cameraView.sizeDelta = new Vector2(hw * 2f / view.width * mapSizePx.x, hh * 2f / view.height * mapSizePx.y);
    }

    // 다른 스크립트(MapWaypoint 등)가 미니맵 위에 표시를 올릴 때 사용
    public RectTransform DotLayer => dotLayer;
    public Vector2 WorldToMiniMap(Vector3 world, bool clamp = false) => WorldToMap(world, clamp);

    // 월드 좌표 → 미니맵 좌표 (보이는 영역 중심 기준). 범위 밖은 미니맵 테두리에서 잘려 안 보임
    private Vector2 WorldToMap(Vector3 world, bool clamp = false)
    {
        Rect b = view;
        Vector2 n = new Vector2((world.x - b.center.x) / b.width, (world.y - b.center.y) / b.height);
        if (clamp) { n.x = Mathf.Clamp(n.x, -0.5f, 0.5f); n.y = Mathf.Clamp(n.y, -0.5f, 0.5f); }
        return Vector2.Scale(n, mapSizePx);
    }

    // ===================== 도우미 =====================
    private Image GetDot(List<Image> pool, int index, string name)
    {
        while (pool.Count <= index) pool.Add(NewDot(name, Color.white, 4f, false));
        Image img = pool[index];
        if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
        return img;
    }

    private static void HideRest(List<Image> pool, int used)
    {
        for (int i = used; i < pool.Count; i++)
            if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
    }

    private Image NewDot(string name, Color color, float dotSize, bool outlined)
    {
        RectTransform rt = NewRect(name, dotLayer);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.one * dotSize;
        if (outlined)
        {
            RectTransform edge = NewRect("Edge", rt);
            edge.anchorMin = Vector2.zero; edge.anchorMax = Vector2.one;
            edge.offsetMin = -Vector2.one * 2f; edge.offsetMax = Vector2.one * 2f;
            var e = edge.gameObject.AddComponent<Image>(); e.sprite = circle; e.color = ScreenKit.Hex(0x1b100c); e.raycastTarget = false;
            RectTransform inner = NewRect("Fill", rt);
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = inner.offsetMax = Vector2.zero;
            var f = inner.gameObject.AddComponent<Image>(); f.sprite = circle; f.color = color; f.raycastTarget = false;
            var holder = rt.gameObject.AddComponent<Image>(); holder.color = Color.clear; holder.raycastTarget = false;
            return holder;
        }
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = circle; img.color = color; img.raycastTarget = false;
        return img;
    }

    // 얇은 시안 테두리 + 네 모서리 브래킷 (WaveTimerUI와 같은 모양)
    private void BuildFrame(RectTransform panel)
    {
        BuildOutline(panel, frameColor, 1.5f);
        const float arm = 18f, thick = 3f;
        for (int cx = 0; cx <= 1; cx++)
            for (int cy = 0; cy <= 1; cy++)
            {
                var corner = new Vector2(cx, cy);
                Bar(panel, corner, corner, corner, new Vector2(arm, thick), cornerColor);
                Bar(panel, corner, corner, corner, new Vector2(thick, arm), cornerColor);
            }
    }

    private void BuildOutline(RectTransform target, Color color, float edge)
    {
        Bar(target, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, edge), color);
        Bar(target, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, edge), color);
        Bar(target, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(edge, 0f), color);
        Bar(target, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(edge, 0f), color);
    }

    private void Bar(RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 sizeDelta, Color color)
    {
        RectTransform rt = NewRect("Line", parent);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static Sprite MakeCircleSprite()
    {
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float r = s * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    private void OnDestroy()
    {
        if (mapTexture != null) Destroy(mapTexture);
        if (glowSprite != null) Destroy(glowSprite.texture);
    }
}
