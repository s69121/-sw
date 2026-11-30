using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 화면 구석에 항상 떠 있는 미니맵 (M 키 전체 지도와 별개)
//   - 맵 모양: CityMap 범위를 1칸 단위로 검사해 벽(BuildingWall/MapBounds)을 텍스처로 그림 (시작할 때 한 번)
//   - 표시: 플레이어(노랑) · 적(빨강, 보스는 크게) · 타워(시안) · 현재 카메라가 보는 영역(테두리)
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

    [Header("색 (홀로그램 테마)")]
    public Color panelColor = new Color(0.02f, 0.06f, 0.14f, 0.82f);
    public Color frameColor = new Color(0.2f, 0.82f, 1f, 0.45f);
    public Color cornerColor = new Color(0.3f, 0.9f, 1f, 1f);
    public Color floorColor = new Color(0.05f, 0.1f, 0.18f, 1f);
    public Color wallColor = new Color(0.3f, 0.55f, 0.7f, 1f);
    public Color safeZoneColor = new Color(0.12f, 0.22f, 0.3f, 1f);   // 적이 못 들어오는 구역
    public Color playerColor = new Color(1f, 0.85f, 0.25f, 1f);
    public Color enemyColor = new Color(1f, 0.3f, 0.26f, 1f);
    public Color bossColor = new Color(1f, 0.15f, 0.55f, 1f);
    public Color towerColor = new Color(0.35f, 0.92f, 1f, 1f);
    public Color cameraViewColor = new Color(1f, 1f, 1f, 0.5f);

    private GameObject canvasRoot;
    private RectTransform mapRect, dotLayer, cameraView;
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
    private CityObjectiveGuide objectiveGuide;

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

        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        if (waveSystem != null && waveSystem.IsGameOver)
        {
            if (canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        UpdatePlayer();
        UpdateEnemies();
        UpdateTowers();
        UpdateCameraView();
        playerDot.SetAsLastSibling();   // 플레이어가 항상 맨 위
        if (objectiveGuide != null) objectiveGuide.Refresh(player);
    }

    private void Build()
    {
        built = true;
        circle = MakeCircleSprite();
        Rect b = CityMap.Instance.Bounds;

        // 맵 비율을 유지하면서 긴 쪽을 size에 맞춤
        float aspect = b.width / Mathf.Max(0.01f, b.height);
        mapSizePx = aspect >= 1f ? new Vector2(size, size / aspect) : new Vector2(size * aspect, size);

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

        // 점 레이어
        dotLayer = NewRect("Dots", mapRect);
        dotLayer.anchorMin = Vector2.zero; dotLayer.anchorMax = Vector2.one;
        dotLayer.offsetMin = dotLayer.offsetMax = Vector2.zero;

        playerDot = NewDot("Player", playerColor, playerDotSize, true).rectTransform;

        var access = CityMap.Instance.GetComponent<CityAccessProgression>();
        if (access != null)
        {
            objectiveGuide = canvasGo.AddComponent<CityObjectiveGuide>();
            objectiveGuide.Initialize(panel, access);
        }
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
    private void UpdatePlayer()
    {
        if (player == null)
        {
            if (waveSystem != null && waveSystem.playerTarget != null) player = waveSystem.playerTarget;
            else
            {
                GameObject go = GameObject.FindWithTag("Player");
                if (go != null) player = go.transform;
            }
        }
        playerDot.gameObject.SetActive(player != null);
        if (player != null) playerDot.anchoredPosition = WorldToMap(player.position);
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

    private void UpdateCameraView()
    {
        Camera cam = Camera.main;
        bool show = showCameraView && cam != null && cam.orthographic;
        cameraView.gameObject.SetActive(show);
        if (!show) return;
        Rect b = CityMap.Instance.Bounds;
        float hh = cam.orthographicSize, hw = hh * cam.aspect;
        cameraView.anchoredPosition = WorldToMap(cam.transform.position, false);
        cameraView.sizeDelta = new Vector2(hw * 2f / b.width * mapSizePx.x, hh * 2f / b.height * mapSizePx.y);
    }

    // 월드 좌표 → 미니맵 좌표 (맵 중심 기준)
    private Vector2 WorldToMap(Vector3 world, bool clamp = true)
    {
        Rect b = CityMap.Instance.Bounds;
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
            var e = edge.gameObject.AddComponent<Image>(); e.sprite = circle; e.color = new Color(0.02f, 0.06f, 0.14f, 1f); e.raycastTarget = false;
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
    }
}
