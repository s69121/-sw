using UnityEngine;
using UnityEngine.Rendering;

// Compare ground positions across actors while keeping each actor's sprites/effects together.
[DisallowMultipleComponent]
[RequireComponent(typeof(SortingGroup))]
[DefaultExecutionOrder(100)]
public class ActorDepthSorting : MonoBehaviour
{
    [SerializeField] private Transform groundAnchor;
    [SerializeField] private string sortingLayerName = "Monster";
    [Tooltip("앞뒤 기준점의 월드 Y 보정값. 양수일수록 뒤에 그려집니다.")]
    [SerializeField] private float groundOffsetY;
    private SortingGroup sortingGroup;

    public static void Attach(GameObject visualRoot, Transform anchor)
    {
        Attach(visualRoot, anchor, "Monster");
    }

    public static void Attach(GameObject visualRoot, Transform anchor, string layerName)
    {
        ActorDepthSorting sorter = visualRoot.GetComponent<ActorDepthSorting>();
        if (sorter == null) sorter = visualRoot.AddComponent<ActorDepthSorting>();
        sorter.groundAnchor = anchor;
        sorter.sortingLayerName = string.IsNullOrWhiteSpace(layerName) ? "Monster" : layerName;
        sorter.Refresh();
    }

    private void LateUpdate() { Refresh(); }

    private void Refresh()
    {
        if (sortingGroup == null) sortingGroup = GetComponent<SortingGroup>();
        Transform anchor = groundAnchor != null ? groundAnchor : transform;
        sortingGroup.sortingLayerName = sortingLayerName;
        sortingGroup.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(-(anchor.position.y + groundOffsetY) * 100f), -30000, 30000);
    }
}
