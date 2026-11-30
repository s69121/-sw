
using UnityEngine;

public static class MaterialMapTracker
{
    public static ItemData SelectedItem { get; private set; }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SelectedItem = null;
    }

    public static void TrackItem(ItemData item)
    {
        SelectedItem = item;
    }

    public static void ClearTracking()
    {
        SelectedItem = null;
    }
}
