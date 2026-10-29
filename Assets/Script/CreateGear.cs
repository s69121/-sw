using UnityEngine;

[System.Serializable]
public class MineItem
{
    public string itemName;       // 아이템 이름 (철, 구리, 금 등)
    public GameObject itemPrefab; // 해당 아이템 프리팹
    [Range(0, 100)] public float dropRate; // 확률 (가중치)
}

public class CreateGear : MonoBehaviour
{
    public MineItem[] mineItems; // 인스펙터에서 설정할 확률 아이템 목록

    public float minX = -5f;
    public float maxX = 5f;
    public float minY = -3f;
    public float maxY = 3f;

    public void Spawn()
    {
        if (mineItems == null || mineItems.Length == 0)
        {
            Debug.LogWarning("채굴할 아이템 목록이 비어있습니다!");
            return;
        }

        // 1. 모든 아이템의 확률(가중치) 총합 구하기
        float totalRate = 0f;
        foreach (var item in mineItems)
        {
            totalRate += item.dropRate;
        }

        // 2. 0부터 총합 사이의 랜덤한 숫자 뽑기
        float randomValue = Random.Range(0f, totalRate);
        float currentSum = 0f;

        GameObject selectedPrefab = null;

        // 3. 확률에 따라 당첨된 아이템 프리팹 선택
        foreach (var item in mineItems)
        {
            currentSum += item.dropRate;
            if (randomValue <= currentSum)
            {
                selectedPrefab = item.itemPrefab;
                break;
            }
        }

        // 4. 선택된 프리팹이 있다면 지정된 범위 내 랜덤 위치에 생성
        if (selectedPrefab != null)
        {
            float x = Random.Range(minX, maxX);
            float y = Random.Range(minY, maxY);
            Vector3 spawnPos = new Vector3(x, y, 0);

            Instantiate(selectedPrefab, spawnPos, Quaternion.identity);
        }
    }
}