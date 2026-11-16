using UnityEditor;
using UnityEngine;

public static class ItemDump
{
    public static string Run()
    {
        string s = "";
        foreach (var guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            var d = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            s += $"{d.itemName} type={d.itemType} tower={(d.towerPrefab ? d.towerPrefab.name : "-")}";
            if (d.requiredMaterials != null && d.requiredMaterials.Length > 0)
            {
                s += " needs: ";
                foreach (var m in d.requiredMaterials) s += $"{(m.item ? m.item.itemName : "?")}x{m.amount} ";
            }
            s += "\n";
        }
        var ws = Object.FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        s += $"\nWaveSystem: playerTarget={(ws.playerTarget ? ws.playerTarget.name : "null")} baseHealth={(ws.baseHealth ? ws.baseHealth.name : "null")} duration={ws.waveDurationSeconds} interval={ws.spawnIntervalSeconds} delay={ws.waveDelay}\n";
        for (int i = 0; i < ws.waves.Length; i++)
        {
            s += $"W{i + 1}: ";
            foreach (var m in ws.waves[i].monster) s += $"{(m.enemyPrefab ? m.enemyPrefab.name : "null")}x{m.EnemyCount} ";
            s += "\n";
        }
        var p = GameObject.FindWithTag("Player");
        var so = new SerializedObject(p.GetComponent<PlayerMovement>());
        var ph = p.GetComponent<PlayerHealth>();
        s += $"player speed={so.FindProperty("moveSpeed").floatValue} hp={(ph ? new SerializedObject(ph).FindProperty("maxHealth").floatValue.ToString() : "(runtime added, default 100)")}\n";
        return s;
    }
}
