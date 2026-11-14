using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CameraDeadZoneFollow))]
public sealed class CameraDeadZoneFollowEditor : Editor
{
    // 카메라 유격 설정을 한국어 이름으로 표시함.
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("target"), new GUIContent("추적 대상"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("deadZoneHalfSize"), new GUIContent("화면 유격 반경"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("smoothTime"), new GUIContent("카메라 반응 시간"));
        serializedObject.ApplyModifiedProperties();
    }
}
