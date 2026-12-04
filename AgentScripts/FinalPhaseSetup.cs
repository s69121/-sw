using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FinalPhaseSetup
{
    const string MaterialsTip =
        "기본 재료는 기지 <color=#ffb35a>오른쪽 위 야적장</color>에 많이 모여 있습니다. " +
        "재료 위치는 <color=#ffb35a>M</color> 지도와 미니맵에서 확인하세요. 이미 가진 재료도 인정됩니다.";
    const string DemonTip =
        "마왕이 오기 전에 기지 <color=#ffb35a>오른쪽 위 야적장</color>에서 재료를 모아 두세요. " +
        "<color=#ff6a6a>마왕이 나타나면</color> 타워를 지으세요.";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "플레이 중이라 중단";
        var sb = new StringBuilder();
        const string scenePath = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool openedHere = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive); openedHere = true; }
        bool wasDirty = scene.isDirty;
        sb.AppendLine($"openedHere={openedHere} dirtyBefore={wasDirty}");
        try
        {
            QuestManager qm = null;
            MaterialSpawner spawner = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (qm == null) qm = root.GetComponentInChildren<QuestManager>(true);
                if (spawner == null) spawner = root.GetComponentInChildren<MaterialSpawner>(true);
            }
            if (qm == null || spawner == null) return "QuestManager / MaterialSpawner 없음";

            // 1) 기본 재료: 맵 전체는 줄이고 야적장은 늘리기
            var sso = new SerializedObject(spawner);
            var rules = sso.FindProperty("rules");
            for (int i = 0; i < rules.arraySize; i++)
            {
                var r = rules.GetArrayElementAtIndex(i);
                string label = r.FindPropertyRelative("label").stringValue;
                bool common = label.EndsWith("(공통)"), yard = label.EndsWith("(야적장)");
                if (!common && !yard) continue;
                if (!(label.StartsWith("기어") || label.StartsWith("녹슨부품") || label.StartsWith("철광석"))) continue;
                r.FindPropertyRelative("overrideSettings").boolValue = true;
                if (common)
                {
                    r.FindPropertyRelative("interval").floatValue = 15f;
                    r.FindPropertyRelative("count").intValue = 5;
                    r.FindPropertyRelative("maxAlive").intValue = 15;
                    sb.AppendLine($"{label}: 15초 / 5개 / 최대 15");
                }
                else
                {
                    r.FindPropertyRelative("interval").floatValue = 10f;
                    r.FindPropertyRelative("count").intValue = 3;
                    r.FindPropertyRelative("maxAlive").intValue = 30;
                    sb.AppendLine($"{label}: 10초 / 3개 / 최대 30");
                }
            }
            sso.ApplyModifiedProperties();

            // 2) 퀘스트: 재료 모으기 TIP + 마지막에 '마왕 쓰러뜨리기'
            var demon = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/pref/DemonKing.prefab")?.GetComponent<Enemy>();
            if (demon == null) return sb.Append("DemonKing.prefab / Enemy 없음").ToString();

            var qso = new SerializedObject(qm);
            var quests = qso.FindProperty("quests");
            bool hasDemon = false;
            for (int i = 0; i < quests.arraySize; i++)
            {
                var q = quests.GetArrayElementAtIndex(i);
                string t = q.FindPropertyRelative("title").stringValue;
                if (t == "타워 제작 재료 모으기") { q.FindPropertyRelative("tip").stringValue = MaterialsTip; sb.AppendLine("TIP 수정: 타워 제작 재료 모으기"); }
                if (t == "마왕 쓰러뜨리기") hasDemon = true;
            }
            if (hasDemon) sb.AppendLine("마왕 쓰러뜨리기 이미 있음");
            else
            {
                int last = quests.arraySize - 1;
                quests.InsertArrayElementAtIndex(last);   // 복사본이 맨 끝에 생김
                var q = quests.GetArrayElementAtIndex(last + 1);
                q.FindPropertyRelative("title").stringValue = "마왕 쓰러뜨리기";
                q.FindPropertyRelative("type").intValue = (int)QuestType.DefeatEnemy;
                q.FindPropertyRelative("materials").arraySize = 0;
                q.FindPropertyRelative("enemyPrefab").objectReferenceValue = demon;
                q.FindPropertyRelative("location").objectReferenceValue = null;
                q.FindPropertyRelative("radius").floatValue = 2f;
                q.FindPropertyRelative("zoneName").stringValue = "";
                q.FindPropertyRelative("item").objectReferenceValue = null;
                q.FindPropertyRelative("towerBlueprint").objectReferenceValue = null;
                q.FindPropertyRelative("amount").intValue = 1;
                q.FindPropertyRelative("rewards").arraySize = 0;
                q.FindPropertyRelative("tip").stringValue = DemonTip;
                q.FindPropertyRelative("tutorialOnly").boolValue = false;
                sb.AppendLine("추가: 마왕 쓰러뜨리기");
            }
            qso.ApplyModifiedProperties();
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
