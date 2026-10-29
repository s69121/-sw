using UnityEngine;

public class CreateGear : MonoBehaviour
{
    public GameObject prefab;

    public float minX = -5f;
    public float maxX = 5f;
    public float minY = -3f;
    public float maxY = 3f;

    public void Spawn()
    {
        float x = Random.Range(minX, maxX);
        float y = Random.Range(minY, maxY);

        Vector3 spawnPos = new Vector3(x, y, 0);

        Instantiate(prefab, spawnPos, Quaternion.identity);
    }
}
