using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 상단 진행 상황 UI (WaveSystem 설정 시간과 연동)
//   1줄: 마왕 등장까지 남은 시간 (전체 타임라인 카운트다운, 최대 기준 — 웨이브를 빨리 정리하면 앞당겨짐)
//   2줄: 타임라인 막대 (준비 / 웨이브1~5, 각 칸 너비 = WaveSystem의 제한 시간 + 쉬는 시간)
//   3줄: 현재 웨이브 이름 · 남은 시간 · 남은 적 / 쉬는 시간이면 다음 웨이브까지 남은 시간
// 씬에 빈 오브젝트를 만들고 이 컴포넌트만 붙이면 됨 (Canvas는 실행 시 자동 생성)
public class WaveTimerUI : MonoBehaviour
{
    public WaveSystem waveSystem;
    [Tooltip("비우면 Resources/Fonts/NotoSansKR-SemiBold SDF 사용")]
    public TMP_FontAsset font;
    public Vector2 panelSize = new Vector2(760f, 142f);
    public float topMargin = 14f;

    // 홀로그램 테마 (E/M 버튼의 시안 네온 + 제작대 청사진 테두리와 맞춤)
    // 필드 이름을 바꿔서 씬에 저장된 예전 색 대신 아래 기본값이 적용되게 함
    [Header("색 (홀로그램 테마)")]
    public Color holoPanel = new Color(0.02f, 0.06f, 0.14f, 0.82f);    // 어두운 남색 반투명 (맵 바닥과 같은 톤)
    public Color holoFrame = new Color(0.2f, 0.82f, 1f, 0.45f);        // 얇은 시안 테두리
    public Color holoCorner = new Color(0.3f, 0.9f, 1f, 1f);           // 모서리 브래킷 (청사진 타일 느낌)
    public Color holoBoss = new Color(1f, 0.33f, 0.28f);               // 마왕 카운트다운 (위협 색은 빨강 유지)
    public Color holoText = new Color(0.86f, 0.96f, 1f);
    public Color holoDim = new Color(0.42f, 0.68f, 0.82f);
    public Color holoWarn = new Color(1f, 0.78f, 0.25f);
    public Color holoSegBack = new Color(0.2f, 0.82f, 1f, 0.1f);
    public Color holoSegDone = new Color(0.16f, 0.52f, 0.72f, 0.85f);
    public Color holoSegCurrent = new Color(0.35f, 0.92f, 1f, 1f);
    public Color holoSegBoss = new Color(1f, 0.3f, 0.26f, 1f);

    private Color panelColor => holoPanel;
    private Color bossColor => holoBoss;
    private Color textColor => holoText;
    private Color dimColor => holoDim;
    private Color warnColor => holoWarn;
    private Color segBack => holoSegBack;
    private Color segDone => holoSegDone;
    private Color segCurrent => holoSegCurrent;
    private Color segBoss => holoSegBoss;

    private GameObject canvasRoot;
    private TextMeshProUGUI bossLabel, bossTime, status;
    private RectTransform barArea;
    private readonly List<Image> segFills = new List<Image>();
    private readonly List<RectTransform> segRects = new List<RectTransform>();
    private readonly List<TextMeshProUGUI> segLabels = new List<TextMeshProUGUI>();
    private int builtWaveCount = -1;
    private float builtSignature = -1f;

    private void Start()
    {
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");
        BuildCanvas();
    }

    // ===================== 화면 구성 =====================
    private void BuildCanvas()
    {
        var canvasGo = new GameObject("WaveTimerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvasRoot = canvasGo;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;   // 지도·인벤토리(기본 Canvas, 0)보다 뒤에 그려서 전체 화면 UI에 가려지게
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.GetComponent<GraphicRaycaster>().enabled = false;

        RectTransform panel = NewRect("Panel", canvasGo.transform);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.sizeDelta = panelSize;
        panel.anchoredPosition = new Vector2(0f, -topMargin);
        var bg = panel.gameObject.AddComponent<Image>();
        bg.color = panelColor;
        bg.raycastTarget = false;
        BuildFrame(panel);

        // 1줄: 마왕 등장까지
        bossLabel = NewText("BossLabel", panel, "마왕 등장까지", 22, dimColor, TextAlignmentOptions.Right);
        Place(bossLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-8f, -10f), new Vector2(300f, 40f), new Vector2(1f, 1f));
        bossTime = NewText("BossTime", panel, "--:--", 38, bossColor, TextAlignmentOptions.Left);
        bossTime.fontStyle = FontStyles.Bold;
        Place(bossTime.rectTransform, new Vector2(0.5f, 1f), new Vector2(8f, -4f), new Vector2(340f, 48f), new Vector2(0f, 1f));

        // 2줄: 타임라인 막대
        barArea = NewRect("Timeline", panel);
        Place(barArea, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(panelSize.x - 48f, 12f), new Vector2(0.5f, 1f));

        // 3줄: 웨이브 상태
        status = NewText("Status", panel, "", 22, textColor, TextAlignmentOptions.Center);
        Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(panelSize.x - 24f, 34f), new Vector2(0.5f, 0f));
    }

    // 얇은 시안 테두리 + 네 모서리 브래킷 (제작대 청사진 타일과 같은 모양)
    private void BuildFrame(RectTransform panel)
    {
        const float edge = 1.5f, arm = 22f, thick = 3f;
        Line(panel, "FrameTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, edge), holoFrame);
        Line(panel, "FrameBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, edge), holoFrame);
        Line(panel, "FrameLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(edge, 0f), holoFrame);
        Line(panel, "FrameRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(edge, 0f), holoFrame);

        for (int cx = 0; cx <= 1; cx++)
            for (int cy = 0; cy <= 1; cy++)
            {
                var corner = new Vector2(cx, cy);
                Corner(panel, corner, new Vector2(arm, thick));   // 가로 팔
                Corner(panel, corner, new Vector2(thick, arm));   // 세로 팔
            }
    }

    private void Line(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 size, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot = new Vector2(aMin.x == aMax.x ? aMin.x : 0.5f, aMin.y == aMax.y ? aMin.y : 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
    }

    private void Corner(RectTransform parent, Vector2 corner, Vector2 size)
    {
        RectTransform rt = NewRect("Corner", parent);
        rt.anchorMin = rt.anchorMax = corner;
        rt.pivot = corner;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>(); img.color = holoCorner; img.raycastTarget = false;
    }

    // 타임라인 칸: [준비] [W1] [W2] ... [W5(마왕 등장까지)]
    private void BuildSegments()
    {
        foreach (Transform c in barArea) Destroy(c.gameObject);
        segFills.Clear(); segRects.Clear(); segLabels.Clear();
        int n = waveSystem.TotalWaves;
        var lengths = new List<float> { Mathf.Max(0f, waveSystem.firstWaveDelay) };
        for (int i = 0; i < n; i++) lengths.Add(Mathf.Max(1f, waveSystem.PlannedWaveLength(i)));
        float total = 0f;
        foreach (float l in lengths) total += l;
        float width = barArea.rect.width > 0f ? barArea.rect.width : panelSize.x - 48f;
        const float gap = 4f;
        float usable = width - gap * (lengths.Count - 1);
        float x = 0f;
        for (int i = 0; i < lengths.Count; i++)
        {
            float w = usable * lengths[i] / Mathf.Max(1f, total);
            RectTransform seg = NewRect("Seg" + i, barArea);
            seg.anchorMin = seg.anchorMax = new Vector2(0f, 0.5f);
            seg.pivot = new Vector2(0f, 0.5f);
            seg.sizeDelta = new Vector2(Mathf.Max(2f, w), 12f);
            seg.anchoredPosition = new Vector2(x, 0f);
            var back = seg.gameObject.AddComponent<Image>(); back.color = segBack; back.raycastTarget = false;

            RectTransform fillRt = NewRect("Fill", seg);
            fillRt.anchorMin = new Vector2(0f, 0f); fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.sizeDelta = new Vector2(0f, 0f);
            var fill = fillRt.gameObject.AddComponent<Image>(); fill.raycastTarget = false;
            segFills.Add(fill); segRects.Add(seg);

            string label = i == 0 ? "준비" : (i == lengths.Count - 1 ? $"{i} · 마왕" : i.ToString());
            var t = NewText("Label" + i, seg, label, 15, dimColor, TextAlignmentOptions.Center);
            Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(Mathf.Max(40f, w), 20f), new Vector2(0.5f, 1f));
            segLabels.Add(t);
            x += w + gap;
        }
        builtWaveCount = n;
        builtSignature = total;
    }

    // ===================== 매 프레임 갱신 =====================
    private void Update()
    {
        if (waveSystem == null || bossTime == null || waveSystem.TotalWaves == 0) return;

        // 게임 오버 화면이 뜨면 타이머 UI를 끔
        if (waveSystem.IsGameOver)
        {
            if (canvasRoot != null && canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        // 웨이브 설정이 바뀌면 막대 다시 만들기
        float signature = waveSystem.firstWaveDelay;
        for (int i = 0; i < waveSystem.TotalWaves; i++) signature += waveSystem.PlannedWaveLength(i);
        if (builtWaveCount != waveSystem.TotalWaves || !Mathf.Approximately(signature, builtSignature)) BuildSegments();

        UpdateBossLine();
        UpdateSegments();
        UpdateStatus();
    }

    private void UpdateBossLine()
    {
        float pulse = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
        if (waveSystem.IsCleared)
        {
            bossLabel.text = "";
            bossTime.text = "클리어!";
            bossTime.color = warnColor;
            return;
        }
        if (waveSystem.FinalBossSpawned)
        {
            bossLabel.text = "마왕 출현";
            bossTime.text = "처치하라!";
            bossTime.color = new Color(bossColor.r, bossColor.g, bossColor.b, pulse);
            return;
        }
        float left = waveSystem.FinalBossCountdown;
        bossLabel.text = "마왕 등장까지";
        bossTime.text = left < 0f ? "--:--" : Format(left);
        bossTime.color = left >= 0f && left <= 60f ? new Color(bossColor.r, bossColor.g, bossColor.b, pulse) : bossColor;
    }

    private void UpdateSegments()
    {
        int n = waveSystem.TotalWaves;
        // 현재 칸 인덱스와 그 칸에서의 진행률
        int cur; float frac;
        var phase = waveSystem.Phase;
        int w = waveSystem.CurrentWave - 1;
        switch (phase)
        {
            case WaveSystem.WavePhase.NotStarted: cur = 0; frac = 0f; break;
            case WaveSystem.WavePhase.Prepare:
                cur = 0;
                frac = waveSystem.firstWaveDelay > 0f ? 1f - waveSystem.PhaseRemaining / waveSystem.firstWaveDelay : 1f;
                break;
            case WaveSystem.WavePhase.Announcing: cur = w + 1; frac = 0f; break;
            case WaveSystem.WavePhase.Wave:
            {
                cur = w + 1;
                float len = Mathf.Max(1f, waveSystem.PlannedWaveLength(w));
                frac = waveSystem.WaveElapsed / len;
                break;
            }
            case WaveSystem.WavePhase.Break:
            {
                cur = w + 1;
                Wave data = waveSystem.CurrentWaveData;
                float len = Mathf.Max(1f, waveSystem.PlannedWaveLength(w));
                float delay = data != null ? data.waveDelay : 0f;
                frac = (len - waveSystem.PhaseRemaining) / len;
                if (delay <= 0f) frac = 1f;
                break;
            }
            default: cur = n + 1; frac = 1f; break;
        }
        if (waveSystem.FinalBossSpawned || waveSystem.IsCleared) { cur = n + 1; frac = 1f; }

        for (int i = 0; i < segFills.Count; i++)
        {
            float f = i < cur ? 1f : (i == cur ? Mathf.Clamp01(frac) : 0f);
            RectTransform rt = segFills[i].rectTransform;
            rt.sizeDelta = new Vector2(segRects[i].sizeDelta.x * f, 0f);
            bool last = i == segFills.Count - 1;
            segFills[i].color = i == cur ? (last ? segBoss : segCurrent) : (last && f >= 1f ? segBoss : segDone);
            segLabels[i].color = i == cur ? textColor : dimColor;
        }
    }

    private void UpdateStatus()
    {
        var phase = waveSystem.Phase;
        int n = waveSystem.TotalWaves;
        int wv = waveSystem.CurrentWave;
        float rem = waveSystem.PhaseRemaining;
        bool hurry = rem >= 0f && rem <= 10f;
        status.color = hurry ? warnColor : textColor;

        switch (phase)
        {
            case WaveSystem.WavePhase.NotStarted:
                status.text = "준비 중...";
                break;
            case WaveSystem.WavePhase.Prepare:
                status.text = $"준비 시간  <b>{Format(rem)}</b>   <color=#{Hex(dimColor)}>재료를 모아 타워를 세우세요</color>";
                break;
            case WaveSystem.WavePhase.Announcing:
                status.text = $"WAVE {wv} / {n}  {CleanName(waveSystem.CurrentWaveData)}";
                break;
            case WaveSystem.WavePhase.Wave:
            {
                string name = CleanName(waveSystem.CurrentWaveData);
                string time = rem >= 0f ? $"남은 시간 <b>{Format(rem)}</b>" : (waveSystem.FinalBossSpawned ? "마왕을 처치하세요" : "마왕이 다가옵니다");
                status.text = $"<b>WAVE {wv} / {n}</b>  {name}   ·   {time}   ·   남은 적 <b>{waveSystem.AliveCount}</b>";
                break;
            }
            case WaveSystem.WavePhase.Break:
            {
                string next = CleanName(waveSystem.NextWaveData);
                status.text = $"쉬는 시간  ·  다음 <b>WAVE {wv + 1}</b> {next} 까지 <b>{Format(rem)}</b>";
                break;
            }
            case WaveSystem.WavePhase.Cleared:
                status.text = "마왕을 쓰러뜨렸습니다!";
                status.color = warnColor;
                break;
        }
    }

    // ===================== 도우미 =====================
    private static string Format(float seconds)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{s / 60}:{s % 60:00}";
    }

    // "2. 거인의 발소리" → "거인의 발소리"
    private static string CleanName(Wave wave)
    {
        if (wave == null || string.IsNullOrEmpty(wave.name)) return "";
        string n = wave.name.Trim();
        int dot = n.IndexOf(". ");
        if (dot > 0 && dot <= 3 && int.TryParse(n.Substring(0, dot), out _)) n = n.Substring(dot + 2);
        return n;
    }

    private static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    private RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
    {
        RectTransform rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }
}
