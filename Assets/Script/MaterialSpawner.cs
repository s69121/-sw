using System.Collections.Generic;
using UnityEngine;

public class MaterialSpawner : MonoBehaviour
{
    [Header("생성할 재료 프리팹")]
    public GameObject[] materialPrefabs;

    [Header("생성 범위 (Spawner 위치 기준)")]
    public Vector2 spawnAreaSize = new Vector2(20f, 15f);

    [Header("생성 설정")]
    public float spawnInterval = 3f;
    public int maxMaterials = 30;
    public int startSpawnCount = 10;

    private List<GameObject> spawnedMaterials = new List<GameObject>();

    private float spawnTimer;

    void Start()
    {
        // 게임 시작 시 재료 생성
        for (int i = 0; i < startSpawnCount; i++)
        {
            SpawnMaterial();
        }
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;

            SpawnMaterial();
        }
    }

    void SpawnMaterial()
    {
        // 획득하거나 파괴된 재료 제거
        spawnedMaterials.RemoveAll(item => item == null);

        if (spawnedMaterials.Count >= maxMaterials)
            return;

        if (materialPrefabs.Length == 0)
            return;

        // 랜덤 재료 선택
        GameObject prefab = materialPrefabs[Random.Range(0, materialPrefabs.Length)];

        if (prefab == null)
            return;

        // 랜덤 좌표 계산
        float randomX = Random.Range(-spawnAreaSize.x / 2f, spawnAreaSize.x / 2f);

        float randomY = Random.Range(-spawnAreaSize.y / 2f, spawnAreaSize.y / 2f);

        Vector3 spawnPosition = transform.position + new Vector3(randomX, randomY, 0f);

        // 재료 생성
        GameObject material = Instantiate(prefab,spawnPosition,Quaternion.identity);

        spawnedMaterials.Add(material);
    }

    // Scene 뷰에서 생성 범위 표시
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireCube(transform.position, new Vector3(spawnAreaSize.x,spawnAreaSize.y,0f));
    }
}