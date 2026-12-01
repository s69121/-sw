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

    private sealed class TrackedBoss { public Enemy enemy; public bool appeared, final; public StoryBook.BossLines lines; }
    private readonly List<TrackedBoss> bosses = new List<TrackedBoss>();
    private readonly HashSet<Enemy> seen = new HashSet<Enemy>();

    private void Start()
    {
        waves = StoryManager.Instance != null ? StoryManager.Instance.Waves : FindAnyObjectByType<WaveSystem>();
        book = StoryBook.Get();
    }

    private void Update()
    {
        if (waves == null || book == null || waves.IsCleared || waves.IsGameOver) return;

        // 밤 시작: 웨이브 알림 연출이 끝나고 전투가 시작된 뒤
        if (waves.Phase == WaveSystem.WavePhase.Wave && waves.CurrentWave != lastNight && !BossEntranceSequence.IsPlaying)
        {
            lastNight = waves.CurrentWave;
            int i = lastNight - 1;
            if (book.nightStart != null && i >= 0 && i < book.nightStart.Length) StorySubtitles.Play(book.nightStart[i]);
        }

        CheckFirstTower();
        CheckBosses();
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
            bosses.Add(new TrackedBoss { enemy = e, final = e.IsFinalBoss, lines = book.FindBoss(e.DisplayName) });
        }

        for (int i = bosses.Count - 1; i >= 0; i--)
        {
            var b = bosses[i];
            bool dead = b.enemy == null || b.enemy.health <= 0f;
            if (!b.appeared && !dead && !BossEntranceSequence.IsPlaying)
            {
                b.appeared = true;
                if (b.lines == null) { }
                else if (b.final) StartCoroutine(FinalBossDialogue(b.lines.onAppear));   // 마왕: 멈추고 대화창
                else StorySubtitles.Play(b.lines.onAppear, true);
            }
            if (!dead) continue;
            // 최종 보스가 쓰러지면 엔딩(EndingWatcher)이 이어받음
            if (!b.final && b.lines != null) StorySubtitles.Play(b.lines.onDefeated, true);
            bosses.RemoveAt(i);
        }
    }
}
