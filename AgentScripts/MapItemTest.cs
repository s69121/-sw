using System.Collections;
using System.Reflection;
using UnityEngine;

public static class MapItemTest
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string OpenAlpha()
    {
        var s = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        if (s.isDirty) return "ABORT dirty " + s.path;
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Alpha.unity");
        return "opened Alpha (was " + s.path + ")";
    }

    public static string Open()
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>();
        if (ui == null) return "no MapUIManager";
        typeof(MapUIManager).GetMethod("ToggleMap", F).Invoke(ui, null);
        return "map open=" + ui.mapPanel.activeSelf;
    }

    // index번째 아이템 칸 클릭
    public static string Pick(int index)
    {
        var b = Object.FindAnyObjectByType<MiniMapItemBadges>();
        if (b == null) return "no badges";
        var entries = (IList)typeof(MiniMapItemBadges).GetField("entries", F).GetValue(b);
        if (index >= entries.Count) return "entries=" + entries.Count;
        typeof(MiniMapItemBadges).GetMethod("Select", F).Invoke(b, new[] { entries[index] });
        var markers = (IList)typeof(MiniMapItemBadges).GetField("markers", F).GetValue(b);
        var item = (ItemData)entries[index].GetType().GetField("item").GetValue(entries[index]);
        return "entries=" + entries.Count + " picked=" + item.itemName + " markers=" + markers.Count;
    }
    public static string Pick0() => Pick(0);
    public static string Pick3() => Pick(3);
}
