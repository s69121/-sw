using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

[CustomEditor(typeof(WaveSystem))]
public class WaveSystemInspector : Editor
{
    private static readonly List<GameObject> enemyPrefabs = new List<GameObject>();
    private SerializedProperty waves;
    private SerializedProperty firstWaveDelay;
    private SerializedProperty playerTarget;

    private void OnEnable()
    {
        waves = serializedObject.FindProperty("waves");
        firstWaveDelay = serializedObject.FindProperty("firstWaveDelay");
        playerTarget = serializedObject.FindProperty("playerTarget");
        RefreshEnemyPrefabs();
        EditorApplication.projectChanged += OnProjectChanged;
    }

    private void OnDisable()
    {
        EditorApplication.projectChanged -= OnProjectChanged;
    }

    private void OnProjectChanged()
    {
        RefreshEnemyPrefabs();
        Repaint();
    }

    private static void RefreshEnemyPrefabs()
    {
        enemyPrefabs.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && prefab.GetComponent<Enemy>() != null)
                enemyPrefabs.Add(prefab);
        }
        enemyPrefabs.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EnsureEnemyEntries();

        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"), new GUIContent("스크립트", "웨이브 진행을 관리하는 스크립트입니다."));

        EditorGUILayout.PropertyField(firstWaveDelay, new GUIContent("첫 웨이브 전 대기(초)", "게임 시작 후 첫 웨이브가 시작되기 전까지 기다리는 시간입니다."));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxLivingEnemies"), new GUIContent("일반 적 생성 제한", "생존한 적 수가 이 값 이상이면 일반 적과 소환 적의 생성을 멈춥니다."));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("spawnAngle"), new GUIContent("일반 적 생성 각도(도)", "플레이어가 바라보는 방향을 중심으로 한 전체 생성 각도입니다."));
        EditorGUILayout.PropertyField(playerTarget, new GUIContent("플레이어 대상", "비워 두면 Player 태그가 붙은 오브젝트를 자동으로 찾습니다."));

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField(new GUIContent("웨이브 목록", "아래 웨이브 설정은 항상 펼쳐서 표시합니다."), EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        for (int i = 0; i < waves.arraySize; i++)
            DrawWave(waves.GetArrayElementAtIndex(i), i);
        EditorGUI.indentLevel--;

        serializedObject.ApplyModifiedProperties();
    }

    private void EnsureEnemyEntries()
    {
        for (int waveIndex = 0; waveIndex < waves.arraySize; waveIndex++)
        {
            SerializedProperty monsters = waves.GetArrayElementAtIndex(waveIndex).FindPropertyRelative("monster");
            foreach (GameObject prefab in enemyPrefabs)
            {
                if (FindMonster(monsters, prefab) >= 0) continue;

                int newIndex = monsters.arraySize;
                monsters.InsertArrayElementAtIndex(newIndex);
                SerializedProperty added = monsters.GetArrayElementAtIndex(newIndex);
                added.FindPropertyRelative("enemyPrefab").objectReferenceValue = prefab;
                added.FindPropertyRelative("enabled").boolValue = false;
                added.FindPropertyRelative("spawnWeight").floatValue = 1f;
            }
        }
    }

    private static int FindMonster(SerializedProperty monsters, GameObject prefab)
    {
        for (int i = 0; i < monsters.arraySize; i++)
        {
            if (monsters.GetArrayElementAtIndex(i).FindPropertyRelative("enemyPrefab").objectReferenceValue == prefab)
                return i;
        }
        return -1;
    }

    private static void DrawWave(SerializedProperty wave, int index)
    {
        SerializedProperty name = wave.FindPropertyRelative("name");
        name.stringValue = $"wave{index + 1}";

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(name.stringValue, EditorStyles.boldLabel);

        EditorGUI.indentLevel++;
        EditorGUILayout.PropertyField(wave.FindPropertyRelative("spawnInterval"),
            new GUIContent("일반 적 생성 주기(초)", "체크된 일반 적을 생성하는 시간 간격입니다."));
        EditorGUILayout.PropertyField(wave.FindPropertyRelative("maxDuration"),
            new GUIContent("웨이브 진행 시간(초)", "보스가 없는 웨이브의 진행 시간입니다. 보스 웨이브에서는 보스 등장 시각이며 일반 적은 보스 처치까지 생성됩니다."));
        EditorGUILayout.PropertyField(wave.FindPropertyRelative("waveDelay"),
            new GUIContent("다음 웨이브까지 휴식(초)", "이 웨이브가 끝난 뒤 다음 웨이브 시작 전까지 기다리는 시간입니다."));

        SerializedProperty monsters = wave.FindPropertyRelative("monster");
        EditorGUILayout.Space(3f);
        EditorGUILayout.LabelField(new GUIContent("등장 적", "프로젝트에서 적 프리팹을 자동으로 찾아 표시합니다. 체크한 적만 등장하며 일반 적은 가중치를 설정합니다. 보스는 웨이브 진행 시간이 끝날 때 등장합니다."), EditorStyles.boldLabel);
        HashSet<int> displayedIndices = new HashSet<int>();
        foreach (GameObject prefab in enemyPrefabs)
        {
            int monsterIndex = FindMonster(monsters, prefab);
            if (monsterIndex < 0) continue;
            displayedIndices.Add(monsterIndex);
            DrawMonster(monsters.GetArrayElementAtIndex(monsterIndex), prefab);
        }
        for (int i = 0; i < monsters.arraySize; i++)
        {
            if (displayedIndices.Contains(i)) continue;
            SerializedProperty entry = monsters.GetArrayElementAtIndex(i);
            GameObject prefab = entry.FindPropertyRelative("enemyPrefab").objectReferenceValue as GameObject;
            if (prefab != null) DrawMonster(entry, prefab);
        }

        SerializedProperty drop = wave.FindPropertyRelative("bossDropPrefab");
        EditorGUILayout.LabelField(new GUIContent("보스 처치 보상 프리팹", "중간 보스를 처치했을 때 드롭할 아이템 프리팹입니다. 지정하지 않으면 보상이 없습니다."));
        EditorGUILayout.PropertyField(drop, new GUIContent("", "중간 보스 처치 보상으로 사용할 프리팹입니다."));
        EditorGUI.indentLevel--;
        EditorGUILayout.EndVertical();
    }

    private static void DrawMonster(SerializedProperty monster, GameObject prefab)
    {
        SerializedProperty enabledProperty = monster.FindPropertyRelative("enabled");
        SerializedProperty weightProperty = monster.FindPropertyRelative("spawnWeight");
        Enemy profile = prefab != null ? prefab.GetComponent<Enemy>() : null;
        bool isBoss = profile != null && (profile.IsMidBoss || profile.IsFinalBoss);

        EditorGUILayout.BeginVertical();
        enabledProperty.boolValue = EditorGUILayout.ToggleLeft(
            new GUIContent(prefab.name, "체크하면 이 적이 해당 웨이브에 등장합니다."),
            enabledProperty.boolValue);

        using (new EditorGUI.DisabledScope(!enabledProperty.boolValue || prefab == null))
        {
            if (enabledProperty.boolValue && !isBoss)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(18f);
                EditorGUILayout.LabelField(new GUIContent("생성 가중치", "체크된 일반 적들 사이에서 상대적으로 선택될 비율입니다."), GUILayout.Width(125f));
                weightProperty.floatValue = Mathf.Max(0f, EditorGUILayout.FloatField(weightProperty.floatValue));
                EditorGUILayout.EndHorizontal();
            }
        }

        EditorGUILayout.EndVertical();
    }
}
