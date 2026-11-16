using UnityEngine;
using UnityEngine.EventSystems;

public class MapRegionHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("지역 이름")]
    public string regionName;

    [Header("지역 테두리")]
    public GameObject outline;

    [Header("아이템 정보창")]
    public GameObject itemPanel;

    void Start()
    {
        if (outline != null)
            outline.SetActive(false);

        if (itemPanel != null)
            itemPanel.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (outline != null)
            outline.SetActive(true);

        if (itemPanel != null)
            itemPanel.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (outline != null)
            outline.SetActive(false);

        if (itemPanel != null)
            itemPanel.SetActive(false);
    }
}