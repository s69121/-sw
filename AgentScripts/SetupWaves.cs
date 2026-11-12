using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupWaves
{
    static GameObject P(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

    static Monster M(string prefab, int count, float start, float dur, int group = 1, WaveSpawnArea area = WaveSpawnArea.ScreenEdge)
        => new Monster { enemyPrefab = P(prefab), EnemyCount = count, startTime = start, spawnDuration = dur, groupSize = group, spawnArea = area };

    const string Goblin = "Assets/pref/Goblin.prefab", Slime = "Assets/pref/Slime.prefab", Giant = "Assets/pref/Giant.prefab",
        Zombie = "Assets/pref/Enemy/Zombie2.prefab", Centaur = "Assets/pref/Centaurus.prefab", Skeleton = "Assets/pref/Skeleton.prefab",
        Ghost = "Assets/pref/Ghost.prefab", Medusa = "Assets/pref/Medusa.prefab", Vampire = "Assets/pref/Vampire.prefab",
        Necro = "Assets/pref/Necromancer.prefab", Demon = "Assets/pref/DemonKing.prefab";

    public static Wave[] Build() => new[]
    {
        new Wave { name = "1. 고블린과 슬라임", maxDuration = 180f, waveDelay = 20f, monster = new[] {
            M(Goblin, 10, 10f, 140f, 2), M(Slime, 6, 40f, 110f, 2) } },
        new Wave { name = "2. 거인의 발소리", maxDuration = 210f, waveDelay = 20f, monster = new[] {
            M(Goblin, 16, 0f, 170f, 2), M(Zombie, 14, 10f, 150f, 2), M(Centaur, 4, 80f, 80f, 1),
            M(Giant, 1, 120f, 0f, 1, WaveSpawnArea.SpawnPoints) } },
        new Wave { name = "3. 뼈와 유령", maxDuration = 210f, waveDelay = 20f, monster = new[] {
            M(Goblin, 16, 0f, 170f, 2), M(Skeleton, 10, 15f, 150f, 2), M(Ghost, 6, 40f, 130f, 1) } },
        new Wave { name = "4. 죽은 자의 군주", maxDuration = 240f, waveDelay = 20f, monster = new[] {
            M(Goblin, 18, 0f, 190f, 3), M(Skeleton, 8, 20f, 150f, 2), M(Medusa, 3, 60f, 120f, 1), M(Vampire, 3, 90f, 100f, 1),
            M(Necro, 1, 120f, 0f, 1, WaveSpawnArea.SpawnPoints) } },
        new Wave { name = "5. 마왕 강림", maxDuration = 0f, waveDelay = 0f, monster = new[] {
            M(Goblin, 20, 0f, 200f, 3), M(Centaur, 6, 20f, 160f, 2), M(Ghost, 6, 30f, 150f, 1), M(Vampire, 4, 60f, 120f, 1),
            M(Demon, 1, 90f, 0f, 1, WaveSpawnArea.SpawnPoints) } },
    };

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/TestScene 1.unity") return "ABORT: " + scene.path;
        var ws = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);

        // 스폰 포인트: 맵 네 모서리 + 네 변 가운데 (도로 위)
        GameObject root = GameObject.Find("WaveSpawnPoints");
        if (root == null) { root = new GameObject("WaveSpawnPoints"); SceneManager.MoveGameObjectToScene(root, scene); }
        for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        Vector2[] pts = { new(-64, -64), new(0, -64), new(64, -64), new(64, 0), new(64, 64), new(0, 64), new(-64, 64), new(-64, 0) };
        var list = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            var go = new GameObject($"SpawnPoint_{i}");
            go.transform.SetParent(root.transform, false);
            go.transform.position = pts[i];
            list[i] = go.transform;
        }

        ws.waves = Build();
        ws.spawnPoints = list;
        ws.spawnPointMinDistance = 30f;
        ws.maxAliveEnemies = 60;
        ws.firstWaveDelay = 5f;
        EditorUtility.SetDirty(ws);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        string s = "";
        foreach (var w in ws.waves) { s += w.name + ": "; foreach (var m in w.monster) s += $"{(m.enemyPrefab ? m.enemyPrefab.name : "NULL")}x{m.EnemyCount} "; s += "\n"; }
        return s + "saved";
    }
}
