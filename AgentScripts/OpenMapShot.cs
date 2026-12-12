using System.Linq;
using UnityEngine;

public static class OpenMapShot
{
    public static string Open()
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        if (ui == null) return "no map ui";
        var m = typeof(MapUIManager).GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Where(x => x.GetParameters().Length == 0 && (x.Name.Contains("Open") || x.Name.Contains("Toggle"))).Select(x => x.Name);
        return string.Join(",", m);
    }

    public static string Call(string method)
    {
        var ui = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        typeof(MapUIManager).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(ui, null);
        return "ok";
    }

    public static string Errors()
    {
        return "";
    }
}
