using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MapItemTooltip : MonoBehaviour
{
    public GameObject tooltipPanel;
    public TMP_Text regionNameText;

    public Transform itemIconContainer;
    public GameObject itemIconPrefab;

    public void ShowItems(string regionName, Sprite[] itemSprites)
    {
        regionNameText.text = regionName;

        // 이전 지역 아이콘 삭제
        foreach (Transform child in itemIconContainer)
        {
            Destroy(child.gameObject);
        }

        // 새로운 지역 아이콘 생성
        foreach (Sprite sprite in itemSprites)
        {
            if (sprite == null)
                continue;

            GameObject iconObject = Instantiate(
                itemIconPrefab,
                itemIconContainer
            );

            Image image = iconObject.GetComponent<Image>();

            if (image != null)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
            }
        }

        tooltipPanel.SetActive(true);
    }

    public void HideItems()
    {
        tooltipPanel.SetActive(false);
    }
}