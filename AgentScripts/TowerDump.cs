using UnityEditor;
using UnityEngine;

public static class TowerDump
{
    public static string Run()
    {
        string s = "";
        foreach (var n in new[] { "CopperTower", "IronTower", "GoldTower", "DiaTower", "Minigun", "BladeTowe", "GalaxyTower" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/pref/Tower/{n}.prefab");
            if (go == null) { s += n + ": missing\n"; continue; }
            s += $"{n}:";
            foreach (var c in go.GetComponentsInChildren<Component>(true))
            {
                if (c == null || c is Transform || c is SpriteRenderer) continue;
                s += $" [{c.GetType().Name}";
                if (c is MonoBehaviour)
                {
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    if (it.NextVisible(true))
                        do
                        {
                            if (it.propertyType == SerializedPropertyType.Float) s += $" {it.name}={it.floatValue:0.##}";
                            else if (it.propertyType == SerializedPropertyType.Integer && it.name != "m_ObjectHideFlags") s += $" {it.name}={it.intValue}";
                        } while (it.NextVisible(false));
                }
                if (c is Collider2D col) s += $" layer={LayerMask.LayerToName(c.gameObject.layer)} trigger={col.isTrigger}";
                s += "]";
            }
            s += "\n";
        }
        return s;
    }
}
