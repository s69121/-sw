using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Collections;
using Unity.Burst.CompilerServices;
public class RandomMapGenerator : MonoBehaviour
{
    [Header("Map Settings")]
    public int width = 30;
    public int height = 20;

    public float tileDelay = 0.05f;

    public Vector2Int startPosition = new Vector2Int(0, 10);

    [Header("Tile Settings")]
    public Tilemap tilemap;
    public TileBase roadTile;
    public TileBase endTile;

    [Header("Regeneration Settings")]
    public float regenerateInterval = 360f;

    [Header("Path Data")]
    public List<Vector3> enemyPath = new List<Vector3>();

    public bool isGenerated = false;
    public bool isGenerating = false;

    [Header("Play Area Settings")]
    public Grid grid;

    // 길 생성 영역을 구성하는 두 이미지
    public SpriteRenderer playAreaPartA;
    public SpriteRenderer playAreaPartB;

    void Start()
    {
        StartCoroutine(MapCycle());
    }

    void ConfigureGridToPlayArea()
    {
        if (grid == null ||
            playAreaPartA == null ||
            playAreaPartB == null)
        {
            Debug.LogError("Grid 또는 플레이 영역 이미지가 연결되지 않았습니다.");
            return;
        }

        // 첫 번째 플레이 영역 이미지의 실제 월드 범위
        Bounds playAreaBounds = playAreaPartA.bounds;

        // 두 번째 이미지의 범위까지 합치기
        playAreaBounds.Encapsulate(playAreaPartB.bounds);

        // Grid의 셀 크기
        float cellWidth = grid.cellSize.x *
                          Mathf.Abs(grid.transform.lossyScale.x);

        float cellHeight = grid.cellSize.y *
                           Mathf.Abs(grid.transform.lossyScale.y);

        // 이미지 영역의 왼쪽 아래에 Grid 배치
        grid.transform.position = new Vector3(
            playAreaBounds.min.x,
            playAreaBounds.min.y,
            grid.transform.position.z
        );

        // 이미지 영역 크기에 맞춰 맵 크기 계산
        width = Mathf.FloorToInt(playAreaBounds.size.x / cellWidth);
        height = Mathf.FloorToInt(playAreaBounds.size.y / cellHeight);

        // 길은 영역의 세로 중앙에서 시작
        startPosition = new Vector2Int(
            0,
            height / 2
        );

        Debug.Log("플레이 영역 설정 완료");
        Debug.Log("맵 크기: " + width + " x " + height);
        Debug.Log("시작 위치: " + startPosition);
    }

    // 맵을 생성하고 6분마다 다시 생성
    IEnumerator MapCycle()
    {
        // 최초 맵 생성
        yield return StartCoroutine(GenerateMap());

        while (true)
        {
            // 6분 대기
            yield return new WaitForSeconds(regenerateInterval);

            // 새로운 맵 생성
            yield return StartCoroutine(GenerateMap());
        }
    }

    IEnumerator GenerateMap()
    {
        ConfigureGridToPlayArea();

        if (width < 2 || height < 1)
        {
            Debug.LogError("맵의 크기가 올바르지 않습니다.");
            yield break;
        }

        isGenerating = true;
        isGenerated = false;

        // 이전 맵 삭제
        tilemap.ClearAllTiles();

        // 새로운 경로를 임시로 저장할 리스트
        List<Vector3> newPath = new List<Vector3>();

        int currentX = Mathf.Clamp(
            startPosition.x,
            0,
            width - 2
        );

        int currentY = Mathf.Clamp(
            startPosition.y,
            0,
            height - 1
        );

        int lastTurnX = currentX;

        // 시작 지점 생성
        Vector3Int startCell = new Vector3Int(
            currentX,
            currentY,
            0
        );

        tilemap.SetTile(startCell, roadTile);

        newPath.Add(
            tilemap.GetCellCenterWorld(startCell)
        );

        // 오른쪽 방향으로 길 생성
        while (currentX < width - 2)
        {
            currentX++;

            Vector3Int cell = new Vector3Int(
                currentX,
                currentY,
                0
            );

            tilemap.SetTile(cell, roadTile);

            newPath.Add(
                tilemap.GetCellCenterWorld(cell)
            );

            yield return new WaitForSeconds(tileDelay);

            // 마지막 방향 변경 위치로부터 2칸 이상 떨어졌는지 확인
            if (currentX - lastTurnX >= 2)
            {
                int direction = Random.Range(-1, 2);

                int nextY = Mathf.Clamp(
                    currentY + direction,
                    0,
                    height - 1
                );

                // 실제 방향 변경이 발생한 경우
                if (nextY != currentY)
                {
                    currentY = nextY;
                    lastTurnX = currentX;

                    Vector3Int turnCell = new Vector3Int(
                        currentX,
                        currentY,
                        0
                    );

                    tilemap.SetTile(turnCell, roadTile);

                    newPath.Add(
                        tilemap.GetCellCenterWorld(turnCell)
                    );

                    yield return new WaitForSeconds(tileDelay);
                }
            }
        }

        // 도착 지점 생성
        Vector3Int endCell = new Vector3Int(
            width - 1,
            currentY,
            0
        );

        tilemap.SetTile(endCell, endTile);

        // 도착 타일도 몬스터 이동 경로에 추가
        newPath.Add(
            tilemap.GetCellCenterWorld(endCell)
        );

        // 타일 연결 상태 갱신
        tilemap.RefreshAllTiles();

        // 새로운 경로로 교체
        enemyPath = newPath;

        // 맵 생성 완료
        isGenerated = true;
        isGenerating = false;

        Debug.Log("새로운 랜덤 맵 생성 완료!");
       
    }

}
