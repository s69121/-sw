using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AddResearchJournal
{
    const string ObjectName = "연구 일지 (연구소)";
    static readonly Vector3 Position = new Vector3(54.5f, 52.5f, 0f);   // 연구소 위쪽 오른쪽 방 (가장 안쪽)

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var sb = new StringBuilder();
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); openedHere = true; }
        bool wasDirty = scene.isDirty;
        try
        {
            // 1) 오브젝트 배치
            GameObject existing = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == ObjectName) existing = root;
            if (existing != null) sb.AppendLine("일지 오브젝트 이미 있음");
            else
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Map/City/Sprites/papers.png");
                if (sprite == null) return "papers.png 스프라이트 없음";
                var go = new GameObject(ObjectName, typeof(SpriteRenderer));
                UnityEditor.SceneManagement.EditorSceneManager.MoveGameObjectToScene(go, scene);
                go.transform.position = Position;
                float width = sprite.bounds.size.x;
                go.transform.localScale = Vector3.one * (0.8f / Mathf.Max(0.01f, width));
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 5;
                go.AddComponent<ResearchJournal>();
                Undo.RegisterCreatedObjectUndo(go, "Add research journal");
                sb.AppendLine($"배치: {ObjectName} at {go.transform.position}, scale {go.transform.localScale.x:0.##}");
            }

            // 2) 퀘스트 추가 ('연구소로 가기' 바로 뒤)
            QuestManager qm = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                qm = root.GetComponentInChildren<QuestManager>(true);
                if (qm != null) break;
            }
            if (qm == null) return sb.Append("QuestManager 없음").ToString();
            var so = new SerializedObject(qm);
            var quests = so.FindProperty("quests");
            int labIndex = -1;
            bool has = false;
            for (int i = 0; i < quests.arraySize; i++)
            {
                var q = quests.GetArrayElementAtIndex(i);
                string t = q.FindPropertyRelative("title").stringValue;
                if (t == "연구소로 가기") labIndex = i;
                if (q.FindPropertyRelative("type").intValue == (int)QuestType.ReadJournal) has = true;
            }
            if (has) sb.AppendLine("일지 퀘스트 이미 있음");
            else if (labIndex < 0) return sb.Append("'연구소로 가기' 퀘스트 없음").ToString();
            else
            {
                int at = labIndex + 1;
                quests.InsertArrayElementAtIndex(labIndex);   // 복사본이 labIndex+1 에 생김
                var q = quests.GetArrayElementAtIndex(at);
                q.FindPropertyRelative("title").stringValue = "연구 일지 읽기";
                q.FindPropertyRelative("type").intValue = (int)QuestType.ReadJournal;
                q.FindPropertyRelative("materials").arraySize = 0;
                q.FindPropertyRelative("enemyPrefab").objectReferenceValue = null;
                q.FindPropertyRelative("location").objectReferenceValue = null;
                q.FindPropertyRelative("radius").floatValue = 2f;
                q.FindPropertyRelative("zoneName").stringValue = "";
                q.FindPropertyRelative("item").objectReferenceValue = null;
                q.FindPropertyRelative("towerBlueprint").objectReferenceValue = null;
                q.FindPropertyRelative("amount").intValue = 1;
                q.FindPropertyRelative("rewards").arraySize = 0;
                q.FindPropertyRelative("tip").stringValue = "연구소 가장 안쪽 방에 연구 일지가 있다. 가까이 가서 F를 누르자.";
                q.FindPropertyRelative("tutorialOnly").boolValue = false;
                so.ApplyModifiedProperties();
            }
            for (int i = 0; i < quests.arraySize; i++)
                sb.AppendLine($"{i + 1}. {quests.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue}");

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
