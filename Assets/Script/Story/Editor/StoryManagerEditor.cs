using UnityEditor;
using UnityEngine;

// StoryManager Inspector 아래에 연결된 StoryBook의 대사를 그대로 펼쳐서 보여 줌.
// 여기서 고친 내용은 StoryBook.asset 파일에 바로 저장됨.
[CustomEditor(typeof(StoryManager))]
public class StoryManagerEditor : Editor
{
    Editor bookEditor;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var manager = (StoryManager)target;

        if (manager.storyBook == null)
        {
            EditorGUILayout.HelpBox("대사 파일이 비어 있습니다. Resources/Story/StoryBook 을 연결하세요.", MessageType.Warning);
            var found = Resources.Load<StoryBook>("Story/StoryBook");
            if (found != null && GUILayout.Button("기본 대사 파일 연결"))
            {
                Undo.RecordObject(manager, "Assign StoryBook");
                manager.storyBook = found;
                EditorUtility.SetDirty(manager);
            }
            return;
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "아래에서 대사를 바로 고칠 수 있습니다. (StoryBook.asset 에 저장)\n" +
            "· 이름을 비우면 내레이션\n· 자막 시간 0 = 기본 시간\n· 연출은 엔딩/프롤로그에서만 사용",
            MessageType.Info);
        EditorGUILayout.Space(4);

        CreateCachedEditor(manager.storyBook, null, ref bookEditor);
        bookEditor.OnInspectorGUI();
    }

    void OnDisable()
    {
        if (bookEditor != null) DestroyImmediate(bookEditor);
    }
}
