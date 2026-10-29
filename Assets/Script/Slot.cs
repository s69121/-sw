using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Slot : MonoBehaviour
{
    public Image iconImage;           // 광석 이미지가 들어갈 icon 오브젝트의 Image 컴포넌트
    public TextMeshProUGUI countText;  // 수량이 표시될 countstone 오브젝트의 TextMeshPro 컴포넌트

    [HideInInspector] public string itemName;  // 아이템 이름 (구분용)
    [HideInInspector] public int itemCount;    // 아이템 개수

    private void Awake()
    {
        ClearSlot();
    }

    // 슬롯에 아이템을 처음 넣거나 갱신할 때 호출하는 함수
    public void UpdateSlot(string name, Sprite icon, int count)
    {
        itemName = name;
        itemCount = count;

        // 아이콘 이미지 장착 및 켜기
        iconImage.sprite = icon;
        iconImage.gameObject.SetActive(true);

        // 개수가 2개 이상일 때만 텍스트(x2 등) 표시, 1개면 숨김
        if (itemCount > 1)
        {
            countText.text = "x" + itemCount;
            countText.gameObject.SetActive(true);
        }
        else
        {
            countText.text = "";
            countText.gameObject.SetActive(false);
        }
    }

    // 슬롯을 비우는 함수
    public void ClearSlot()
    {
        itemName = "";
        itemCount = 0;
        iconImage.sprite = null;
        iconImage.gameObject.SetActive(false);
        countText.text = "";
        countText.gameObject.SetActive(false);
    }
}