using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CityMap))]
public class CityMapInspector : Editor
{
    private SerializedProperty spawnBlockedAreas;
    private int selectedArea = -1;

    private void OnEnable()
    {
        spawnBlockedAreas = serializedObject.FindProperty("spawnBlockedAreas");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (property.name == "spawnBlockedAreas")
            {
                DrawSpawnBlockedAreas();
                continue;
            }

            using (new EditorGUI.DisabledScope(property.name == "m_Script"))
                EditorGUILayout.PropertyField(property, true);
        }
        serializedObject.ApplyModifiedProperties();
    }

    private void DrawSpawnBlockedAreas()
    {
        EditorGUILayout.LabelField("적 스폰 금지 구역", EditorStyles.boldLabel);
        if (spawnBlockedAreas == null) return;

        for (int i = 0; i < spawnBlockedAreas.arraySize; i++)
        {
            SerializedProperty area = spawnBlockedAreas.GetArrayElementAtIndex(i);
            SerializedProperty name = area.FindPropertyRelative("name");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(name, GUIContent.none);
            bool edit = GUILayout.Toggle(selectedArea == i, "편집", EditorStyles.miniButton, GUILayout.Width(48));
            bool remove = GUILayout.Button("삭제", GUILayout.Width(44));
            EditorGUILayout.EndHorizontal();
            if (edit) selectedArea = i;
            else if (selectedArea == i) selectedArea = -1;
            if (selectedArea == i)
                EditorGUILayout.LabelField("Scene 뷰에서 가운데를 끌어 이동하고 모서리를 끌어 크기를 바꾸세요.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();

            if (remove)
            {
                spawnBlockedAreas.DeleteArrayElementAtIndex(i);
                if (selectedArea == i) selectedArea = -1;
                else if (selectedArea > i) selectedArea--;
                break;
            }
        }

        if (GUILayout.Button("+ 스폰 금지 구역 추가"))
        {
            int index = spawnBlockedAreas.arraySize;
            spawnBlockedAreas.InsertArrayElementAtIndex(index);
            SerializedProperty area = spawnBlockedAreas.GetArrayElementAtIndex(index);
            area.FindPropertyRelative("name").stringValue = "새 구역";
            area.FindPropertyRelative("rect").rectValue = new Rect(0f, 0f, 1f, 1f);
            selectedArea = index;
        }
    }

    private void OnSceneGUI()
    {
        serializedObject.Update();
        if (spawnBlockedAreas == null) return;

        for (int i = 0; i < spawnBlockedAreas.arraySize; i++)
        {
            SerializedProperty area = spawnBlockedAreas.GetArrayElementAtIndex(i);
            SerializedProperty rectProperty = area.FindPropertyRelative("rect");
            SerializedProperty nameProperty = area.FindPropertyRelative("name");
            Rect rect = rectProperty.rectValue;
            Vector3 center = new Vector3(rect.center.x, rect.center.y, 0f);

            Handles.color = new Color(0.2f, 0.8f, 1f, 0.95f);
            Handles.DrawWireCube(center, new Vector3(rect.width, rect.height, 0f));
            Handles.Label(center + Vector3.up * (rect.height * 0.5f), nameProperty.stringValue);
            if (i != selectedArea) continue;

            EditorGUI.BeginChangeCheck();
            Vector3 movedCenter = Handles.PositionHandle(center, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                rect.position += new Vector2(movedCenter.x - center.x, movedCenter.y - center.y);
                rectProperty.rectValue = rect;
                center = movedCenter;
            }

            float handleSize = HandleUtility.GetHandleSize(center) * 0.08f;
            Vector3 minCorner = new Vector3(rect.xMin, rect.yMin, 0f);
            EditorGUI.BeginChangeCheck();
            Vector3 movedMin = Handles.FreeMoveHandle(minCorner, handleSize, Vector3.zero, Handles.RectangleHandleCap);
            if (EditorGUI.EndChangeCheck())
            {
                rect.xMin = Mathf.Min(movedMin.x, rect.xMax - 1f);
                rect.yMin = Mathf.Min(movedMin.y, rect.yMax - 1f);
                rectProperty.rectValue = rect;
            }

            Vector3 maxCorner = new Vector3(rect.xMax, rect.yMax, 0f);
            EditorGUI.BeginChangeCheck();
            Vector3 movedMax = Handles.FreeMoveHandle(maxCorner, handleSize, Vector3.zero, Handles.RectangleHandleCap);
            if (EditorGUI.EndChangeCheck())
            {
                rect.xMax = Mathf.Max(movedMax.x, rect.xMin + 1f);
                rect.yMax = Mathf.Max(movedMax.y, rect.yMin + 1f);
                rectProperty.rectValue = rect;
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
