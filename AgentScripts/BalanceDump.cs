using UnityEditor;
using UnityEngine;

public static class BalanceDump
{
    static string Props(Object o, params string[] names)
    {
        var so = new SerializedObject(o);
        string s = "";
        foreach (var n in names)
        {
            var p = so.FindProperty(n);
            if (p == null) continue;
            string v = p.propertyType switch
            {
                SerializedPropertyType.Float => p.floatValue.ToString("0.##"),
                SerializedPropertyType.Integer => p.intValue.ToString(),
                SerializedPropertyType.Boolean => p.boolValue.ToString(),
                SerializedPropertyType.Enum => p.enumDisplayNames[p.enumValueIndex],
                SerializedPropertyType.String => p.stringValue,
                SerializedPropertyType.ObjectReference => p.objectReferenceValue ? p.objectReferenceValue.name : "null",
                _ => "?"
            };
            s += $"{n}={v} ";
        }
        return s;
    }

    public static string Run()
    {
        string log = "== Enemies ==\n";
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/pref" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var e = go.GetComponent<Enemy>();
            if (e != null)
            {
                log += $"{go.name} [{path}]: " + Props(e, "displayName", "role", "traitType", "moveSpeed", "health", "maxHealth", "attackDamage", "attackInterval", "playerAttackRange", "wallCheckRadius") +
                    Props(e, "traitSettings.rangedAttackRange", "traitSettings.hitsPerHealthLoss", "traitSettings.ignoresPhysicalDamage", "traitSettings.effectDuration", "traitSettings.invisibilityInterval", "traitSettings.healPerAttack", "traitSettings.summonCount", "traitSettings.summonInterval", "traitSettings.maxLivingSummons", "traitSettings.gazeRange") + "\n";
                continue;
            }
            var t = go.GetComponent<Tower>();
            var comps = go.GetComponents<MonoBehaviour>();
            foreach (var c in comps)
            {
                if (c == null) continue;
                string n = c.GetType().Name;
                if (n.Contains("Tower") || n.Contains("Minigun") || n.Contains("Snipe"))
                {
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    string s = "";
                    if (it.NextVisible(true))
                        do
                        {
                            if (it.name == "m_Script") continue;
                            if (it.propertyType == SerializedPropertyType.Float) s += $"{it.name}={it.floatValue:0.##} ";
                            else if (it.propertyType == SerializedPropertyType.Integer) s += $"{it.name}={it.intValue} ";
                        } while (it.NextVisible(false));
                    log += $"TOWER {go.name}.{n}: {s}\n";
                }
            }
        }
        return log;
    }
}
