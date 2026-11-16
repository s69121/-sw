using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WaveSystem))]
// 웨이브 인스펙터 항목을 한국어로 표시함.
public class WaveSystemInspector : Editor
{
    // 직렬화된 설정을 순회해 한국어 라벨로 그림.
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty property = serializedObject.GetIterator();
        if (property.NextVisible(true))
        {
            do
            {
                DrawTranslated(property.Copy());
            } while (property.NextVisible(false));
        }
        serializedObject.ApplyModifiedProperties();
    }

    // 접힌 항목은 한 줄로, 펼친 항목은 자식 설정까지 그림.
    private static void DrawTranslated(SerializedProperty property)
    {
        // Monster에 enabled 필드가 있을 때만 체크박스 요약 표시 (현재 구조는 시점/수량 설정이 있어 전체 표시)
        if (property.name == "monster" && property.isArray && property.arraySize > 0 &&
            property.GetArrayElementAtIndex(0).FindPropertyRelative("enabled") != null &&
            property.GetArrayElementAtIndex(0).FindPropertyRelative("startTime") == null)
        {
            DrawMonsterOptions(property);
            return;
        }

        if (IsWaveTitle(property.name) && property.FindPropertyRelative("artwork") != null)
        {
            SerializedProperty artwork = property.FindPropertyRelative("artwork");
            EditorGUILayout.PropertyField(artwork, new GUIContent(Translate(property)));
            return;
        }

        string label = Translate(property);
        EditorGUILayout.PropertyField(property, new GUIContent(label), false);
        if (!property.isExpanded || property.propertyType != SerializedPropertyType.Generic) return;

        EditorGUI.indentLevel++;
        SerializedProperty child = property.Copy();
        SerializedProperty end = child.GetEndProperty();
        bool enter = true;
        while (child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end))
        {
            enter = false;
            DrawTranslated(child.Copy());
        }
        EditorGUI.indentLevel--;
    }

    // 보스를 포함한 웨이브 몹을 체크박스로 표시함.
    private static void DrawMonsterOptions(SerializedProperty monsters)
    {
        EditorGUILayout.LabelField("등장 몹", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        for (int i = 0; i < monsters.arraySize; i++)
        {
            SerializedProperty monster = monsters.GetArrayElementAtIndex(i);
            SerializedProperty enabled = monster.FindPropertyRelative("enabled");
            SerializedProperty prefab = monster.FindPropertyRelative("enemyPrefab");
            SerializedProperty count = monster.FindPropertyRelative("EnemyCount");
            GameObject enemy = prefab.objectReferenceValue as GameObject;
            string label = enemy != null ? TranslateMonsterName(enemy.name) : "몹 프리팹 미지정";

            EditorGUILayout.BeginHorizontal();
            enabled.boolValue = EditorGUILayout.ToggleLeft(label, enabled.boolValue, GUILayout.MinWidth(120f));
            EditorGUILayout.PropertyField(count, GUIContent.none, GUILayout.Width(48f));
            EditorGUILayout.PropertyField(prefab, GUIContent.none);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUI.indentLevel--;
    }

    // 적 프리팹 이름을 한국어로 바꿈.
    private static string TranslateMonsterName(string name)
    {
        switch (name)
        {
            case "Zombie1": return "좀비";
            case "Skeleton": return "스켈레톤";
            case "Goblin": return "고블린";
            case "Slime": return "슬라임";
            case "Giant": return "자이언트";
            case "Ghost": return "유령";
            case "Vampire": return "뱀파이어";
            case "Medusa": return "메두사";
            case "Necromancer": return "네크로맨서";
            case "Centaurus": return "켄타우로스";
            case "DemonKing": return "마왕";
            default: return name;
        }
    }

    // 웨이브별 접이식 설정을 바로 보이는 스프라이트 칸으로 표시함.
    private static bool IsWaveTitle(string name)
    {
        return name == "firstWaveAnnouncement" || name == "secondWaveAnnouncement" ||
               name == "thirdWaveAnnouncement" || name == "fourthWaveAnnouncement" ||
               name == "fifthWaveAnnouncement";
    }

    // 웨이브와 알림 설정 필드명을 한국어로 바꿈.
    private static string Translate(SerializedProperty property)
    {
        if (property.name.StartsWith("data["))
            return "항목 " + property.name.Substring(5).TrimEnd(']');

        switch (property.name)
        {
            case "m_Script": return "스크립트";
            case "waves": return "웨이브 목록";
            case "monster": return "등장 몹";
            case "enabled": return "등장 여부";
            case "EnemyCount": return "총 마리 수";
            case "enemyPrefab": return "몹 프리팹";
            case "durationSeconds": return "진행 시간(초)";
            case "restAfterSeconds": return "다음 웨이브까지 휴식(초)";
            case "initialDelaySeconds": return "첫 웨이브 전 대기(초)";
            case "spawnIntervalSeconds": return "몹 생성 간격(초)";
            case "firstWaveAnnouncement": return "1웨이브 시작 알림";
            case "secondWaveAnnouncement": return "2웨이브 시작 알림";
            case "thirdWaveAnnouncement": return "3웨이브 시작 알림";
            case "fourthWaveAnnouncement": return "4웨이브 시작 알림";
            case "fifthWaveAnnouncement": return "5웨이브 시작 알림";
            case "playerTarget": return "플레이어 대상";
            case "announcementSettings": return "공통 표시 설정";
            case "artwork": return "타이틀 이미지";
            case "displaySize": return "표시 크기";
            case "appearDuration": return "등장 시간(초)";
            case "holdDuration": return "유지 시간(초)";
            case "disappearDuration": return "사라지는 시간(초)";
            case "pixelColumns": return "도트 열 수";
            case "Array.size": return "항목 수";
            case "name": return "이름";
            case "startTime": return "첫 생성 시점(초)";
            case "spawnDuration": return "나눠 생성할 시간(초)";
            case "groupSize": return "무리 크기";
            case "spawnArea": return "생성 위치";
            case "maxDuration": return "최대 진행 시간(초)";
            case "waveDelay": return "다음 웨이브까지 휴식(초)";
            case "healthMultiplier": return "체력 배율";
            case "speedMultiplier": return "이동 속도 배율";
            case "announcement": return "시작 알림";
            case "firstWaveDelay": return "첫 웨이브 전 대기(초)";
            case "maxAliveEnemies": return "동시 생존 최대 수";
            default: return property.displayName;
        }
    }
}
