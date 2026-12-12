using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 상단 웨이브 UI (WaveSystem과 연동)
//   준비 / 쉬는 시간: 다음 웨이브까지 남은 시간과 감소 게이지 표시
//   웨이브 진행 중  : 웨이브 종료까지 남은 시간과 감소 게이지 표시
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

    // 어두운 갈색 패널에 주황색 테두리와 따뜻한 크림색 텍스트를 사용함.
    [Header("색 (주황색 테마)")]
    public Color holoPanel = new Color(0.12f, 0.045f, 0.018f, 0.88f);
    public Color holoFrame = new Color(1f, 0.38f, 0.08f, 0.62f);
    public Color holoCorner = new Color(1f, 0.52f, 0.12f, 1f);
    public Color holoBoss = new Color(1f, 0.24f, 0.06f);
    public Color holoText = new Color(1f, 0.9f, 0.76f);
    public Color holoDim = new Color(0.78f, 0.48f, 0.27f);
    public Color holoWarn = new Color(1f, 0.62f, 0.08f);

    private GameObject canvasRoot;
    private TextMeshProUGUI headline;
    private Image progressFill;
    [Header("생존 시간 시스템")]
    public SurvivalTimeManager timeManager;

    [Header("낮과 밤 스프라이트")]
    public Sprite daySprite;
    public Sprite nightSprite;

    private Image dayNightIcon;
    private TextMeshProUGUI phaseText;
    private TextMeshProUGUI phaseTimerText;
    private Image phaseProgressFill;

    private Color dayColor =
        new Color(1f, 0.72f, 0.25f);

    private Color nightColor =
        new Color(0.52f, 0.72f, 1f);

    [Header("밤 UI 테마")]

    public Color nightPanel =
    new Color32(19, 30, 48, 224);

    public Color nightFrame =
        new Color32(128, 168, 219, 158);

    public Color nightCorner =
        new Color32(128, 168, 219, 255);

    public Color nightText =
        new Color32(224, 237, 255, 255);

    public Color nightDim =
        new Color32(168, 201, 243, 255);

    public Color nightTrack =
        new Color32(41, 60, 89, 255);

    private RectTransform totalTimerPanel;
    private RectTransform dayNightPanel;
    private RectTransform portalPanel;
    private TextMeshProUGUI portalTitle, portalHint, portalCounts;
    private int shownDestroyed = -1, shownRemaining = -1;

    private void Start()
    {
        if (waveSystem == null) waveSystem = FindAnyObjectByType<WaveSystem>();
        if (timeManager == null)
            timeManager =  SurvivalTimeManager.Instance;
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");
        BuildCanvas();
        BuildDayNightPanel();
        BuildPortalPanel();
    }

    private void BuildPortalPanel()
    {
        portalPanel = NewRect("PortalObjective", canvasRoot.transform);
        Place(portalPanel, Vector2.up, new Vector2(18f, -topMargin), new Vector2(336f, 114f), Vector2.up);
        var background = portalPanel.gameObject.AddComponent<Image>();
        background.color = holoPanel;
        background.raycastTarget = false;
        BuildFrame(portalPanel);
        portalTitle = NewText("Objective", portalPanel, "", 25f, holoWarn, TextAlignmentOptions.Left);
        portalHint = NewText("Hint", portalPanel, "포탈을 부술수록 마왕이 약해집니다.", 17f, holoText, TextAlignmentOptions.Left);
        portalCounts = NewText("Counts", portalPanel, "", 21f, holoText, TextAlignmentOptions.Left);
        Place(portalTitle.rectTransform, Vector2.up, new Vector2(18f, -9f), new Vector2(300f, 35f), Vector2.up);
        Place(portalHint.rectTransform, Vector2.up, new Vector2(18f, -44f), new Vector2(300f, 24f), Vector2.up);
        Place(portalCounts.rectTransform, Vector2.up, new Vector2(18f, -72f), new Vector2(300f, 30f), Vector2.up);
        portalPanel.gameObject.SetActive(false);
    }

    private void UpdatePortalPanel(PortalSiegeManager siege)
    {
        bool visible = siege && siege.TotalPortals > 0 && !timeManager.IsFinished &&
            !(waveSystem && waveSystem.FinalBossSpawned);
        if (portalPanel.gameObject.activeSelf != visible)
            portalPanel.gameObject.SetActive(visible);
        if (!visible) return;

        int destroyed = siege.DestroyedPortals;
        int remaining = siege.TotalPortals - destroyed;
        if (shownDestroyed == destroyed && shownRemaining == remaining) return;
        shownDestroyed = destroyed;
        shownRemaining = remaining;
        portalTitle.text = remaining == 0 ? "모든 포탈 파괴 완료" : "포탈을 부수세요";
        portalCounts.text = $"파괴 {destroyed}개  /  남은 포탈 {remaining}개";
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
        totalTimerPanel = panel;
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
        headline.enableAutoSizing = true;
        headline.fontSizeMin = 24f;
        headline.fontSizeMax = 38f;
        Place(headline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(compactPanelSize.x - 24f, 48f), new Vector2(0.5f, 1f));

        RectTransform track = NewRect("ProgressTrack", panel);
        Place(track, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(compactPanelSize.x - 40f, 10f), new Vector2(0.5f, 0f));
        Image trackImage = track.gameObject.AddComponent<Image>();
        trackImage.color = holoFrame;
        RectTransform fill = NewRect("ProgressFill", track);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        progressFill = fill.gameObject.AddComponent<Image>();
        progressFill.type = Image.Type.Simple;
        progressFill.color = holoCorner;
    }

    private void BuildDayNightPanel()
    {
        RectTransform panel = NewRect(
            "DayNightPanel",
            canvasRoot.transform);
        dayNightPanel = panel;
        Place(
            panel,
            new Vector2(0.5f, 1f),
            new Vector2(
                0f,
                -topMargin - compactPanelSize.y - 8f),
            new Vector2(380f, 84f),
            new Vector2(0.5f, 1f));

        Image background =
            panel.gameObject.AddComponent<Image>();

        background.color = holoPanel;
        background.raycastTarget = false;

        BuildFrame(panel);

        // 낮과 밤 아이콘
        RectTransform iconRect =
            NewRect("DayNightIcon", panel);

        Place(
            iconRect,
            new Vector2(0f, 0.5f),
            new Vector2(14f, 0f),
            new Vector2(64f, 64f),
            new Vector2(0f, 0.5f));

        dayNightIcon =
            iconRect.gameObject.AddComponent<Image>();

        dayNightIcon.sprite = daySprite;
        dayNightIcon.preserveAspect = true;
        dayNightIcon.raycastTarget = false;

        // 현재 시간대
        phaseText = NewText(
            "PhaseText",
            panel,
            "낮 · 탐색 시간",
            23f,
            dayColor,
            TextAlignmentOptions.Left);

        Place(
            phaseText.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(90f, -10f),
            new Vector2(175f, 32f),
            new Vector2(0f, 1f));

        // 다음 시간대까지 남은 시간
        phaseTimerText = NewText(
            "PhaseTimer",
            panel,
            "01:30",
            32f,
            holoText,
            TextAlignmentOptions.Right);

        Place(
            phaseTimerText.rectTransform,
            new Vector2(1f, 1f),
            new Vector2(-14f, -10f),
            new Vector2(100f, 38f),
            new Vector2(1f, 1f));

        // 낮과 밤 진행 게이지
        RectTransform track = NewRect(
            "PhaseProgressTrack",
            panel);

        Place(
            track,
            new Vector2(0f, 0f),
            new Vector2(90f, 17f),
            new Vector2(276f, 7f),
            new Vector2(0f, 0f));

        Image trackImage =
            track.gameObject.AddComponent<Image>();

        trackImage.color =
            new Color(0.3f, 0.22f, 0.17f, 1f);

        trackImage.raycastTarget = false;

        RectTransform fill =
            NewRect("PhaseProgressFill", track);

        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);

        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        phaseProgressFill =
            fill.gameObject.AddComponent<Image>();

        phaseProgressFill.color = dayColor;
        phaseProgressFill.raycastTarget = false;
    }


    // 얇은 주황색 테두리와 네 모서리 브래킷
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
        if (timeManager == null)
            timeManager =
                SurvivalTimeManager.Instance;

        if (timeManager == null || headline == null)
            return;

        if (waveSystem != null &&
            (waveSystem.IsGameOver ||
             waveSystem.IsCleared))
        {
            if (canvasRoot != null)
                canvasRoot.SetActive(false);

            return;
        }

        var siege = PortalSiegeManager.Instance;
        UpdatePortalPanel(siege);

        // 전체 15분 종료
        if (timeManager.IsFinished)
        {
            // 최종 보스전에서는 주황색 테마 복구
            ApplyDayNightTheme(false);

            headline.color = holoBoss;

            headline.text =
                waveSystem != null &&
                waveSystem.FinalBossSpawned
                ? "최종 결전 · 마왕을 처치하라"
                : "경고 · 마왕 강림";

            SetGaugeProgress(0f);

            if (dayNightPanel != null)
                dayNightPanel.gameObject.SetActive(false);

            return;
        }

        bool night = timeManager.IsNight;

        // 낮과 밤에 따라 두 UI 상자의 색상 변경
        ApplyDayNightTheme(night);

        if (siege && siege.IsBoundaryLocked)
        {
            headline.color = night ? nightText : holoText;
            headline.text = siege.IsSecondStage ? "습격을 버텨내세요" : "포탈을 부수세요";
        }
        else if (timeManager.IsFinalBossPreparing)
        {
            float pulse = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
            ShowCountdown("마왕 출현까지 · 준비", timeManager.FinalBossPreparationRemaining, pulse);
        }
        else
        {
            float pulse = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
            ShowCountdown("마왕 출현까지", timeManager.TotalRemaining, pulse);
        }

        SetGaugeProgress(timeManager.IsFinalBossPreparing
            ? timeManager.FinalBossPreparationProgress
            : timeManager.TotalProgress);

        // 낮과 밤 스프라이트 변경
        if (dayNightIcon != null)
        {
            dayNightIcon.sprite =
                night ? nightSprite : daySprite;

            dayNightIcon.enabled =
                dayNightIcon.sprite != null;
        }

        // 현재 시간대 표시
        if (phaseText != null)
        {
            phaseText.text =
                night ? "밤 · 몬스터 습격"
                      : "낮 · 탐색 시간";
        }

        // 낮과 밤 주기 카운트다운
        if (phaseTimerText != null)
        {
            phaseTimerText.text =
                Format(timeManager.PhaseRemaining);
        }

        // 낮과 밤 주기 진행 게이지
        if (phaseProgressFill != null)
        {
            phaseProgressFill.rectTransform.localScale =
                new Vector3(
                    timeManager.PhaseProgress,
                    1f,
                    1f);
        }
    }



    // 남은 시간이 적으면 경고색으로 깜박임
    private void ShowCountdown(string label, float remaining, float pulse)
    {
        bool night =  timeManager != null && timeManager.IsNight;
        Color labelColor =   night ? nightDim : holoDim;
        Color normalColor = night ? nightText : holoText;

        bool hurry = remaining >= 0f && remaining <= hurrySeconds;
        Color valueColor = hurry ? new Color(holoWarn.r, holoWarn.g, holoWarn.b, pulse) : normalColor;
        headline.color = Color.white;
        headline.text = $"<color=#{Hex(labelColor)}>{label}</color>  " +
                        $"<color=#{ColorUtility.ToHtmlStringRGBA(valueColor)}>{Format(remaining)}</color>";
    }

    private void ShowUnknownCountdown(string label, float pulse)
    {
        Color valueColor = new Color(holoBoss.r, holoBoss.g, holoBoss.b, pulse);
        headline.color = Color.white;
        headline.text = $"<color=#{Hex(holoDim)}>{label}</color>  " +
                        $"<color=#{ColorUtility.ToHtmlStringRGBA(valueColor)}>???초</color>";
    }

    private float GetCountdownProgress()
    {
        float duration;
        float remaining;
        switch (waveSystem.Phase)
        {
            case WaveSystem.WavePhase.Prepare:
                duration = waveSystem.firstWaveDelay;
                remaining = waveSystem.PhaseRemaining;
                break;
            case WaveSystem.WavePhase.Break:
                Wave current = waveSystem.CurrentWaveData;
                duration = current != null ? current.waveDelay : 0f;
                remaining = waveSystem.PhaseRemaining;
                break;
            case WaveSystem.WavePhase.Wave:
                if (waveSystem.BossSpawnedThisWave) return 0f;
                Wave active = waveSystem.CurrentWaveData;
                duration = active != null ? active.maxDuration : 0f;
                remaining = waveSystem.PhaseRemaining;
                break;
            case WaveSystem.WavePhase.NotStarted:
                return 1f;
            default:
                return 1f;
        }

        if (duration <= 0f) return remaining > 0f ? 1f : 0f;
        return Mathf.Clamp01(remaining / duration);
    }

    private void SetGaugeProgress(float remainingRatio)
    {
        RectTransform fillRect = progressFill.rectTransform;
        fillRect.localScale = new Vector3(Mathf.Clamp01(remainingRatio), 1f, 1f);
    }

    // ===================== 도우미 =====================
    private static string Format(float seconds)
    {
        int s = Mathf.Max( 0, Mathf.CeilToInt(seconds));

        int minutes = s / 60;
        int remainingSeconds = s % 60;

        return $"{minutes:00}:{remainingSeconds:00}";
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

    private void ApplyDayNightTheme(bool night)
    {
        Color panelColor =
            night ? nightPanel : holoPanel;

        Color frameColor =
            night ? nightFrame : holoFrame;

        Color cornerColor =
            night ? nightCorner : holoCorner;

        Color trackColor =
            night ? nightTrack : holoFrame;

        if (portalPanel.gameObject.activeSelf)
        {
            ApplyPanelTheme(portalPanel, panelColor, frameColor, cornerColor, trackColor);
            portalTitle.color = night ? nightCorner : holoWarn;
            portalHint.color = night ? nightDim : holoText;
            portalCounts.color = night ? nightText : holoText;
        }

        // 전체 15분 카운트다운 상자
        ApplyPanelTheme(
            totalTimerPanel,
            panelColor,
            frameColor,
            cornerColor,
            trackColor);

        // 낮과 밤 주기 카운트다운 상자
        ApplyPanelTheme(
            dayNightPanel,
            panelColor,
            frameColor,
            cornerColor,
            trackColor);

        if (progressFill != null)
            progressFill.color = cornerColor;

        if (phaseProgressFill != null)
            phaseProgressFill.color = cornerColor;

        if (phaseText != null)
            phaseText.color =
                night ? nightDim : dayColor;

        if (phaseTimerText != null)
            phaseTimerText.color =
                night ? nightText : holoText;
    }

    private void ApplyPanelTheme(
        RectTransform panel,
        Color panelColor,
        Color frameColor,
        Color cornerColor,
        Color trackColor)
    {
        if (panel == null)
            return;

        // 상자 배경색
        Image background =
            panel.GetComponent<Image>();

        if (background != null)
            background.color = panelColor;

        // 테두리 및 모서리 색상
        foreach (Transform child in panel)
        {
            Image image = child.GetComponent<Image>();

            if (image == null)
                continue;

            if (child.name.StartsWith("Frame"))
            {
                image.color = frameColor;
            }
            else if (child.name == "Corner")
            {
                image.color = cornerColor;
            }
            else if (
                child.name == "ProgressTrack" ||
                child.name == "PhaseProgressTrack")
            {
                image.color = trackColor;
            }
        }
    }

}
