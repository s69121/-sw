using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetQuestRewards
{
    const string Dir = "Assets/pref/Material/ItemData/";

    // 퀘스트 제목 → (재료 파일 이름, 개수)
    static readonly Dictionary<string, (string item, int amount)[]> Rewards = new Dictionary<string, (string, int)[]>
    {
        { "방어 타워 설치하기", new[] { ("Gear", 2), ("Rusty", 2), ("IronOre", 2) } },                          // 구리타워 1개
        { "경찰서로 가기",      new[] { ("Gear", 4), ("Rusty", 4), ("IronOre", 4) } },                          // 철타워 1개
        { "공장 열쇠 찾기",     new[] { ("GunPowder", 3), ("Gear", 5), ("Rusty", 5), ("IronOre", 5) } },        // 미니건 1개
        { "공장으로 가기",      new[] { ("Battery", 6), ("IronOre", 6) } },                                     // 레이저 1개
        { "공장 발전기 돌리기", new[] { ("Gear", 4), ("Rusty", 4), ("IronOre", 4) } },                          // 철타워 1개
        { "연구소로 가기",      new[] { ("Dynamite", 5) } },                                                    // 갤럭시용
        { "연구 일지 읽기",     new[] { ("Titanum", 5), ("Meteor", 1) } },                                      // 갤럭시 1개 완성
    };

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
            foreach (var root in scene.GetRootGameObjects())
            {
                qm = root.GetComponentInChildren<QuestManager>(true);
                if (qm != null) break;
            }
            if (qm == null) return "QuestManager 없음";

            // 재료 파일 먼저 전부 확인
            var items = new Dictionary<string, ItemData>();
            foreach (var list in Rewards.Values)
                foreach (var (item, _) in list)
                {
                    if (items.ContainsKey(item)) continue;
                    var data = AssetDatabase.LoadAssetAtPath<ItemData>(Dir + item + ".asset");
                    if (data == null) return $"재료 파일 없음: {Dir}{item}.asset";
                    items[item] = data;
                }

            var so = new SerializedObject(qm);
            var quests = so.FindProperty("quests");
            var done = new HashSet<string>();
            for (int i = 0; i < quests.arraySize; i++)
            {
                var q = quests.GetArrayElementAtIndex(i);
                string title = q.FindPropertyRelative("title").stringValue;
                if (!Rewards.TryGetValue(title, out var list)) continue;
                var rewards = q.FindPropertyRelative("rewards");
                rewards.arraySize = list.Length;
                var parts = new List<string>();
                for (int k = 0; k < list.Length; k++)
                {
                    var r = rewards.GetArrayElementAtIndex(k);
                    r.FindPropertyRelative("item").objectReferenceValue = items[list[k].item];
                    r.FindPropertyRelative("amount").intValue = list[k].amount;
                    parts.Add($"{items[list[k].item].itemName} {list[k].amount}");
                }
                sb.AppendLine($"{i + 1}. {title} → {string.Join(", ", parts)}");
                done.Add(title);
            }
            foreach (var t in Rewards.Keys) if (!done.Contains(t)) sb.AppendLine($"퀘스트 못 찾음: {t}");
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) sb.AppendLine($"saved={EditorSceneManager.SaveScene(scene)}");
            else sb.AppendLine("씬에 저장 안 된 다른 변경이 있어 자동 저장하지 않음");
            return sb.ToString();
        }
        finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
    }
}
