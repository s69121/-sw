using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerAnimation))]
public sealed class PlayerAnimationEditor : Editor
{
    // 캐릭터 종류와 프레임 속도를 한국어로 표시함.
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("characterVariant"), new GUIContent("캐릭터 종류"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("framesPerSecond"), new GUIContent("초당 프레임 수"));
        serializedObject.ApplyModifiedProperties();
    }
}
