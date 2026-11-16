using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 밸런스 값 한 곳에서 적용 (적 프리팹 / 플레이어 / 재료 스폰 / 웨이브)
public static class ApplyBalance
{
    // 적: (프리팹, 체력, 이동속도, 공격력)  음수 = 그대로
    static readonly (string path, float hp, float speed, float dmg)[] Enemies =
    {
        ("Assets/pref/Goblin.prefab",          10f,  1.8f, 1f),
        ("Assets/pref/Slime.prefab",           25f,  0.75f, 1f),
        ("Assets/pref/Enemy/Zombie2.prefab",   25f,  1f,   1f),
        ("Assets/pref/Centaurus.prefab",       100f, 2.4f, 2f),
        ("Assets/pref/Skeleton.prefab",        5f,   0.8f, 1.5f),
        ("Assets/pref/Ghost.prefab",           120f, 1.3f, 3f),
        ("Assets/pref/Medusa.prefab",          240f, 1.1f, 0f),
        ("Assets/pref/Vampire.prefab",         320f, 1.2f, 6f),
        ("Assets/pref/Giant.prefab",           800f, 0.45f, 12f),
        ("Assets/pref/Necromancer.prefab",     1200f, 0.65f, 10f),
        ("Assets/pref/DemonKing.prefab",       3600f, 0.55f, 20f),
    };

    // ===================== 웨이브 =====================
    static GameObject P(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);
    static Monster M(string prefab, int count, float start, float dur, int group = 1, WaveSpawnArea area = WaveSpawnArea.ScreenEdge)
        => new Monster { enemyPrefab = P(prefab), EnemyCount = count, startTime = start, spawnDuration = dur, groupSize = group, spawnArea = area };

    const string Goblin = "Assets/pref/Goblin.prefab", Slime = "Assets/pref/Slime.prefab", Giant = "Assets/pref/Giant.prefab",
        Zombie = "Assets/pref/Enemy/Zombie2.prefab", Centaur = "Assets/pref/Centaurus.prefab", Skeleton = "Assets/pref/Skeleton.prefab",
        Ghost = "Assets/pref/Ghost.prefab", Medusa = "Assets/pref/Medusa.prefab", Vampire = "Assets/pref/Vampire.prefab",
        Necro = "Assets/pref/Necromancer.prefab", Demon = "Assets/pref/DemonKing.prefab";

    static Wave[] Waves() => new[]
    {
        new Wave { name = "1. 고블린과 슬라임", maxDuration = 150f, waveDelay = 20f, monster = new[] {
            M(Goblin, 10, 10f, 120f, 2), M(Slime, 6, 30f, 100f, 2) } },
        new Wave { name = "2. 거인의 발소리", maxDuration = 180f, waveDelay = 20f, monster = new[] {
            M(Goblin, 10, 0f, 140f, 2), M(Zombie, 5, 10f, 130f, 1), M(Centaur, 3, 60f, 80f, 1),
            M(Giant, 1, 90f, 0f, 1, WaveSpawnArea.SpawnPoints) } },
        new Wave { name = "3. 뼈와 유령", maxDuration = 180f, waveDelay = 20f, monster = new[] {
            M(Goblin, 10, 0f, 140f, 2), M(Skeleton, 6, 10f, 130f, 2), M(Ghost, 3, 30f, 110f, 1) } },
        new Wave { name = "4. 죽은 자의 군주", maxDuration = 200f, waveDelay = 20f, monster = new[] {
            M(Goblin, 10, 0f, 160f, 2), M(Skeleton, 5, 15f, 130f, 1), M(Medusa, 2, 40f, 110f, 1), M(Vampire, 2, 60f, 100f, 1),
            M(Necro, 1, 90f, 0f, 1, WaveSpawnArea.SpawnPoints) } },
        new Wave { name = "5. 마왕 강림", maxDuration = 0f, waveDelay = 0f, monster = new[] {
            M(Goblin, 12, 0f, 160f, 2), M(Centaur, 4, 15f, 140f, 1), M(Ghost, 3, 25f, 120f, 1), M(Vampire, 3, 45f, 100f, 1),
            M(Demon, 1, 60f, 0f, 1, WaveSpawnArea.SpawnPoints) } },
    };

    // ===================== 플레이어 / 재료 =====================
    const float PlayerHP = 200f, PlayerSpeed = 4f;
    const int CommonPerMinute = 6;      // 기어 / 녹슨부품 / 철광석
    const float FirstWaveDelay = 30f;
    const float RegenPerSecond = 2f, RegenDelay = 4f;

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORT: playing";
        string log = "";
        foreach (var e in Enemies)
        {
            var go = PrefabUtility.LoadPrefabContents(e.path);
            var en = go.GetComponent<Enemy>();
            var so = new SerializedObject(en);
            if (e.hp > 0) { so.FindProperty("health").floatValue = e.hp; so.FindProperty("maxHealth").floatValue = e.hp; }
            if (e.speed > 0) so.FindProperty("moveSpeed").floatValue = e.speed;
            if (e.dmg >= 0) so.FindProperty("attackDamage").floatValue = e.dmg;
            if (e.path.EndsWith("Giant.prefab")) so.FindProperty("attackInterval").floatValue = 1.6f;
            if (e.path.EndsWith("Goblin.prefab")) so.FindProperty("attackInterval").floatValue = 1.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(go, e.path);
            PrefabUtility.UnloadPrefabContents(go);
            log += $"{System.IO.Path.GetFileNameWithoutExtension(e.path)} hp={e.hp} spd={e.speed} dmg={e.dmg}\n";
        }

        Scene scene = SceneManager.GetActiveScene();
        var player = GameObject.FindWithTag("Player");
        var ph = player.GetComponent<PlayerHealth>();
        if (ph == null) ph = player.AddComponent<PlayerHealth>();
        var pso = new SerializedObject(ph);
        pso.FindProperty("maxHealth").floatValue = PlayerHP;
        pso.FindProperty("regenPerSecond").floatValue = RegenPerSecond;
        pso.FindProperty("regenDelay").floatValue = RegenDelay;
        pso.ApplyModifiedProperties();
        var mso = new SerializedObject(player.GetComponent<PlayerMovement>()); mso.FindProperty("moveSpeed").floatValue = PlayerSpeed; mso.ApplyModifiedProperties();
        log += $"player hp={PlayerHP} speed={PlayerSpeed}\n";

        var sp = Object.FindAnyObjectByType<MaterialSpawner>(FindObjectsInactive.Include);
        foreach (var r in sp.rules)
        {
            bool common = string.IsNullOrEmpty(r.zoneName);
            r.overrideSettings = common;
            r.interval = 60f;
            r.count = common ? CommonPerMinute : sp.spawnCount;
        }
        EditorUtility.SetDirty(sp);
        log += $"common materials {CommonPerMinute}/min, others {sp.spawnCount}/{sp.spawnInterval}s\n";

        var ws = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        ws.waves = Waves();
        ws.firstWaveDelay = FirstWaveDelay;
        ws.maxAliveEnemies = 30;
        ws.enemiesBlockPlayer = false;
        EditorUtility.SetDirty(ws);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return log + "saved";
    }
}
