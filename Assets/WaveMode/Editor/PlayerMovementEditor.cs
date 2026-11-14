using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerMovement))]
public sealed class PlayerMovementEditor : Editor
{
    // 이동 속도 설정을 한국어 이름으로 표시함.
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("moveSpeed"), new GUIContent("이동 속도"));
        serializedObject.ApplyModifiedProperties();
    }
}
