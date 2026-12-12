using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CheckPortals
{
    public static string Run()
    {
        const string path = "Assets/Scenes/Alpha.unity";
        var scene = EditorSceneManager.GetSceneByPath(path);
        bool opened = false;
        if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); opened = true; }
        var sb = new StringBuilder();
        sb.AppendLine($"openedHere={opened} dirty={scene.isDirty} sceneCount={EditorSceneManager.sceneCount}");
        try
        {
            QuestManager qm = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                qm = root.GetComponentInChildren<QuestManager>(true);
                if (qm != null) break;
            }
            if (qm == null) return "QuestManager 없음";
            sb.AppendLine("portals=" + qm.Portals.Count);
            foreach (var p in qm.Portals)
            {
                sb.Append(p.zoneName).Append(": ");
                foreach (var b in p.bosses) sb.Append(b != null ? b.DisplayName + "(" + b.name + ") " : "NULL ");
                sb.AppendLine();
            }
            var cm = Object.FindAnyObjectByType<CityMap>(FindObjectsInactive.Include);
            sb.AppendLine("zones: " + (cm != null ? string.Join(", ", cm.zones.ConvertAll(z => z.name)) : "no CityMap"));
            return sb.ToString();
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
