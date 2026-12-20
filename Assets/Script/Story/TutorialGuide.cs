using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 퀘스트와 연동되는 TIP 상자 + 튜토리얼 자막.
//   - 지금 진행 중인 퀘스트의 'TIP 안내'(QuestManager Inspector)를 화면 아래 TIP 상자에 보여 줌
//   - 웨이브가 시작되면 몇 초 동안 그 웨이브의 목표(버티기 / 보스 처치 / 마왕 처치)를 대신 보여 줌
//   - 튜토리얼 퀘스트가 시작될 때 주인공 자막(StoryBook)을 재생
//       설계도 획득 → tutorialStart / 제작창 열기 → tutorialFirstBlueprint / 지도에서 아이템 확인 → tutorialTracked
// 게임을 멈추지 않음. WaveSystem 코드는 건드리지 않음. StoryManager가 자동으로 붙여 줌.
[DisallowMultipleComponent]
public sealed class TutorialGuide : MonoBehaviour
{
    private StoryBook book;
    private QuestDefinition lastQuest;
    private bool firstCheck = true;
    private readonly HashSet<QuestType> storyPlayed = new HashSet<QuestType>();

    private CanvasGroup group;
    private TMP_Text hintText;
    private Image badge;
    private readonly List<Image> frame = new List<Image>();
    private RectTransform panel;
    private float alpha, pop;
    private bool hiddenBySubtitle;

    // 퀘스트 창·웨이브 타이머와 같은 주황 홀로그램 패널 (QuestTrackerUI와 같은 색)
    private static readonly Color PanelColor = new Color(0.12f, 0.045f, 0.018f, 0.96f);
    private static readonly Color FrameColor = new Color(1f, 0.38f, 0.08f, 0.62f);
    private static readonly Color CornerColor = new Color(1f, 0.52f, 0.12f, 1f);
    private static readonly Color BadgeColor = new Color(1f, 0.52f, 0.12f, 1f);

    private const float BottomY = 12f;
    private const float PanelWidth = 800f;
    private string currentHint;

    private void Start()
    {
        book = StoryBook.Get();
    }

    private void Update()
    {
        var quests = QuestManager.Instance;
        QuestDefinition quest = quests != null ? quests.CurrentQuest : null;

        // 퀘스트가 바뀌면 자막 (프롤로그·설계도 획득 화면 등 일시정지가 끝난 뒤)
        if ((quest != lastQuest || firstCheck) && !PauseManager.IsPaused && !BossEntranceSequence.IsPlaying)
        {
            firstCheck = false;
            lastQuest = quest;
            PlayStory(quest);
        }

        // 방송·대사 자막이 떠 있거나 M 지도가 열려 있는 동안은 TIP을 숨김 (자막 먼저 → 안내 다음 / 지도와 겹치지 않게)
        bool subtitle = StorySubtitles.IsShowing || MapOpen();
        if (subtitle && Time.unscaledTime < waveTipUntil)
        {
            // 웨이브 목표 안내가 자막에 가려졌으면 자막이 끝난 뒤 (남은 시간으로) 다시 보여 줌
            waveTipUntil = 0f;
            if (waveTipIsGoal) { pendingGoalTip ??= goalTemplate; waveTipIsGoal = false; }
            else { lastWaveTip = 0; lastTimePhase = -1; }
        }

        // 15분 시간 제한 안내 (시작 방송 → 첫 목표 → 안정화마다 다음 목표 → 5분 / 1분 경고)
        CheckGoals();
        // 웨이브가 시작되면 잠깐 그 웨이브의 목표(버티기 / 보스 처치)를 TIP으로 보여 줌
        if (!subtitle) CheckWaveStart();
        // 다른 TIP이 다 지나간 뒤에 목표 TIP을 이어서 보여 줌
        if (!subtitle && pendingGoalTip != null && Time.unscaledTime >= waveTipUntil && !PauseManager.IsPaused)
        {
            goalTemplate = pendingGoalTip;
            pendingGoalTip = null;
            float remaining = SurvivalTimeManager.Instance != null ? SurvivalTimeManager.Instance.TotalRemaining : 0f;
            waveTip = goalTemplate.Replace(ClockMark, Clock(remaining));
            waveTipIsGoal = true;
            waveTipUntil = Time.unscaledTime + book.waveTipSeconds;
        }
        // 포탈 안정화 중이면 그 안내가 퀘스트 TIP보다 먼저
        string portalTip = quests != null ? quests.CurrentPortalTip : null;
        string tip = Time.unscaledTime < waveTipUntil ? waveTip : portalTip ?? quest?.tip;
        // 마왕이 나오면 TIP 상자를 끔
        if (FinalBossOut()) tip = null;

        // TIP 상자: 일시정지 화면(프롤로그 등)이 끝난 뒤에만
        bool show = book != null && book.tutorialEnabled && !string.IsNullOrWhiteSpace(tip);
        if (show && !PauseManager.IsPaused) SetHint(tip);
        else if (!show) currentHint = null;

        if (panel == null) return;
        QuickCraftSpace.Fit(panel, PanelWidth);   // 오른쪽 아래 빠른 제작 칸과 겹치지 않게
        bool hasHint = show && currentHint != null;
        if (subtitle && hasHint) hiddenBySubtitle = true;
        else if (!subtitle && hiddenBySubtitle) { hiddenBySubtitle = false; if (hasHint) pop = 1f; }   // 자막이 끝나 다시 나타날 때 반짝

        // 스르르 사라지고 스르르 나타남
        float target = hasHint && !subtitle ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime * 4f);
        group.alpha = BossEntranceSequence.IsPlaying ? 0f : alpha;

        // 새 안내가 나오면 살짝 튀어나오며 테두리가 밝게 번쩍. TIP 배지는 천천히 숨 쉬듯 밝아졌다 어두워짐
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 2.5f);
        panel.localScale = Vector3.one * (1f + pop * pop * 0.05f);
        float flash = pop * pop;
        foreach (var f in frame)
        {
            Color baseColor = f.name == "Corner" ? CornerColor : FrameColor;
            f.color = Color.Lerp(baseColor, new Color(1f, 0.85f, 0.55f, 1f), flash);
        }
        Color b = BadgeColor;
        float breathe = 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 3f);
        badge.color = Color.Lerp(new Color(b.r * breathe, b.g * breathe, b.b * breathe, 1f), Color.white, flash * 0.5f);
    }

    // ───────── 웨이브 목표 TIP ─────────
    private WaveSystem waves;
    private int lastWaveTip;
    private string waveTip;
    private float waveTipUntil;

    private int lastTimePhase = -1;   // 0 = 낮, 1 = 밤, 2 = 마왕 준비, 3 = 마왕 등장
    private bool timeStarted;

    // ───────── 15분 시간 제한 안내 ─────────
    private bool goalStarted, warned5, warned1;
    private int lastStabilized = -1;
    private string pendingGoalTip, goalTemplate;
    private bool waveTipIsGoal;

    private void CheckGoals()
    {
        SurvivalTimeManager time = SurvivalTimeManager.Instance;
        QuestManager quests = QuestManager.Instance;
        if (book == null || time == null || quests == null || !time.HasStarted || QuestManager.HoldingWaves) return;
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;
        bool over = time.IsFinished || time.IsFinalBossPreparing;
        int done = quests.StabilizedCount, total = quests.StabilizeTotal;

        if (!goalStarted)
        {
            goalStarted = true;
            lastStabilized = done;
            if (over) return;
            int minutes = Mathf.Max(1, Mathf.RoundToInt(time.TotalRemaining / 60f));
            int prep = Mathf.CeilToInt(time.FinalBossPreparationDuration);
            StorySubtitles.Play(Format(book.timerStartRadio, minutes, prep));
            pendingGoalTip = book.firstGoalTip;
            // 이미 5분 / 1분 아래에서 시작했으면 그 경고는 생략
            warned5 = time.TotalRemaining <= 300f;
            warned1 = time.TotalRemaining <= 60f;
            return;
        }

        // 포탈을 하나 안정화할 때마다 다음 목표 (3곳을 다 하면 마왕 준비 TIP이 이어받음)
        if (done != lastStabilized)
        {
            lastStabilized = done;
            string next = NextZone(quests);
            if (next != null && done < total && !over && !string.IsNullOrWhiteSpace(book.nextGoalTip))
                pendingGoalTip = SafeFormat(book.nextGoalTip, next, ClockMark);   // 남은 시간은 실제로 보여 줄 때 채움
        }

        if (over) return;
        int left = Mathf.Max(0, total - done);
        if (!warned5 && time.TotalRemaining <= 300f) { warned5 = true; if (left > 0) StorySubtitles.Play(Format(book.fiveMinutesRadio, left)); }
        if (!warned1 && time.TotalRemaining <= 60f) { warned1 = true; StorySubtitles.Play(Format(book.oneMinuteRadio, left)); }
    }

    // 아직 안정화하지 않은 구역 중 퀘스트 목록에서 가장 앞에 있는 곳 (경찰서 → 공장 → 연구소)
    private static string NextZone(QuestManager quests)
    {
        if (quests.Portals == null) return null;
        foreach (var p in quests.Portals)
            if (p != null && !string.IsNullOrEmpty(p.zoneName) && !quests.IsPortalCaptured(p.zoneName)) return p.zoneName;
        return null;
    }

    private const string ClockMark = "\u0001";

    private static string Clock(float seconds)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{s / 60}:{s % 60:00}";
    }

    private static string SafeFormat(string format, params object[] args)
    {
        try { return string.Format(format, args); }
        catch (System.FormatException) { return format; }
    }

    // 방송 대사의 {0}을 채운 복사본
    private static StoryBook.Scene Format(StoryBook.Scene scene, params object[] args)
    {
        if (scene == null || scene.lines == null) return scene;
        var lines = new StoryBook.Line[scene.lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            var l = scene.lines[i];
            lines[i] = l == null ? null : new StoryBook.Line(l.speaker, SafeFormat(l.text, args), l.effect, l.seconds);
        }
        return new StoryBook.Scene(lines);
    }

    // 새 시간 진행(15분, 낮·밤 반복): 낮/밤이 바뀔 때, 마왕 준비·등장 때 TIP
    private bool CheckTimePhase()
    {
        SurvivalTimeManager time = SurvivalTimeManager.Instance;
        if (time == null) return false;
        if (!time.HasStarted || BossEntranceSequence.IsPlaying) return true;
        if (waves == null) waves = StoryManager.Instance != null ? StoryManager.Instance.Waves : FindAnyObjectByType<WaveSystem>();

        int phase = waves != null && waves.FinalBossSpawned ? 3
                  : time.IsFinalBossPreparing ? 2
                  : time.IsFinished ? 3
                  : time.IsNight ? 1 : 0;
        if (phase == lastTimePhase) return true;
        bool first = !timeStarted;
        timeStarted = true;
        lastTimePhase = phase;
        if (first && phase == 0) return true;   // 시작하자마자 낮 TIP은 생략 (퀘스트 TIP이 먼저)

        string format = phase switch { 0 => book.dayTip, 1 => book.nightTip, 2 => book.finalBossPrepTip, _ => book.finalBossTip };
        // 마왕이 나왔는데 안정화 못 한 포탈이 남아 있으면 "남은 구역에 들어갈 수 없음"을 덧붙임
        var qm = QuestManager.Instance;
        if (phase == 3 && qm != null && qm.StabilizedCount < qm.StabilizeTotal && !string.IsNullOrWhiteSpace(book.finalBossClosedTip))
            format += book.finalBossClosedTip;
        if (string.IsNullOrWhiteSpace(format)) return true;
        int seconds = Mathf.CeilToInt(time.FinalBossPreparationRemaining);
        try { waveTip = string.Format(format, seconds); }
        catch (System.FormatException) { waveTip = format; }
        waveTipUntil = Time.unscaledTime + book.waveTipSeconds;
        return true;
    }

    private void CheckWaveStart()
    {
        if (book == null) return;
        if (CheckTimePhase()) return;
        if (waves == null) waves = StoryManager.Instance != null ? StoryManager.Instance.Waves : FindAnyObjectByType<WaveSystem>();
        if (waves == null || waves.Phase != WaveSystem.WavePhase.Wave || waves.CurrentWave == lastWaveTip ||
            BossEntranceSequence.IsPlaying) return;
        lastWaveTip = waves.CurrentWave;

        // 이번 웨이브에 보스가 있는지 웨이브 설정을 읽어서 판단 (WaveSystem 코드는 건드리지 않음)
        bool midBoss = false, finalBoss = false;
        Wave data = waves.CurrentWaveData;
        if (data?.monster != null)
            foreach (Monster m in data.monster)
            {
                Enemy e = m != null && m.enabled && m.enemyPrefab != null ? m.enemyPrefab.GetComponent<Enemy>() : null;
                if (e == null) continue;
                finalBoss |= e.IsFinalBoss;
                midBoss |= e.IsMidBoss;
            }

        float left = waves.PhaseRemaining;
        int seconds = Mathf.CeilToInt(left >= 0f ? left : data != null ? data.maxDuration : 0f);
        string format = finalBoss ? book.waveTipFinalBoss : midBoss ? book.waveTipBoss : book.waveTipSurvive;
        if (string.IsNullOrWhiteSpace(format)) return;
        try { waveTip = string.Format(format, seconds); }
        catch (System.FormatException) { waveTip = format; }
        waveTipUntil = Time.unscaledTime + book.waveTipSeconds;
    }

    private bool FinalBossOut()
    {
        if (waves == null) waves = StoryManager.Instance != null ? StoryManager.Instance.Waves : FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        return waves != null && waves.FinalBossSpawned;
    }

    private MapUIManager mapUI;
    private bool MapOpen()
    {
        if (mapUI == null) mapUI = FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        return mapUI != null && mapUI.IsMapOpen;
    }

    private void PlayStory(QuestDefinition quest)
    {
        if (book == null || quest == null || !quest.tutorialOnly || !storyPlayed.Add(quest.type)) return;
        switch (quest.type)
        {
            case QuestType.ObtainBlueprint: StorySubtitles.Play(book.tutorialStart); break;
            case QuestType.OpenCraft: StorySubtitles.Play(book.tutorialFirstBlueprint); break;
            case QuestType.OpenMap: StorySubtitles.Play(book.tutorialTracked); break;
        }
    }

    private void SetHint(string hint)
    {
        if (panel == null) Build();
        if (hint == currentHint) return;
        currentHint = hint;
        hintText.text = hint;
        pop = 1f;
    }

    private void Build()
    {
        var canvas = ScreenKit.CreateCanvas("Tutorial Hint", 30600);

        // 화면 아래 가운데. 퀘스트 창과 같은 어두운 갈색 바탕 (덜 비치게)
        var box = ScreenKit.Box("Hint", canvas.transform, PanelColor);
        panel = ScreenKit.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(PanelWidth, 54f),
            new Vector2(0f, BottomY), new Vector2(0.5f, 0f));
        group = box.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        AddFrame(panel);

        // 왼쪽 "TIP" 배지 (주황 바탕에 어두운 글자)
        badge = ScreenKit.Box("Badge", box.transform, BadgeColor);
        ScreenKit.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(46f, 24f), new Vector2(14f, 0f), new Vector2(0f, 0.5f));
        var tag = ScreenKit.Text("Tag", badge.transform, "TIP", 15f, new Color(0.12f, 0.045f, 0.018f), TextAlignmentOptions.Center);
        tag.fontStyle = FontStyles.Bold;
        tag.characterSpacing = 2f;
        ScreenKit.Stretch(tag.rectTransform);

        hintText = ScreenKit.Text("Body", box.transform, "", 18f, new Color(1f, 0.9f, 0.76f), TextAlignmentOptions.Left);
        hintText.textWrappingMode = TextWrappingModes.Normal;
        hintText.enableAutoSizing = true;
        hintText.fontSizeMin = 12f;
        hintText.fontSizeMax = 18f;
        // 상자 폭이 줄어들어도 글자가 상자 안에 있도록 좌우로 늘어나게 (왼쪽 72 / 오른쪽 10 여백)
        RectTransform ht = hintText.rectTransform;
        ht.anchorMin = new Vector2(0f, 0.5f); ht.anchorMax = new Vector2(1f, 0.5f); ht.pivot = new Vector2(0f, 0.5f);
        ht.offsetMin = new Vector2(72f, -23f); ht.offsetMax = new Vector2(-10f, 23f);
    }

    // 웨이브 타이머·퀘스트 창과 같은 틀: 얇은 테두리 + 네 모서리 꺾쇠
    private void AddFrame(RectTransform parent)
    {
        const float edge = 1.5f, arm = 16f, thick = 3f;
        AddBar(parent, "Frame", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, edge), FrameColor);
        AddBar(parent, "Frame", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, edge), FrameColor);
        AddBar(parent, "Frame", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(edge, 0f), FrameColor);
        AddBar(parent, "Frame", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(edge, 0f), FrameColor);
        for (int cx = 0; cx <= 1; cx++)
            for (int cy = 0; cy <= 1; cy++)
            {
                var corner = new Vector2(cx, cy);
                AddBar(parent, "Corner", corner, corner, new Vector2(arm, thick), CornerColor);
                AddBar(parent, "Corner", corner, corner, new Vector2(thick, arm), CornerColor);
            }
    }

    private void AddBar(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 size, Color color)
    {
        var img = ScreenKit.Box(name, parent, color);
        RectTransform rt = img.rectTransform;
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot = new Vector2(aMin.x == aMax.x ? aMin.x : 0.5f, aMin.y == aMax.y ? aMin.y : 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        frame.Add(img);
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel.root.gameObject);
    }
}
