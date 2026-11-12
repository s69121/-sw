using System.Reflection;
using UnityEngine;

public static class LayoutDebug
{
    public static string Run()
    {
        var t = typeof(BuildingLayout);
        var f = t.GetField("cachedMap", BindingFlags.NonPublic | BindingFlags.Static);
        object before = f.GetValue(null);
        var b = BuildingLayout.Get("연구소");
        object after = f.GetValue(null);
        string Desc(object o) => o == null ? "C#null" : ((Object)o) == null ? "destroyed" : "alive " + ((CityMap)o).min;
        var live = Object.FindAnyObjectByType<CityMap>();
        return $"instance={Desc(CityMap.Instance)} live={Desc(live)} same={(object)live == (object)CityMap.Instance} cachedIsInstance={(object)after == (object)CityMap.Instance} before={Desc(before)} after={Desc(after)} lab={(b != null)} center00={BuildingLayout.CenterOf(Vector2Int.zero)} asm={t.Assembly.GetName().Name}";
    }
}
