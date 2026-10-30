using UnityEngine;
using UnityEngine.UI;

public class WorkSlot : MonoBehaviour
{
    public Image iconImage; // 아이콘을 띄울 이미지 컴포넌트

    [HideInInspector] public string itemName = "";
    [HideInInspector] public Sprite itemSprite;

    private void Awake()
    {
        // 만약 인스펙터에서 연결을 안 했다면 자기 자신이나 자식에서 Image를 자동으로 찾음
        if (iconImage == null)
        {
            iconImage = GetComponentInChildren<Image>(true);
        }

        // 시작할 때는 비워두기
        ClearSlot();
    }

    // 아이템을 제작대 슬롯에 배치
    public void AssignItem(string name, Sprite sprite)
    {
        itemName = name;
        itemSprite = sprite;

        if (iconImage != null)
        {
            iconImage.sprite = itemSprite;
            iconImage.gameObject.SetActive(true); // 이미지 켜기
        }
    }

    // 슬롯 비우기
    public void ClearSlot()
    {
        itemName = "";
        itemSprite = null;

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false); // 이미지 끄기
        }
    }
}