#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EnemyAssetBuilder
{
    private const string EnemyRoot = "Assets/Enemies/Zombie";
    private const string WalkFolder = EnemyRoot + "/Sprites/Walk";
    private const string AttackFolder = EnemyRoot + "/Sprites/Attack";
    private const string SharedFolder = "Assets/Enemies/Shared";
    private const int WalkFrameCount = 6;
    private const int AttackFrameCount = 9;
    private const float FrameRate = 1000f / 130f;
    private const string GoblinRoot = "Assets/Enemies/Goblin";
    private const string GoblinWalkFolder = GoblinRoot + "/Sprites/Walk";
    private const string GoblinAttackFolder = GoblinRoot + "/Sprites/Attack";
    private const int GoblinWalkFrameCount = 8;
    private const int GoblinAttackFrameCount = 6;
    private const float GoblinFrameRate = 5f;

    [MenuItem("Tools/Enemies/Build Starter Zombie")]
    public static void BuildZombie()
    {
        EnsureFolder("Assets", "Enemies");
        EnsureFolder("Assets/Enemies", "Zombie");
        EnsureFolder(EnemyRoot, "Sprites");
        EnsureFolder(EnemyRoot + "/Sprites", "Walk");
        EnsureFolder(EnemyRoot + "/Sprites", "Attack");
        EnsureFolder("Assets/Enemies", "Shared");

        WriteFrameIfMissing(SharedFolder + "/HealthBarPixel.png", CreateHealthBarPixel());
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        for (int frame = 0; frame < WalkFrameCount; frame++)
            ConfigureSpriteImporter(WalkFolder + "/Zombie_Walk_R_" + frame.ToString("00") + ".png", 64);
        for (int frame = 0; frame < AttackFrameCount; frame++)
            ConfigureSpriteImporter(AttackFolder + "/Zombie_Attack_R_" + frame.ToString("00") + ".png", 64);
        ConfigureSpriteImporter(SharedFolder + "/HealthBarPixel.png", 1);

        Sprite[] walkFrames = LoadFrames(WalkFolder, "Zombie_Walk_R_", WalkFrameCount);
        Sprite[] attackFrames = LoadFrames(AttackFolder, "Zombie_Attack_R_", AttackFrameCount);
        Sprite healthBarPixel = AssetDatabase.LoadAssetAtPath<Sprite>(SharedFolder + "/HealthBarPixel.png");

        if (HasMissingFrame(walkFrames) || HasMissingFrame(attackFrames) || healthBarPixel == null)
        {
            Debug.LogError("Zombie frames did not import as expected. Check the generated PNG assets.");
            return;
        }

        ConfigureExistingPrefab("Assets/pref/Zombie1.prefab", walkFrames, attackFrames, healthBarPixel);
        ConfigureExistingPrefab("Assets/pref/Zombie2.prefab", walkFrames, attackFrames, healthBarPixel);
        AssetDatabase.SaveAssets();
        Debug.Log("Starter Zombie sprites and Inspector setup are ready.");
    }

    [MenuItem("Tools/Enemies/Build Goblin")]
    public static void BuildGoblin()
    {
        EnsureFolder("Assets/Enemies", "Goblin");
        EnsureFolder(GoblinRoot, "Sprites");
        EnsureFolder(GoblinRoot + "/Sprites", "Walk");
        EnsureFolder(GoblinRoot + "/Sprites", "Attack");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        for (int frame = 0; frame < GoblinWalkFrameCount; frame++)
            ConfigureSpriteImporter(GoblinWalkFolder + "/Goblin_Walk_R_" + frame.ToString("00") + ".png", 80);
        for (int frame = 0; frame < GoblinAttackFrameCount; frame++)
            ConfigureSpriteImporter(GoblinAttackFolder + "/Goblin_Attack_R_" + frame.ToString("00") + ".png", 80);

        Sprite[] walkFrames = LoadFrames(GoblinWalkFolder, "Goblin_Walk_R_", GoblinWalkFrameCount);
        Sprite[] attackFrames = LoadFrames(GoblinAttackFolder, "Goblin_Attack_R_", GoblinAttackFrameCount);
        if (HasMissingFrame(walkFrames) || HasMissingFrame(attackFrames))
        {
            Debug.LogError("Goblin frames did not import as expected. Check the Goblin GIF frame PNGs.");
            return;
        }

        const string prefabPath = "Assets/pref/Goblin.prefab";
        GameObject goblinAsset = null;
        GameObject prefabContents = PrefabUtility.LoadPrefabContents("Assets/pref/Zombie1.prefab");
        if (prefabContents == null)
        {
            Debug.LogError("Could not load Zombie1 as the Goblin prefab template.");
            return;
        }

        try
        {
            prefabContents.name = "Goblin";
            Enemy enemy = prefabContents.GetComponent<Enemy>();
            SpriteRenderer bodyRenderer = prefabContents.GetComponent<SpriteRenderer>();
            if (enemy == null || bodyRenderer == null)
            {
                Debug.LogError("Zombie1 needs an Enemy component and root SpriteRenderer.");
                return;
            }

            bodyRenderer.sprite = walkFrames[0];
            bodyRenderer.color = Color.white;
            SerializedObject serializedEnemy = new SerializedObject(enemy);
            serializedEnemy.FindProperty("displayName").stringValue = "고블린";
            serializedEnemy.FindProperty("waveNumber").intValue = 1;
            serializedEnemy.FindProperty("role").enumValueIndex = (int)EnemyRole.Normal;
            serializedEnemy.FindProperty("traitType").enumValueIndex = (int)EnemyTraitType.FastMovement;
            serializedEnemy.FindProperty("traitMemo").stringValue = "빠른 이동 속도로 이동하는 웨이브 1 적.";
            serializedEnemy.FindProperty("spriteRenderer").objectReferenceValue = bodyRenderer;
            serializedEnemy.FindProperty("moveSpeed").floatValue = 2f;
            SetSpriteArray(serializedEnemy.FindProperty("walkRightFrames"), walkFrames);
            SetSpriteArray(serializedEnemy.FindProperty("attackRightFrames"), attackFrames);
            serializedEnemy.FindProperty("walkFramesPerSecond").floatValue = GoblinFrameRate;
            serializedEnemy.FindProperty("attackFramesPerSecond").floatValue = GoblinFrameRate;
            serializedEnemy.FindProperty("attackHitFrame").intValue = 3;
            serializedEnemy.ApplyModifiedPropertiesWithoutUndo();

            goblinAsset = PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }

        if (goblinAsset != null)
            AddEnemyToFirstTestWave(goblinAsset);

        AssetDatabase.SaveAssets();
        Debug.Log("Goblin prefab created with right-facing walk and attack animations.");
    }

    [MenuItem("Tools/Enemies/Build Slime")]
    public static void BuildSlime()
    {
        const string root = "Assets/Enemies/Slime";
        const string prefabPath = "Assets/pref/Slime.prefab";
        EnsureFolder("Assets/Enemies", "Slime");
        EnsureFolder(root, "Sprites");
        EnsureFolder(root + "/Sprites", "Walk");
        EnsureFolder(root + "/Sprites", "Attack");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        for (int frame = 0; frame < 8; frame++)
        {
            ConfigureSpriteImporter(root + "/Sprites/Walk/Slime_Walk_R_" + frame.ToString("00") + ".png", 56);
            ConfigureSpriteImporter(root + "/Sprites/Attack/Slime_Attack_R_" + frame.ToString("00") + ".png", 56);
        }

        Sprite[] walkFrames = LoadFrames(root + "/Sprites/Walk", "Slime_Walk_R_", 8);
        Sprite[] attackFrames = LoadFrames(root + "/Sprites/Attack", "Slime_Attack_R_", 8);
        if (HasMissingFrame(walkFrames) || HasMissingFrame(attackFrames))
        {
            Debug.LogError("Slime needs all eight walk and attack PNG frames.");
            return;
        }

        bool isNew = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null;
        GameObject contents = PrefabUtility.LoadPrefabContents(isNew ? "Assets/pref/Goblin.prefab" : prefabPath);
        GameObject slimeAsset;
        try
        {
            contents.name = "Slime";
            Enemy enemy = contents.GetComponent<Enemy>();
            SpriteRenderer body = contents.GetComponent<SpriteRenderer>();
            body.sprite = walkFrames[0];
            body.color = Color.white;
            SerializedObject settings = new SerializedObject(enemy);
            if (isNew)
            {
                settings.FindProperty("displayName").stringValue = "슬라임";
                settings.FindProperty("waveNumber").intValue = 1;
                settings.FindProperty("role").enumValueIndex = (int)EnemyRole.Normal;
                settings.FindProperty("traitType").enumValueIndex = (int)EnemyTraitType.PhysicalImmunity;
                settings.FindProperty("traitMemo").stringValue = "1웨이브 적. 물리 공격에 면역이며 마법 공격에는 피해를 받습니다.";
                settings.FindProperty("traitSettings").FindPropertyRelative("ignoresPhysicalDamage").boolValue = true;
                settings.FindProperty("moveSpeed").floatValue = 0.75f;
                settings.FindProperty("walkFramesPerSecond").floatValue = 5f;
                settings.FindProperty("attackFramesPerSecond").floatValue = 5f;
                settings.FindProperty("attackHitFrame").intValue = 3;
                BoxCollider2D collider = contents.GetComponent<BoxCollider2D>();
                collider.offset = new Vector2(0f, 0.45f);
                collider.size = new Vector2(0.65f, 0.6f);
                enemy.healthBar.localPosition = new Vector3(0f, 0.03f, 0f);
            }
            settings.FindProperty("spriteRenderer").objectReferenceValue = body;
            SetSpriteArray(settings.FindProperty("walkRightFrames"), walkFrames);
            SetSpriteArray(settings.FindProperty("attackRightFrames"), attackFrames);
            settings.ApplyModifiedPropertiesWithoutUndo();
            slimeAsset = PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        if (slimeAsset != null)
            AddEnemyToFirstTestWave(slimeAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("Slime walk/uppercut animations, Inspector traits and first-wave entry are ready.");
    }

    private static void AddEnemyToFirstTestWave(GameObject enemyPrefab)
    {
        const string scenePath = "Assets/Scenes/TestScene.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedForSetup = !scene.IsValid() || !scene.isLoaded;
        if (openedForSetup)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        WaveSystem waveSystem = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            waveSystem = root.GetComponentInChildren<WaveSystem>(true);
            if (waveSystem != null)
                break;
        }

        if (waveSystem == null)
        {
            Debug.LogWarning("Enemy prefab is ready, but TestScene has no WaveSystem to update.");
            if (openedForSetup)
                EditorSceneManager.CloseScene(scene, true);
            return;
        }

        SerializedObject serializedWaveSystem = new SerializedObject(waveSystem);
        SerializedProperty waves = serializedWaveSystem.FindProperty("waves");
        if (waves == null || waves.arraySize == 0)
        {
            Debug.LogWarning("Enemy prefab is ready, but TestScene has no first wave to update.");
            if (openedForSetup)
                EditorSceneManager.CloseScene(scene, true);
            return;
        }

        SerializedProperty monsters = waves.GetArrayElementAtIndex(0).FindPropertyRelative("monster");
        for (int i = 0; i < monsters.arraySize; i++)
        {
            if (monsters.GetArrayElementAtIndex(i).FindPropertyRelative("enemyPrefab").objectReferenceValue == enemyPrefab)
            {
                if (openedForSetup)
                    EditorSceneManager.CloseScene(scene, true);
                return;
            }
        }

        int newIndex = monsters.arraySize;
        monsters.InsertArrayElementAtIndex(newIndex);
        SerializedProperty waveEntry = monsters.GetArrayElementAtIndex(newIndex);
        waveEntry.FindPropertyRelative("EnemyCount").intValue = 5;
        waveEntry.FindPropertyRelative("enemyPrefab").objectReferenceValue = enemyPrefab;
        waveEntry.FindPropertyRelative("spawnDelay").floatValue = 1.5f;
        serializedWaveSystem.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedForSetup)
            EditorSceneManager.CloseScene(scene, true);
    }

    private static void ConfigureExistingPrefab(string prefabPath, Sprite[] walkFrames, Sprite[] attackFrames, Sprite healthBarPixel)
    {
        GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
        if (prefabContents == null)
        {
            Debug.LogError("Could not load enemy prefab: " + prefabPath);
            return;
        }

        try
        {
            Enemy enemy = prefabContents.GetComponent<Enemy>();
            SpriteRenderer bodyRenderer = prefabContents.GetComponent<SpriteRenderer>();
            if (enemy == null || bodyRenderer == null)
            {
                Debug.LogError("Enemy prefab needs an Enemy component and a root SpriteRenderer: " + prefabPath);
                return;
            }

            bodyRenderer.sprite = walkFrames[0];
            bodyRenderer.color = Color.white;
            SerializedObject serializedEnemy = new SerializedObject(enemy);
            serializedEnemy.FindProperty("displayName").stringValue = "좀비";
            serializedEnemy.FindProperty("waveNumber").intValue = 1;
            serializedEnemy.FindProperty("role").enumValueIndex = (int)EnemyRole.Normal;
            serializedEnemy.FindProperty("traitType").enumValueIndex = (int)EnemyTraitType.None;
            serializedEnemy.FindProperty("traitMemo").stringValue = "웨이브 1에 등장하는 기본 적. 별도의 특수 능력은 없습니다.";
            serializedEnemy.FindProperty("spriteRenderer").objectReferenceValue = bodyRenderer;
            SetSpriteArray(serializedEnemy.FindProperty("walkRightFrames"), walkFrames);
            SetSpriteArray(serializedEnemy.FindProperty("attackRightFrames"), attackFrames);
            serializedEnemy.FindProperty("walkFramesPerSecond").floatValue = FrameRate;
            serializedEnemy.FindProperty("attackFramesPerSecond").floatValue = FrameRate;
            serializedEnemy.FindProperty("attackHitFrame").intValue = 5;
            serializedEnemy.ApplyModifiedPropertiesWithoutUndo();

            if (enemy.healthBar != null)
            {
                SpriteRenderer barRenderer = enemy.healthBar.GetComponent<SpriteRenderer>();
                if (barRenderer != null)
                {
                    barRenderer.sprite = healthBarPixel;
                    barRenderer.color = Color.red;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

    private static Sprite[] LoadFrames(string folder, string prefix, int frameCount)
    {
        Sprite[] frames = new Sprite[frameCount];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + prefix + i.ToString("00") + ".png");
        return frames;
    }

    private static void SetSpriteArray(SerializedProperty arrayProperty, Sprite[] frames)
    {
        arrayProperty.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            arrayProperty.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }

    private static bool HasMissingFrame(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0)
            return true;

        foreach (Sprite frame in frames)
            if (frame == null)
                return true;

        return false;
    }

    private static void WriteFrameIfMissing(string assetPath, Color32[] pixels)
    {
        string fullPath = Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
        if (File.Exists(fullPath))
            return;

        int size = pixels.Length == 1 ? 1 : 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(fullPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    private static void ConfigureSpriteImporter(string assetPath, int pixelsPerUnit)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        settings.spritePivot = new Vector2(0.5f, 0f);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private static Color32[] CreateHealthBarPixel()
    {
        return new[] { new Color32(255, 255, 255, 255) };
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }
}
#endif
