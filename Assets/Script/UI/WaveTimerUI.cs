using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 상단 웨이브 UI (WaveSystem과 연동)
//   준비 / 쉬는 시간: 다음 웨이브까지 남은 준비 시간만 크게 표시
//   웨이브 진행 중  : 시간 표시 없이 웨이브 번호와 남은 적 수만 표시
//   (전체 타임라인 · 마왕 등장까지 카운트다운은 표시하지 않음)
// 씬에 빈 오브젝트를 만들고 이 컴포넌트만 붙이면 됨 (Canvas는 실행 시 자동 생성)
public class WaveTimerUI : MonoBehaviour
{
    public WaveSystem waveSystem;
    [Tooltip("비우면 Resources/Fonts/NotoSansKR-SemiBold SDF 사용")]
    public TMP_FontAsset font;
    [Tooltip("패널 크기 (너비, 높이)")]
    public Vector2 compactPanelSize = new Vector2(560f, 96f);
    public float topMargin = 14f;
    [Tooltip("남은 준비 시간이 이 값(초) 이하가 되면 경고색으로 깜박임")]
    public float hurrySeconds = 10f;

    // 홀로그램 테마 (E/M 버튼의 시안 네온 + 제작대 청사진 테두리와 맞춤)
    [Header("색 (홀로그램 테마)")]
    public Color holoPanel = new Color(0.02f, 0.06f, 0.14f, 0.82f);    // 어두운 남색 반투명
    public Color holoFrame = new Color(0.2f, 0.82f, 1f, 0.45f);        // 얇은 시안 테두리
    public Color holoCorner = new Color(0.3f, 0.9f, 1f, 1f);           // 모서리 브래킷
    public Color holoBoss = new Color(1f, 0.33f, 0.28f);               // 마왕 출현 표시
    public Color holoText = new Color(0.86f, 0.96f, 1f);
    public Color holoDim = new Color(0.42f, 0.68f, 0.82f);
    public Color holoWarn = new Color(1f, 0.78f, 0.25f);

    private GameObject canvasRoot;
    private TextMeshProUGUI headline, status;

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
        panel.sizeDelta = compactPanelSize;
        panel.anchoredPosition = new Vector2(0f, -topMargin);
        var bg = panel.gameObject.AddComponent<Image>();
        bg.color = holoPanel;
        bg.raycastTarget = false;
        BuildFrame(panel);

        // 1줄: 다음 웨이브까지 준비 시간 (또는 현재 웨이브 번호)
        headline = NewText("Headline", panel, "", 38, holoText, TextAlignmentOptions.Center);
        headline.fontStyle = FontStyles.Bold;
        Place(headline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(compactPanelSize.x - 24f, 48f), new Vector2(0.5f, 1f));

        // 2줄: 보조 설명 (웨이브 이름, 남은 적 등)
        status = NewText("Status", panel, "", 22, holoDim, TextAlignmentOptions.Center);
        Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(compactPanelSize.x - 24f, 32f), new Vector2(0.5f, 0f));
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

    // ===================== 매 프레임 갱신 =====================
    private void Update()
    {
        if (waveSystem == null || headline == null || waveSystem.TotalWaves == 0) return;

        // 게임 오버 화면이 뜨면 타이머 UI를 끔
        if (waveSystem.IsGameOver)
        {
            if (canvasRoot != null && canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        float pulse = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
        int n = waveSystem.TotalWaves;
        int wv = waveSystem.CurrentWave;

        if (waveSystem.IsCleared || waveSystem.Phase == WaveSystem.WavePhase.Cleared)
        {
            headline.text = "클리어!";
            headline.color = holoWarn;
            status.text = "마왕을 쓰러뜨렸습니다!";
            return;
        }

        switch (waveSystem.Phase)
        {
            case WaveSystem.WavePhase.NotStarted:
                headline.text = "준비 중...";
                headline.color = holoText;
                status.text = "";
                break;

            // 첫 웨이브 전 준비 시간
            case WaveSystem.WavePhase.Prepare:
                ShowCountdown("WAVE 1 시작까지", waveSystem.PhaseRemaining, pulse);
                status.text = "재료를 모아 타워를 세우세요";
                break;

            // 웨이브 사이 쉬는 시간
            case WaveSystem.WavePhase.Break:
            {
                ShowCountdown($"WAVE {wv + 1} 시작까지", waveSystem.PhaseRemaining, pulse);
                string next = CleanName(waveSystem.NextWaveData);
                status.text = string.IsNullOrEmpty(next) ? "타워를 정비하세요" : $"다음 웨이브 · {next}";
                break;
            }

            case WaveSystem.WavePhase.Announcing:
                headline.text = $"WAVE {wv} / {n}";
                headline.color = holoText;
                status.text = CleanName(waveSystem.CurrentWaveData);
                break;

            // 웨이브 진행 중: 시간은 표시하지 않음
            case WaveSystem.WavePhase.Wave:
            {
                if (waveSystem.FinalBossSpawned)
                {
                    headline.text = "마왕 출현 · 처치하라!";
                    headline.color = new Color(holoBoss.r, holoBoss.g, holoBoss.b, pulse);
                }
                else
                {
                    headline.text = $"WAVE {wv} / {n}";
                    headline.color = holoText;
                }
                string name = CleanName(waveSystem.CurrentWaveData);
                string alive = $"남은 적 <b><color=#{Hex(holoText)}>{waveSystem.AliveCount}</color></b>";
                status.text = string.IsNullOrEmpty(name) ? alive : $"{name}   ·   {alive}";
                break;
            }
        }
        status.color = holoDim;
    }

    // "다음 웨이브까지 0:25" 형태로 표시. 남은 시간이 적으면 경고색으로 깜박임
    private void ShowCountdown(string label, float remaining, float pulse)
    {
        bool hurry = remaining >= 0f && remaining <= hurrySeconds;
        Color valueColor = hurry ? new Color(holoWarn.r, holoWarn.g, holoWarn.b, pulse) : holoText;
        headline.color = Color.white;
        headline.text = $"<size=24><color=#{Hex(holoDim)}>{label}</color></size>  " +
                        $"<color=#{ColorUtility.ToHtmlStringRGBA(valueColor)}>{Format(remaining)}</color>";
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
