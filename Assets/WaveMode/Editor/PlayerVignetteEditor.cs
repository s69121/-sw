using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerVignette))]
public sealed class PlayerVignetteEditor : Editor
{
    // 비네팅 설정 항목을 한국어 이름으로 표시함.
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("player"), new GUIContent("플레이어"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("radius"), new GUIContent("시야 반경"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("strength"), new GUIContent("가장자리 어두움"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("softness"), new GUIContent("가장자리 부드러움"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("vignetteShader"), new GUIContent("비네팅 셰이더"));
        serializedObject.ApplyModifiedProperties();
    }
}
