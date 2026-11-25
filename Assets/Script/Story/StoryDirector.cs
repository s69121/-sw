using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 게임 중 스토리 자막을 띄우는 감독.
//   - 밤(웨이브)이 시작될 때 / 처음 탑을 세웠을 때 / 보스 등장·처치 때 StoryBook의 대사를 자동 자막으로 보여 줌
//   - WaveSystem 코드는 건드리지 않고 상태만 읽음. 씬이 로드되면 WaveSystem 오브젝트에 자동으로 붙음.
[DisallowMultipleComponent]
[RequireComponent(typeof(WaveSystem))]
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (WaveSystem ws in root.GetComponentsInChildren<WaveSystem>(true))
                if (ws.GetComponent<StoryDirector>() == null)
                    ws.gameObject.AddComponent<StoryDirector>();
    }

    private void Awake()
    {
        waves = GetComponent<WaveSystem>();
        book = StoryBook.Get();
    }

    private void Update()
    {
        if (waves == null || waves.IsCleared || waves.IsGameOver) return;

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
                if (b.lines != null) StorySubtitles.Play(b.lines.onAppear, true);
            }
            if (!dead) continue;
            // 최종 보스가 쓰러지면 엔딩(EndingWatcher)이 이어받음
            if (!b.final && b.lines != null) StorySubtitles.Play(b.lines.onDefeated, true);
            bosses.RemoveAt(i);
        }
    }
}
