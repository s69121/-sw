
using System;
using UnityEngine;

public static class MaterialMapTracker
{
    public static ItemData SelectedItem { get; private set; }

    // 아이템 위치 표시를 켰을 때 알림 (제작창 재료 그림 / 지도 목록 클릭). 튜토리얼에서 사용
    public static event Action<ItemData> Tracked;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SelectedItem = null;
        Tracked = null;
    }

    public static void TrackItem(ItemData item)
    {
        SelectedItem = item;
        Tracked?.Invoke(item);
    }

    public static void ClearTracking()
    {
        SelectedItem = null;
    }
}
