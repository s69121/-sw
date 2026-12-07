using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StartGalaxy
{
    static ItemPickup Find(string name)
    {
        foreach (var p in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
            if (p.name == name) return p;
        return null;
    }

    public static string Info()
    {
        var sb = new StringBuilder();
        var far = Find("갤럭시타워청사진");
        var galaxy = far != null ? far.itemData : null;
        sb.AppendLine("galaxy item=" + (galaxy ? AssetDatabase.GetAssetPath(galaxy) + " prefab=" + (galaxy.towerPrefab ? galaxy.towerPrefab.name : "-") : "null"));
        if (galaxy != null)
            foreach (var m in galaxy.requiredMaterials)
                sb.AppendLine($"  need {m.item.name}/{m.item.itemName} x{m.amount}");
        var gold = Find("금타워 청사진");
        sb.AppendLine("gold pickup: " + (gold ? gold.transform.position + " sprite=" + (gold.GetComponentInChildren<SpriteRenderer>()?.sprite?.name) : "null"));
        var copper = Find("기본타워청사진");
        sb.AppendLine("copper pickup sprite=" + copper.GetComponentInChildren<SpriteRenderer>()?.sprite?.name);
        var gear = Find("기어");
        sb.AppendLine("gear pickup prefab=" + AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(gear.gameObject)));
        var ms = Object.FindAnyObjectByType<MaterialSpawner>();
        foreach (var r in ms.rules)
            if (r.prefab != null) sb.AppendLine($"  rule {r.label}: {AssetDatabase.GetAssetPath(r.prefab)} item={r.prefab.GetComponent<ItemPickup>()?.itemData?.name}");
        sb.AppendLine("scene dirty=" + EditorSceneManager.GetActiveScene().isDirty);
        return sb.ToString();
    }
}
