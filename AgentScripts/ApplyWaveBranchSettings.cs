using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Wave 브랜치(asdf, 3ff4e07) TestScene 1의 WaveSystem 설정을 Alpha 씬에 그대로 입력
public static class ApplyWaveBranchSettings
{
    const string ScenePath = "Assets/Scenes/Alpha.unity";

    // Wave 브랜치와 같은 순서의 몹 목록 (11종)
    static readonly string[] Prefabs =
    {
        "Enemy/Zombie1", "Goblin", "Slime", "Skeleton", "Ghost", "Centaurus",
        "Medusa", "Vampire", "Giant", "Necromancer", "DemonKing",
    };

    // 웨이브별 출현 비율 (0 = 등장 안 함 → enabled 0, EnemyCount 1)
    static readonly int[][] Ratios =
    {
        //          Zom Gob Sli Ske Gho Cen Med Vam Gia Nec Dem
        new[] {      0,  5,  5,  0,  0,  0,  0,  0,  0,  0,  0 },
        new[] {      5,  0,  0,  5,  5,  0,  0,  0,  0,  1,  0 },
        new[] {      0,  5,  0,  5,  5,  0,  0,  0,  0,  0,  0 },
        new[] {      0,  0,  0,  0,  0,  0,  5,  5,  1,  0,  0 },
        new[] {      5,  5,  5,  5,  5,  1,  5,  5,  0,  0,  1 },
    };
    static readonly float[] Durations = { 120f, 180f, 120f, 180f, 240f };
    static readonly float[] Rests = { 30f, 20f, 60f, 60f, 0f };
    static readonly string[] TitleGuids =
    {
        "0d6ad9f592024ff3a5c348bbcdfa7df2", "911133755e374356991140add5008dbd", "9a59d0953a1f422d9aba70232a72048f",
        "058bf522b4774ee1884dd5e45752a6cd", "5063a087f5124496b4a8dfad27d52e9e",
    };

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        Scene active = SceneManager.GetActiveScene();
        if (active.isDirty) return "ABORT: 열린 씬에 저장 안 된 변경이 있음: " + active.path;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var ws = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        if (ws == null) return "ABORT: WaveSystem 없음";

        var prefabs = new GameObject[Prefabs.Length];
        for (int i = 0; i < Prefabs.Length; i++)
        {
            prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/" + Prefabs[i] + ".prefab");
            if (prefabs[i] == null) return "ABORT: 프리팹 없음 " + Prefabs[i];
        }

        var waves = new Wave[Ratios.Length];
        string log = "";
        for (int w = 0; w < waves.Length; w++)
        {
            var monsters = new Monster[Prefabs.Length];
            log += $"W{w + 1} {Durations[w]}s rest {Rests[w]}s: ";
            for (int i = 0; i < Prefabs.Length; i++)
            {
                int r = Ratios[w][i];
                monsters[i] = new Monster { enabled = r > 0, EnemyCount = r > 0 ? r : 1, enemyPrefab = prefabs[i] };
                if (r > 0) log += $"{prefabs[i].name}:{r} ";
            }
            waves[w] = new Wave { monster = monsters, durationSeconds = Durations[w], restAfterSeconds = Rests[w] };
            log += "\n";
        }

        Undo.RecordObject(ws, "Apply Wave branch settings");
        ws.waves = waves;
        ws.initialDelaySeconds = 30f;
        ws.spawnIntervalSeconds = 2f;
        ws.announcementSettings = new WaveAnnouncementSettings
        {
            enabled = true, displaySize = new Vector2(1120f, 400f),
            appearDuration = 0.9f, holdDuration = 1.2f, disappearDuration = 0.8f, pixelColumns = 200,
        };
        WaveStartAnnouncement[] titles =
        {
            ws.firstWaveAnnouncement = new WaveStartAnnouncement(), ws.secondWaveAnnouncement = new WaveStartAnnouncement(),
            ws.thirdWaveAnnouncement = new WaveStartAnnouncement(), ws.fourthWaveAnnouncement = new WaveStartAnnouncement(),
            ws.fifthWaveAnnouncement = new WaveStartAnnouncement(),
        };
        for (int i = 0; i < titles.Length; i++)
        {
            titles[i].artwork = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(TitleGuids[i]));
            log += $"title{i + 1}={(titles[i].artwork != null ? titles[i].artwork.name : "NULL")} ";
        }
        if (ws.playerTarget == null)
        {
            var pm = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            if (pm != null) ws.playerTarget = pm.transform;
        }
        log += $"\nplayerTarget={(ws.playerTarget ? ws.playerTarget.name : "NULL")}";

        EditorUtility.SetDirty(ws);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"saved {scene.path}, initialDelay=30 spawnInterval=2\n" + log;
    }
}
