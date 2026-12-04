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
    private Image accent;
    private RectTransform panel;
    private float alpha, pop;

    // TIP 상자 높이: 평소(화면 맨 아래) / 자막이 떠 있을 때(자막 바로 위)
    private const float BottomY = 12f, RaisedY = 114f;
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

        // 웨이브가 시작되면 잠깐 그 웨이브의 목표(버티기 / 보스 처치)를 TIP으로 보여 줌
        CheckWaveStart();
        string tip = Time.unscaledTime < waveTipUntil ? waveTip : quest?.tip;

        // TIP 상자: 일시정지 화면(프롤로그 등)이 끝난 뒤에만
        bool show = book != null && book.tutorialEnabled && !string.IsNullOrWhiteSpace(tip);
        if (show && !PauseManager.IsPaused) SetHint(tip);
        else if (!show) currentHint = null;

        if (panel == null) return;
        float target = show && currentHint != null ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime * 5f);
        group.alpha = BossEntranceSequence.IsPlaying ? 0f : alpha;

        // 평소에는 화면 맨 아래, 방송·대사 자막이 떠 있는 동안만 자막 위로 비켜 줌
        float targetY = StorySubtitles.IsShowing ? RaisedY : BottomY;
        Vector2 pos = panel.anchoredPosition;
        pos.y = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
        panel.anchoredPosition = pos;

        // 새 안내가 나오면 살짝 튀어나오고, 왼쪽 띠가 천천히 숨 쉬듯 깜빡임
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 4f);
        panel.localScale = Vector3.one * (1f + pop * pop * 0.06f);
        Color c = accent.color;
        c.a = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
        accent.color = c;
    }

    // ───────── 웨이브 목표 TIP ─────────
    private WaveSystem waves;
    private int lastWaveTip;
    private string waveTip;
    private float waveTipUntil;

    private void CheckWaveStart()
    {
        if (book == null) return;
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
        Color gold = ScreenKit.Hex(0xffb35a);

        var box = ScreenKit.Box("Hint", canvas.transform, ScreenKit.Hex(0x0c0909, 0.88f));
        panel = ScreenKit.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(820f, 50f),
            new Vector2(0f, StorySubtitles.IsShowing ? RaisedY : BottomY), new Vector2(0.5f, 0f));
        group = box.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        accent = ScreenKit.Box("Accent", box.transform, gold);
        var a = accent.rectTransform;
        a.anchorMin = new Vector2(0f, 0f); a.anchorMax = new Vector2(0f, 1f); a.pivot = new Vector2(0f, 0.5f);
        a.sizeDelta = new Vector2(6f, 0f); a.anchoredPosition = Vector2.zero;

        var tag = ScreenKit.Text("Tag", box.transform, "TIP", 15f, gold, TextAlignmentOptions.Left);
        tag.fontStyle = FontStyles.Bold;
        tag.characterSpacing = 4f;
        ScreenKit.Place(tag.rectTransform, new Vector2(0f, 0.5f), new Vector2(50f, 40f), new Vector2(20f, 0f), new Vector2(0f, 0.5f));

        hintText = ScreenKit.Text("Body", box.transform, "", 18f, ScreenKit.Hex(0xf2ebe2), TextAlignmentOptions.Left);
        hintText.textWrappingMode = TextWrappingModes.Normal;
        hintText.enableAutoSizing = true;
        hintText.fontSizeMin = 12f;
        hintText.fontSizeMax = 18f;
        ScreenKit.Place(hintText.rectTransform, new Vector2(0f, 0.5f), new Vector2(740f, 44f), new Vector2(70f, 0f), new Vector2(0f, 0.5f));
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel.root.gameObject);
    }
}
