using System.Collections.Generic;
using UnityEngine;

// 게임 중 스토리 자막을 띄우는 감독.
//   - 밤(웨이브)이 시작될 때 / 처음 탑을 세웠을 때 / 보스 등장·처치 때 StoryBook의 대사를 자동 자막으로 보여 줌
//   - 마왕 등장 대사만 게임을 멈추고 클릭으로 넘기는 대화창으로 보여 줌
//   - WaveSystem 코드는 건드리지 않고 상태만 읽음. StoryManager가 자동으로 붙여 줌.
[DisallowMultipleComponent]
public sealed class StoryDirector : MonoBehaviour
{
    private WaveSystem waves;
    private StoryBook book;
    private int lastNight;
    private bool firstTowerShown;
    private int startTowerCount = -1;
    private float nextTowerCheck;

    private sealed class TrackedBoss
    {
        public Enemy enemy;
        public bool appeared, final, spoke;
        public StoryBook.BossLines lines;
        public QuestManager.PortalQuest portal;   // 포탈을 지키는 보스면 그 포탈 (구역 보스가 다 모이면 대사)
    }
    private readonly List<TrackedBoss> bosses = new List<TrackedBoss>();
    private readonly HashSet<Enemy> seen = new HashSet<Enemy>();
    private readonly HashSet<QuestManager.PortalQuest> portalLinesPlayed = new HashSet<QuestManager.PortalQuest>();

    private void Start()
    {
        waves = StoryManager.Instance != null ? StoryManager.Instance.Waves : FindAnyObjectByType<WaveSystem>();
        book = StoryBook.Get();
    }

    // ───── 포탈 안정화 방송 ─────
    // 안정화는 보스가 죽는 순간 일어나고, 같은 때 보스 처치 대사가 앞 자막을 끊고 나오므로
    // 방송은 잠깐 뒤에 '이어서' 나오게 함 (보스 처치 대사 → 방송)
    private StoryBook.Scene pendingRadio;
    private float pendingRadioAt;

    private void OnEnable()
    {
        QuestManager.PortalCaptured += OnPortalStabilized;
        PortalSiegeManager.AreaEntered += OnPortalEntered;
    }

    private void OnDisable()
    {
        QuestManager.PortalCaptured -= OnPortalStabilized;
        PortalSiegeManager.AreaEntered -= OnPortalEntered;
    }

    // 경계 앞에서 F로 포탈 구역에 들어갔을 때
    private void OnPortalEntered(string zone)
    {
        if (book == null) book = StoryBook.Get();
        StoryBook.Scene scene = book?.FindPortal(zone)?.onEnter;
        if (scene != null && !scene.IsEmpty) StorySubtitles.Play(scene, true);
    }

    // ───── 밤 시작 대사 (새 시간 진행: SurvivalTimeManager의 낮·밤) ─────
    private int nightCount;
    private bool wasNight;

    private void CheckNightStart()
    {
        SurvivalTimeManager time = SurvivalTimeManager.Instance;
        bool night = time.HasStarted && time.IsNight && !time.IsFinished;
        if (night && !wasNight && !BossEntranceSequence.IsPlaying)
        {
            nightCount++;
            int i = nightCount - 1;
            if (book.nightStart != null && i < book.nightStart.Length) StorySubtitles.Play(book.nightStart[i]);
        }
        if (!BossEntranceSequence.IsPlaying) wasNight = night;
    }

    private void OnPortalStabilized(QuestManager.PortalQuest portal)
    {
        if (book == null) book = StoryBook.Get();
        int order = QuestManager.Instance != null ? QuestManager.Instance.StabilizeOrder(portal.zoneName) : 0;
        if (book?.stabilizeRadio == null || order < 1 || order > book.stabilizeRadio.Length) return;
        pendingRadio = book.stabilizeRadio[order - 1];
        pendingRadioAt = Time.unscaledTime + 0.4f;
    }

    private void PlayPendingRadio()
    {
        if (pendingRadio == null || Time.unscaledTime < pendingRadioAt || BossEntranceSequence.IsPlaying) return;
        if (!pendingRadio.IsEmpty) StorySubtitles.Play(pendingRadio);
        pendingRadio = null;
    }

    private void Update()
    {
        if (book == null) return;
        PlayPendingRadio();
        // 보스 대사는 웨이브 시스템과 상관없이 (어디서 소환된 보스든) 동작
        if (waves == null || (!waves.IsCleared && !waves.IsGameOver)) CheckBosses();
        if (waves == null || waves.IsCleared || waves.IsGameOver) return;

        // 밤 시작: 시간 진행(SurvivalTimeManager)이 있으면 그 낮·밤을, 없으면 예전 웨이브 번호를 따름
        if (SurvivalTimeManager.Instance != null) CheckNightStart();
        else if (waves.Phase == WaveSystem.WavePhase.Wave && waves.CurrentWave != lastNight && !BossEntranceSequence.IsPlaying)
        {
            lastNight = waves.CurrentWave;
            int i = lastNight - 1;
            if (book.nightStart != null && i >= 0 && i < book.nightStart.Length) StorySubtitles.Play(book.nightStart[i]);
        }

        CheckFirstTower();
    }

    private void CheckFirstTower()
    {
        if (firstTowerShown || Time.unscaledTime < nextTowerCheck) return;
        nextTowerCheck = Time.unscaledTime + 0.5f;
        int count = FindObjectsByType<Tower>(FindObjectsSortMode.None).Length;
        if (startTowerCount < 0) { startTowerCount = count; return; }   // 처음부터 놓인 탑은 제외
        if (count <= startTowerCount) return;
        firstTowerShown = true;
        StorySubtitles.Play(book.firstTower);
    }

    // 마왕 등장 연출이 끝나면 게임을 멈추고, 프롤로그처럼 클릭으로 넘기는 대화창을 띄움.
    // 화면을 살짝 어둡게만 해서 뒤의 마왕이 보이게 함. Esc로 건너뛸 수 있음.
    private System.Collections.IEnumerator FinalBossDialogue(StoryBook.Scene scene)
    {
        if (scene == null || scene.IsEmpty) yield break;
        StorySubtitles.Clear();
        PauseManager.Request(this);
        var canvas = ScreenKit.CreateCanvas("Final Boss Dialogue", 31000);
        try
        {
            var shade = ScreenKit.Box("Shade", canvas.transform, new Color(0f, 0f, 0f, 0f));
            ScreenKit.Stretch(shade.rectTransform);
            shade.raycastTarget = true;   // 뒤의 게임 클릭 막기
            var dialogue = StoryDialogue.Create(canvas.transform);

            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                shade.color = new Color(0.05f, 0f, 0.02f, 0.55f * t / 0.4f);
                yield return null;
            }
            yield return dialogue.Play(scene, null);
            yield return dialogue.Hide();
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                shade.color = new Color(0.05f, 0f, 0.02f, 0.55f * (1f - t / 0.3f));
                yield return null;
            }
        }
        finally
        {
            if (canvas != null) Destroy(canvas.gameObject);
            PauseManager.Release(this);
        }
    }

    private void OnDestroy() => PauseManager.Release(this);

    private void CheckBosses()
    {
        foreach (Enemy e in Enemy.ActiveEnemies)
        {
            if (e == null || (!e.IsMidBoss && !e.IsFinalBoss) || !seen.Add(e)) continue;
            bosses.Add(new TrackedBoss
            {
                enemy = e,
                final = e.IsFinalBoss,
                // 마왕이 불러낸 중간보스는 대사 없음 (30초마다 같은 대사가 반복되지 않게)
                lines = e.SummonedByFinalBoss ? null : book.FindBoss(e.DisplayName),
                portal = QuestManager.Instance != null && !e.SummonedByFinalBoss ? QuestManager.Instance.ActivePortalFor(e) : null,
            });
        }

        for (int i = bosses.Count - 1; i >= 0; i--)
        {
            var b = bosses[i];
            bool dead = b.enemy == null || b.enemy.health <= 0f;
            if (!b.appeared && !dead && !BossEntranceSequence.IsPlaying)
            {
                b.appeared = true;
                if (b.portal != null)
                {
                    // 포탈 보스: 아래 CheckPortalAppear에서 구역 보스가 다 모이면. 이미 따로 말하기로 했으면 바로
                    if (portalSplit.Contains(b.portal)) Speak(b);
                    else if (!portalFirstSeen.ContainsKey(b.portal)) portalFirstSeen[b.portal] = Time.time;
                }
                else if (b.lines == null) { }
                else if (b.final) StartCoroutine(FinalBossDialogue(b.lines.onAppear));   // 마왕: 멈추고 대화창
                else Speak(b);
            }
            if (!dead) continue;
            // 연구소처럼 보스가 여럿인 포탈에서 다 모이기 전에 하나가 쓰러지면, 남은 보스는 각자 등장 대사
            if (b.portal != null && !portalLinesPlayed.Contains(b.portal)) Split(b.portal, b);
            // 최종 보스가 쓰러지면 엔딩(EndingWatcher)이 이어받음
            if (!b.final && b.lines != null) StorySubtitles.Play(b.lines.onDefeated, true);
            bosses.RemoveAt(i);
        }

        CheckPortalAppear();
    }

    // ───── 포탈 보스 등장 대사 ─────
    // 포탈 2단계 습격의 중간보스(PortalSiegeManager 설정: 지금은 공장 = 거인, 연구소 = 네크로맨서 + 거인, 경찰서 = 없음)가
    // 모두 나타나면 대사가 나옴. 대사는 StoryBook '포탈 보스 등장 대사' (비어 있으면 각 보스의 등장 대사를 이어서). 포탈마다 한 번만.
    // 보스가 여럿인데 다 모이기 전에 하나가 쓰러지거나 20초가 지나면, 각자 자기 등장 대사를 함.
    private void CheckPortalAppear()
    {
        if (BossEntranceSequence.IsPlaying) return;
        foreach (var b in bosses.ToArray())
        {
            QuestManager.PortalQuest portal = b.portal;
            if (portal == null || !b.appeared || portalLinesPlayed.Contains(portal)) continue;
            if (!AllPortalBossesAppeared(portal))
            {
                // 습격은 한 마리씩 나오므로, 먼저 나온 보스가 너무 오래 기다리면 각자 등장 대사
                if (portalFirstSeen.TryGetValue(portal, out float since) && Time.time - since > PortalWaitSeconds)
                    Split(portal, null);
                continue;
            }
            portalLinesPlayed.Add(portal);
            foreach (var t in bosses) if (t.portal == portal) t.spoke = true;

            StoryBook.Scene scene = book.FindPortal(portal.zoneName)?.onAllAppear;
            if (scene == null || scene.IsEmpty) scene = JoinBossAppearLines(portal);
            if (scene != null && !scene.IsEmpty) StorySubtitles.Play(scene, true);
        }
    }

    private const float PortalWaitSeconds = 20f;
    private readonly HashSet<QuestManager.PortalQuest> portalSplit = new HashSet<QuestManager.PortalQuest>();
    private readonly Dictionary<QuestManager.PortalQuest, float> portalFirstSeen = new Dictionary<QuestManager.PortalQuest, float>();

    // 이 포탈의 보스는 이제부터 각자 등장 대사 (함께 나오는 대사는 쓰지 않음)
    private void Split(QuestManager.PortalQuest portal, TrackedBoss except)
    {
        portalLinesPlayed.Add(portal);
        portalSplit.Add(portal);
        foreach (var t in bosses)
            if (t != except && t.portal == portal && t.appeared && !t.spoke && t.enemy != null && t.enemy.health > 0f)
                Speak(t);
    }

    private static void Speak(TrackedBoss b)
    {
        b.spoke = true;
        if (b.lines?.onAppear != null && !b.lines.onAppear.IsEmpty) StorySubtitles.Play(b.lines.onAppear, true);
    }

    // 포탈의 보스 칸마다, 나타난(살아 있는) 보스가 하나씩 있는지 (같은 보스가 2칸이면 2마리 필요)
    private bool AllPortalBossesAppeared(QuestManager.PortalQuest portal)
    {
        if (portal.bosses == null || portal.bosses.Length == 0) return false;
        var used = new HashSet<TrackedBoss>();
        foreach (Enemy slot in portal.bosses)
        {
            if (slot == null) continue;
            TrackedBoss match = bosses.Find(t => t.appeared && !used.Contains(t) && t.portal == portal &&
                                                 t.enemy != null && QuestManager.IsSameEnemy(t.enemy, slot));
            if (match == null) return false;
            used.Add(match);
        }
        return true;
    }

    private StoryBook.Scene JoinBossAppearLines(QuestManager.PortalQuest portal)
    {
        var lines = new List<StoryBook.Line>();
        foreach (Enemy slot in portal.bosses)
        {
            StoryBook.BossLines bl = slot != null ? book.FindBoss(slot.DisplayName) : null;
            if (bl?.onAppear?.lines != null) lines.AddRange(bl.onAppear.lines);
        }
        return new StoryBook.Scene(lines.ToArray());
    }
}
