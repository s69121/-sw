using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

[CustomEditor(typeof(Enemy))]
public class EnemyInspector : Editor
{
    private static readonly Dictionary<string, string> KoreanLabels = new Dictionary<string, string>
    {
        { "displayName", "표시 이름" },
        { "role", "적 역할" },
        { "traitType", "특수 능력" },
        { "traitMemo", "특수 능력 설명" },
        { "traitSettings", "특수 능력 설정" },
        { "moveSpeed", "이동 속도" },
        { "wallCheckRadius", "벽 검사 반지름" },
        { "health", "현재 체력" },
        { "attackDamage", "공격력" },
        { "attackInterval", "공격 간격(초)" },
        { "playerAttackRange", "공격 사거리" },
        { "towerDetectionRange", "타워 탐지 사거리" },
        { "maxHealth", "최대 체력" },
        { "healthBar", "기존 체력바 위치" },
        { "healthBarScreenSize", "체력바 크기" },
        { "healthBarEdgePadding", "화면 가장자리 여백" },
        { "damageTrailHold", "피해 표시 대기 시간(초)" },
        { "damageTrailDuration", "피해 표시 지속 시간(초)" },
        { "hitsPerHealthLoss", "체력 감소에 필요한 피격 횟수" },
        { "effectDuration", "효과 지속 시간(초)" },
        { "invisibilityInterval", "투명화 해제 시간(초)" },
        { "invisibleOpacity", "투명화 중 불투명도" },
        { "healPerAttack", "공격 적중 시 회복량" },
        { "summonPrefab", "소환할 적 프리팹" },
        { "summonPrefabs", "소환할 적 프리팹 목록" },
        { "maxLivingSummons", "동시 소환수 최대 수" },
        { "summonSpawnDelay", "소환 간격(초)" },
        { "summonCount", "한 번에 소환하는 수" },
        { "summonInterval", "소환 주기(초)" }
    };

    private static readonly HashSet<string> HiddenAnimationSettings = new HashSet<string>
    {
        "spriteRenderer", "walkRightFrames", "attackRightFrames", "rangedProjectileSprite",
        "walkFramesPerSecond", "attackFramesPerSecond", "attackHitFrame", "hitFlashDuration"
    };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = property.hasVisibleChildren && property.isExpanded;
            if (property.name == "m_Script")
                continue;

            if (HiddenAnimationSettings.Contains(property.name))
                continue;

            // 공격 종류에 따라 실제 전투에서 사용하는 사거리 하나만 노출함.
            if (property.name == "playerAttackRange" || property.name == "rangedAttackRange")
                continue;

            string label;
            GUIContent content = null;
            if (KoreanLabels.TryGetValue(property.name, out label))
                content = new GUIContent(label);

            int previousIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = property.depth;
            EditorGUILayout.PropertyField(property, content, false);
            EditorGUI.indentLevel = previousIndent;

            if (property.name == "traitType")
            {
                SerializedProperty rangedRange = serializedObject.FindProperty("traitSettings")
                    .FindPropertyRelative("rangedAttackRange");
                bool ranged = rangedRange.floatValue > 0f ||
                    property.enumValueIndex == (int)EnemyTraitType.RangedAttack;
                SerializedProperty range = ranged
                    ? rangedRange
                    : serializedObject.FindProperty("playerAttackRange");
                EditorGUILayout.PropertyField(range, new GUIContent("공격 사거리"));
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
