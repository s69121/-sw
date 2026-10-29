using Unity.Mathematics;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

[System.Serializable]
public class Recipe
{
    public GameObject part1;
    public GameObject part2;
    public GameObject part3;
    public GameObject resultPrefab;
    public bool isTower;
}

public class Crafting : MonoBehaviour
{
    public Slot slot1;
    public Slot slot2;
    public Slot slot3;
    public Recipe[] recipes;
    public Transform spawnPoint;
    public Transform[] towerPoint;

    public int invenCount = 0;

    public void Craft()
    {
        // 1. 슬롯 중 하나라도 비어있으면 제작 진행 안 함 (slot3 체크 추가)
        if (slot1.currentObject == null || slot2.currentObject == null || slot3.currentObject == null)
        {
            Debug.Log("재료가 부족합니다!");
            return;
        }

        for (int i = 0; i < recipes.Length; i++)
        {
            // 2. 레시피 일치 여부 확인
            if (slot1.currentObject.name.Contains(recipes[i].part1.name) &&
                slot2.currentObject.name.Contains(recipes[i].part2.name) &&
                slot3.currentObject.name.Contains(recipes[i].part3.name))
            {
                // 3. 타워 제작일 경우 위치 배열 초과 방지 체크
                if (recipes[i].isTower)
                {
                    if (invenCount < towerPoint.Length)
                    {
                        Instantiate(recipes[i].resultPrefab, towerPoint[invenCount].position, Quaternion.identity);
                        invenCount++;
                    }
                    else
                    {
                        Debug.LogWarning("더 이상 타워를 설치할 공간이 없습니다!");
                        return;
                    }
                }
                else
                {
                    Instantiate(recipes[i].resultPrefab, spawnPoint.position, Quaternion.identity);
                }

                // 4. 재료 슬롯 비우기 및 오브젝트 삭제
                Destroy(slot1.currentObject);
                Destroy(slot2.currentObject);
                Destroy(slot3.currentObject);

                slot1.currentObject = null;
                slot2.currentObject = null;
                slot3.currentObject = null;

                break;
            }
        }
    }
}
