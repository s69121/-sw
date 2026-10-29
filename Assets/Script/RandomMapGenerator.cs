using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Collections;
using Unity.Burst.CompilerServices;
public class RandomMapGenerator : MonoBehaviour
{
    public int width = 30;
    public int height = 20;
    public float tileDelay = 0.05f;
    public Vector2Int startPosition = new Vector2Int(0, 10);
    public Tilemap tilemap;
    public TileBase roadTile;

    public List<Vector3> enemyPath = new List<Vector3>();
    public bool isGenerated = false;
    public TileBase endTile;
    void Start()
    {
        StartCoroutine(GenerateMap());
    }

    IEnumerator GenerateMap()
    {
        isGenerated = false;
        tilemap.ClearAllTiles();
        enemyPath.Clear();

        int currentX = startPosition.x;
        int currentY = Mathf.Clamp(startPosition.y, 0, height - 1);
        int lastTurnX = currentX - 2;

        Vector3Int startCell = new Vector3Int(currentX, currentY, 0);
        tilemap.SetTile(startCell, roadTile);
        enemyPath.Add(tilemap.GetCellCenterWorld(startCell));

        while (currentX < width - 1)
        {
            currentX++;

            Vector3Int cell = new Vector3Int(currentX, currentY, 0);
            tilemap.SetTile(cell, roadTile);
            enemyPath.Add(tilemap.GetCellCenterWorld(cell));

            yield return new WaitForSeconds(tileDelay);

            if (currentX - lastTurnX >= 2)
            {
                int direction = Random.Range(-1, 2);
                int nextY = Mathf.Clamp(currentY + direction, 0, height - 1);

                if (nextY != currentY)
                {
                    currentY = nextY;
                    lastTurnX = currentX;

                    Vector3Int turnCell = new Vector3Int(currentX, currentY, 0);
                    tilemap.SetTile(turnCell, roadTile);
                    enemyPath.Add(tilemap.GetCellCenterWorld(turnCell));

                    yield return new WaitForSeconds(tileDelay);
                }
            }
        }
        Vector3Int endCell = new Vector3Int(currentX + 1, currentY, 0);
        tilemap.SetTile(endCell, endTile);
        isGenerated = true;
    }
}
