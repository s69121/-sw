using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; // 1. 이벤트 시스템 추가

public class WorkSlot : MonoBehaviour, IPointerClickHandler // 2. 클릭 인터페이스 상속
{
    public Image iconImage;

    [HideInInspector] public string itemName = "";
    [HideInInspector] public Sprite itemSprite;

    void SetItem(string name, Sprite sprite)
    {
        itemName = name;
        itemSprite = sprite;

        if (iconImage != null)
        {
            iconImage.sprite = itemSprite;
            iconImage.gameObject.SetActive(true);
        }
    }

    public void AssignItem(string name, Sprite sprite)
    {
        SetItem(name, sprite);
    }

    public void ClearSlot()
    {
        itemName = "";
        itemSprite = null;

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false);
        }
    }

    // ★ 3. 격자모양(제작대 슬롯)을 마우스로 클릭했을 때 실행되는 함수
    public void OnPointerClick(PointerEventData eventData)
    {
        // 이미 빈 칸이면 클릭해도 할 게 없음
        if (string.IsNullOrEmpty(itemName)) return;

        Debug.Log($"제작대 슬롯에 있던 {itemName} 클릭됨! 슬롯 비우기");

        // 예시: 제작대 칸을 클릭하면 아이템을 다시 쏙 빼서 비워주는 기능
        ClearSlot();

        // (만약 클릭했을 때 인벤토로 돌려보내거나 다른 처리를 하고 싶다면 여기에 추가할 수 있습니다!)
    }
}