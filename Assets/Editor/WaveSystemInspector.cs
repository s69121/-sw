using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WaveSystem))]
public class WaveSystemInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty property =
            serializedObject.GetIterator();

        bool enterChildren = true;

        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;

            if (property.name == "m_Script")
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.PropertyField(
                        property,
                        new GUIContent("스크립트")
                    );
                }

                continue;
            }

            EditorGUILayout.PropertyField(
                property,
                new GUIContent(Translate(property)),
                true
            );
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static string Translate(SerializedProperty property)
    {
        switch (property.name)
        {
            case "waves": return "웨이브 목록";
            case "monster": return "등장 몹";
            case "enemyPrefab": return "몹 프리팹";
            case "EnemyCount": return "총 마리 수";
            case "startTime": return "첫 생성 시점(초)";
            case "spawnDuration": return "나눠 생성할 시간(초)";
            case "groupSize": return "무리 크기";
            case "spawnArea": return "생성 위치";
            case "maxDuration": return "최대 진행 시간(초)";
            case "waveDelay": return "다음 웨이브까지 휴식(초)";
            case "healthMultiplier": return "체력 배율";
            case "speedMultiplier": return "이동 속도 배율";
            case "firstWaveDelay": return "첫 웨이브 전 대기(초)";
            case "maxAliveEnemies": return "동시 생존 최대 수";
            case "playerTarget": return "플레이어 대상";
            case "spawnPoints": return "생성 지점 목록";
            case "waypoints": return "경로 지점 목록";
            case "announcement": return "시작 알림";

            default:
                return property.displayName;
        }
    }
}