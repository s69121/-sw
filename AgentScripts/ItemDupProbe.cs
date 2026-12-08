using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ItemDupProbe
{
    // 이름이 같은데 서로 다른 재료 ItemData 에셋 찾기 + 어디서 쓰이는지
    public static string Run()
    {
        var sb = new StringBuilder();
        var byName = new Dictionary<string, List<ItemData>>();
        foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            var d = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (d == null || d.itemType != ItemType.Material) continue;
            if (!byName.TryGetValue(d.itemName, out var l)) byName[d.itemName] = l = new List<ItemData>();
            l.Add(d);
        }
        foreach (var kv in byName)
            if (kv.Value.Count > 1)
            {
                sb.AppendLine("DUP " + kv.Key);
                foreach (var d in kv.Value) sb.AppendLine("   " + AssetDatabase.GetAssetPath(d));
            }

        // 스포너 규칙이 쓰는 에셋
        var ms = Object.FindAnyObjectByType<MaterialSpawner>();
        if (ms != null)
            foreach (var r in ms.rules)
            {
                var p = r?.prefab != null ? r.prefab.GetComponent<ItemPickup>() : null;
                if (p?.itemData != null) sb.AppendLine("spawner: " + p.itemData.itemName + " -> " + AssetDatabase.GetAssetPath(p.itemData));
            }

        // 씬에 놓인 재료 픽업이 쓰는 에셋 (종류별 개수)
        var counts = new Dictionary<ItemData, int>();
        foreach (var p in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
            if (p.itemData != null && p.itemData.itemType == ItemType.Material)
                counts[p.itemData] = (counts.TryGetValue(p.itemData, out int c) ? c : 0) + 1;
        foreach (var kv in counts) sb.AppendLine($"scene: {kv.Key.itemName} x{kv.Value} -> {AssetDatabase.GetAssetPath(kv.Key)}");

        // 적이 떨어뜨리는 재료 (프리팹의 drop 관련 필드 이름은 모르므로 Enemy 프리팹을 직렬화해서 ItemData 참조 찾기)
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith("Assets/")) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null || go.GetComponent<Enemy>() == null) continue;
            foreach (var dep in AssetDatabase.GetDependencies(path, true))
                if (dep.EndsWith(".asset"))
                {
                    var d = AssetDatabase.LoadAssetAtPath<ItemData>(dep);
                    if (d != null && d.itemType == ItemType.Material) sb.AppendLine($"enemy {go.name} drops {d.itemName} -> {dep}");
                }
        }
        return sb.ToString();
    }
}
