#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// 에디터에서 몹 스프라이트와 프리팹 설정을 정리함.
public static class EnemyAssetBuilder
{
    // 모든 몹 프레임의 발 위치 기준점을 맞춤.
    [MenuItem("Tools/Enemies/Fix Ground Pivots for All Sprites")]
    public static void FixAllEnemyGroundPivots()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Enemies" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("/Sprites/") || !path.EndsWith(".png")) continue;
            ConfigureGroundPivot(path);
            changed++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Ground-aligned pivots applied to " + changed + " enemy animation frames.");
    }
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

    // 좀비 프리팹 두 개에 공통 걷기·공격 프레임을 설정함.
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

    // 고블린 프리팹과 프레임 설정을 생성함.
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

            ConfigurePresentation(prefabContents);
            PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Goblin prefab created with right-facing walk and attack animations.");
    }

    // 슬라임 프리팹과 프레임 설정을 생성함.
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
                settings.FindProperty("role").enumValueIndex = (int)EnemyRole.Normal;
                settings.FindProperty("traitMemo").stringValue = "1웨이브 적. 특수 능력 없음.";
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
            ConfigurePresentation(contents);
            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Slime walk/uppercut animations, Inspector traits and first-wave entry are ready.");
    }

    // 자이언트 중간 보스 프리팹과 프레임 설정을 생성함.
    [MenuItem("Tools/Enemies/Build Giant Mid-Boss")]
    public static void BuildGiant()
    {
        const string root = "Assets/Enemies/Giant";
        const string prefabPath = "Assets/pref/Giant.prefab";
        EnsureFolder("Assets/Enemies", "Giant");
        EnsureFolder(root, "Sprites");
        EnsureFolder(root + "/Sprites", "Walk");
        EnsureFolder(root + "/Sprites", "Attack");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        for (int frame = 0; frame < 8; frame++)
        {
            ConfigureSpriteImporter(root + "/Sprites/Walk/Giant_Walk_R_" + frame.ToString("00") + ".png", 56);
            ConfigureGroundPivot(root + "/Sprites/Walk/Giant_Walk_R_" + frame.ToString("00") + ".png");
        }
        for (int frame = 0; frame < 6; frame++)
            ConfigureSpriteImporter(root + "/Sprites/Attack/Giant_Fireball_R_" + frame.ToString("00") + ".png", 56);

        Sprite[] walkFrames = LoadFrames(root + "/Sprites/Walk", "Giant_Walk_R_", 8);
        Sprite[] attackFrames = LoadFrames(root + "/Sprites/Attack", "Giant_Fireball_R_", 6);
        if (HasMissingFrame(walkFrames) || HasMissingFrame(attackFrames))
        {
            Debug.LogError("Giant needs eight walk and six fireball PNG frames.");
            return;
        }

        bool isNew = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null;
        GameObject contents = PrefabUtility.LoadPrefabContents(isNew ? "Assets/pref/Slime.prefab" : prefabPath);
        try
        {
            contents.name = "Giant";
            contents.transform.localScale = Vector3.one * 2.5f;
            Enemy enemy = contents.GetComponent<Enemy>();
            SpriteRenderer body = contents.GetComponent<SpriteRenderer>();
            body.sprite = walkFrames[0];
            body.color = Color.white;
            SerializedObject settings = new SerializedObject(enemy);
            settings.FindProperty("displayName").stringValue = "외눈박이 거인";
            settings.FindProperty("role").enumValueIndex = (int)EnemyRole.MidBoss;
            settings.FindProperty("traitType").enumValueIndex = (int)EnemyTraitType.None;
            settings.FindProperty("traitMemo").stringValue = "웨이브 1 마지막에 등장하는 중간 보스. 높은 체력과 공격력.";
            settings.FindProperty("moveSpeed").floatValue = 0.45f;
            settings.FindProperty("health").intValue = 800;
            settings.FindProperty("maxHealth").floatValue = 800f;
            settings.FindProperty("attackDamage").floatValue = 20f;
            settings.FindProperty("attackInterval").floatValue = 1.2f;
            settings.FindProperty("walkFramesPerSecond").floatValue = 5f;
            settings.FindProperty("attackFramesPerSecond").floatValue = 5f;
            settings.FindProperty("attackHitFrame").intValue = 3;
            settings.FindProperty("spriteRenderer").objectReferenceValue = body;
            SetSpriteArray(settings.FindProperty("walkRightFrames"), walkFrames);
            SetSpriteArray(settings.FindProperty("attackRightFrames"), attackFrames);
            settings.ApplyModifiedPropertiesWithoutUndo();

            BoxCollider2D collider = contents.GetComponent<BoxCollider2D>();
            collider.offset = new Vector2(0f, 0.5f);
            collider.size = new Vector2(0.95f, 0.85f);
            enemy.healthBar.localPosition = new Vector3(0f, 1.05f, 0f);
            enemy.healthBar.localScale = new Vector3(0.6f, 0.1f, 0.4f);
            ConfigurePresentation(contents);
            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Giant mid-boss prefab and first-wave final spawn are ready.");
    }

    // 기존 몹 프리팹의 애니메이션과 체력바 설정을 갱신함.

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

            ConfigurePresentation(prefabContents);
            PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

    // 모든 몹 프리팹의 스프라이트와 체력바 배치를 갱신함.
    [MenuItem("Tools/Enemies/Repair All Enemy Presentation")]
    public static void RepairAllEnemyPresentation()
    {
        string[] names = { "Zombie1", "Zombie2", "Goblin", "Slime", "Giant", "Skeleton", "Centaurus", "Ghost", "Necromancer", "Medusa", "Vampire", "DemonKing" };
        foreach (string name in names)
        {
            string path = "Assets/pref/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ConfigurePresentation(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        AssetDatabase.SaveAssets();
    }

    // 몹의 크기·전투 설정을 유지하며 스프라이트와 체력바 배치를 정리함.
    private static void ConfigurePresentation(GameObject root)
    {
        Enemy enemy = root.GetComponent<Enemy>();
        SpriteRenderer body = root.GetComponent<SpriteRenderer>();
        if (enemy == null || body == null) return;
        SerializedObject settings = new SerializedObject(enemy);
        settings.FindProperty("spriteRenderer").objectReferenceValue = body;
        Bounds walkBounds = new Bounds();
        bool hasWalk = false;
        float top = 0f;
        foreach (string property in new[] { "walkRightFrames", "attackRightFrames" })
        {
            SerializedProperty frames = settings.FindProperty(property);
            for (int i = 0; i < frames.arraySize; i++)
            {
                Sprite sprite = frames.GetArrayElementAtIndex(i).objectReferenceValue as Sprite;
                if (sprite == null) continue;
                Bounds bounds = GetVisibleBounds(sprite);
                top = Mathf.Max(top, bounds.max.y);
                if (property == "walkRightFrames")
                {
                    if (i == 0) body.sprite = sprite;
                    if (!hasWalk) { walkBounds = bounds; hasWalk = true; }
                    else walkBounds.Encapsulate(bounds);
                }
            }
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        if (enemy.healthBar != null)
        {
            float sx = Mathf.Max(0.01f, Mathf.Abs(root.transform.localScale.x));
            float sy = Mathf.Max(0.01f, Mathf.Abs(root.transform.localScale.y));
            bool isBoss = settings.FindProperty("role").enumValueIndex != (int)EnemyRole.Normal;
            enemy.healthBar.localPosition = new Vector3(0f, top + 0.14f / sy, 0f);
            enemy.healthBar.localScale = new Vector3((isBoss ? 1.6f : 0.95f) / sx, 0.065f / sy, 1f);
            SpriteRenderer bar = enemy.healthBar.GetComponent<SpriteRenderer>();
            if (bar != null)
            {
                bar.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SharedFolder + "/HealthBarPixel.png");
                bar.color = Color.red;
                bar.sortingLayerID = body.sortingLayerID;
                bar.sortingOrder = body.sortingOrder + 10;
            }
        }
        BoxCollider2D collider = root.GetComponent<BoxCollider2D>();
        if (collider != null && hasWalk)
        {
            collider.offset = walkBounds.center;
            collider.size = new Vector2(walkBounds.size.x * 0.8f, walkBounds.size.y * 0.9f);
        }
    }

    // 원본 PNG 투명 여백을 제외한 실제 그림 범위를 계산함.
    private static Bounds GetVisibleBounds(Sprite sprite)
    {
        string path = AssetDatabase.GetAssetPath(sprite);
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(path))) return sprite.bounds;
            Color32[] pixels = texture.GetPixels32();
            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                    if (pixels[y * texture.width + x].a > 0)
                    {
                        minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y);
                        maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y);
                    }
            if (maxX < 0) return sprite.bounds;
            // 원본 PNG와 Unity 축소 텍스처의 크기 차이를 보정함.
            float ratio = sprite.texture.width / (float)texture.width;
            Vector2 min = (new Vector2(minX, minY) * ratio - sprite.pivot) / sprite.pixelsPerUnit;
            Vector2 max = (new Vector2(maxX + 1, maxY + 1) * ratio - sprite.pivot) / sprite.pixelsPerUnit;
            return new Bounds((min + max) * 0.5f, max - min);
        }
        finally { Object.DestroyImmediate(texture); }
    }

    // 번호 순서대로 스프라이트 프레임을 불러옴.
    private static Sprite[] LoadFrames(string folder, string prefix, int frameCount)
    {
        Sprite[] frames = new Sprite[frameCount];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + prefix + i.ToString("00") + ".png");
        return frames;
    }

    // 직렬화된 애니메이션 배열에 프레임을 저장함.
    private static void SetSpriteArray(SerializedProperty arrayProperty, Sprite[] frames)
    {
        arrayProperty.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            arrayProperty.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }

    // 프레임 배열이 비었거나 누락된 항목이 있는지 확인함.
    private static bool HasMissingFrame(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0)
            return true;

        foreach (Sprite frame in frames)
            if (frame == null)
                return true;

        return false;
    }

    // 지정한 이미지가 없을 때만 기본 이미지를 생성함.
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

    // 스프라이트 임포트와 픽셀 설정을 적용함.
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
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = GetGroundPivot(assetPath);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    // 스프라이트 발 위치에 맞춰 피벗을 조정함.
    private static void ConfigureGroundPivot(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = GetGroundPivot(assetPath);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    // 투명 여백과 포즈 차이를 고려해 바닥 피벗을 계산함.
    private static Vector2 GetGroundPivot(string assetPath)
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(assetPath)))
                return new Vector2(0.5f, 0f);
            Color32[] pixels = texture.GetPixels32();
            for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                    if (pixels[y * texture.width + x].a > 0)
                        return new Vector2(0.5f, y / (float)texture.height);
            return new Vector2(0.5f, 0f);
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }

    // 체력바용 흰색 단일 픽셀을 생성함.
    private static Color32[] CreateHealthBarPixel()
    {
        return new[] { new Color32(255, 255, 255, 255) };
    }

    // 필요한 에셋 폴더가 없으면 생성함.
    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }
}
#endif
