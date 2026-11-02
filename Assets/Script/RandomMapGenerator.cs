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
    public float previewLeadTime = 30f;

    [Header("Preview Settings")]
    public GameObject previewArrowPrefab;
    public LineRenderer previewLine;

    private GameObject previewArrow;

    [Header("Path Data")]
    public List<Vector3> enemyPath = new List<Vector3>();
    private List<Vector3Int> plannedPath = new List<Vector3Int>();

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
        // 게임 시작 시 첫 번째 길 생성
        ConfigureGridToPlayArea();

        if (width < 2 || height < 1)
        {
            Debug.LogError("맵의 크기가 올바르지 않습니다.");
            yield break;
        }

        plannedPath = CreateRandomPath();
        ApplyPath(plannedPath);

        while (true)
        {
            // 다음 맵이 바뀌기 30초 전까지 대기
            float waitTime = Mathf.Max(0f, regenerateInterval - previewLeadTime);
            yield return new WaitForSeconds(waitTime);

            // 다음에 생성될 길을 미리 결정
            plannedPath = CreateRandomPath();

            // 미리 결정된 길을 빨간 화살표로 표시
            ShowPreview(plannedPath);

            Debug.Log("30초 후 맵이 변경됩니다.");

            // 맵 변경 시점까지 대기
            yield return new WaitForSeconds(previewLeadTime);

            // 화살표 제거
            ClearPreview();

            // 미리 보여준 경로 그대로 맵 변경
            yield return StartCoroutine(ApplyPathRoutine(plannedPath));

            Debug.Log("6분 경과: 미리 표시한 경로로 맵 변경 완료!");
        }
    }
    // 무작위 경로를 셀 좌표로 미리 생성
    List<Vector3Int> CreateRandomPath()
    {
        List<Vector3Int> path = new List<Vector3Int>();

        int currentX = Mathf.Clamp(startPosition.x, 0, width - 2);
        int currentY = Mathf.Clamp(startPosition.y, 0, height - 1);

        int lastTurnX = currentX;

        path.Add(new Vector3Int(currentX, currentY, 0));

        while (currentX < width - 2)
        {
            currentX++;

            path.Add(new Vector3Int(currentX, currentY, 0));

            if (currentX - lastTurnX >= 2)
            {
                int direction = Random.Range(-1, 2);

                int nextY = Mathf.Clamp(
                    currentY + direction,
                    0,
                    height - 1
                );

                if (nextY != currentY)
                {
                    currentY = nextY;
                    lastTurnX = currentX;

                    path.Add(new Vector3Int(currentX, currentY, 0));
                }
            }
        }

        // 도착 지점
        path.Add(new Vector3Int(width - 1, currentY, 0));

        return path;
    }

    // 빨간 화살표로 미리보기 표시
    void ShowPreview(List<Vector3Int> path)
    {
        ClearPreview();

        if (previewArrowPrefab == null || previewLine == null)
        {
            Debug.LogError("Preview Arrow 또는 Preview Line이 연결되지 않았습니다.");
            return;
        }

        if (path == null || path.Count < 2)
            return;

        // 경로의 각 타일 중심 좌표를 가져옵니다.
        Vector3[] positions = new Vector3[path.Count];

        for (int i = 0; i < path.Count; i++)
        {
            positions[i] = tilemap.GetCellCenterWorld(path[i]);
        }

        // 타일 크기에 맞춰 선의 굵기를 설정합니다.
        float cellWidth = tilemap.cellSize.x *
                          Mathf.Abs(tilemap.transform.lossyScale.x);

        float cellHeight = tilemap.cellSize.y *
                           Mathf.Abs(tilemap.transform.lossyScale.y);

        float lineWidth = Mathf.Min(cellWidth, cellHeight) * 0.12f;

        // 하나의 선으로 전체 경로 표시
        previewLine.useWorldSpace = true;
        previewLine.positionCount = positions.Length;
        previewLine.SetPositions(positions);

        previewLine.startWidth = lineWidth;
        previewLine.endWidth = lineWidth;

        previewLine.startColor = Color.red;
        previewLine.endColor = Color.red;

        previewLine.enabled = true;

        // 마지막 구간의 방향 계산
        Vector3 direction =
            (positions[positions.Length - 1] -
             positions[positions.Length - 2]).normalized;

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        // 마지막 지점에만 화살표 하나 생성
        previewArrow = Instantiate(
            previewArrowPrefab,
            positions[positions.Length - 1],
            Quaternion.Euler(0f, 0f, angle)
        );

        // 화살표 크기를 타일 크기에 맞춰 자동 조절
        SpriteRenderer arrowRenderer =
            previewArrow.GetComponentInChildren<SpriteRenderer>();

        if (arrowRenderer != null && arrowRenderer.sprite != null)
        {
            float targetWidth = cellWidth * 0.85f;

            float spriteWidth = arrowRenderer.sprite.bounds.size.x;

            float scale = targetWidth / spriteWidth;

            previewArrow.transform.localScale =
                Vector3.one * scale;
        }
    }

    // 미리보기 화살표 모두 제거
    void ClearPreview()
    {
        // 빨간색 선 제거
        if (previewLine != null)
        {
            previewLine.positionCount = 0;
            previewLine.enabled = false;
        }

        // 마지막 화살표 제거
        if (previewArrow != null)
        {
            Destroy(previewArrow);
            previewArrow = null;
        }
    }

    // 실제 타일맵에 경로 적용
    IEnumerator ApplyPathRoutine(List<Vector3Int> path)
    {
        isGenerating = true;
        isGenerated = false;

        tilemap.ClearAllTiles();

        List<Vector3> newEnemyPath = new List<Vector3>();

        for (int i = 0; i < path.Count; i++)
        {
            TileBase tile = (i == path.Count - 1) ? endTile : roadTile;

            tilemap.SetTile(path[i], tile);

            newEnemyPath.Add(
                tilemap.GetCellCenterWorld(path[i])
            );
        }

        tilemap.RefreshAllTiles();

        // 적들이 새 경로로 이동할 수 있도록 경로 교체
        enemyPath = newEnemyPath;

        // 기존 적들이 isGenerating 상태를 확인할 수 있도록 잠깐 유지
        yield return new WaitForSeconds(0.1f);

        isGenerated = true;
        isGenerating = false;
    }

    // 게임 시작 시 첫 맵을 즉시 적용
    void ApplyPath(List<Vector3Int> path)
    {
        tilemap.ClearAllTiles();

        enemyPath.Clear();

        for (int i = 0; i < path.Count; i++)
        {
            TileBase tile = (i == path.Count - 1) ? endTile : roadTile;

            tilemap.SetTile(path[i], tile);

            enemyPath.Add(
                tilemap.GetCellCenterWorld(path[i])
            );
        }

        tilemap.RefreshAllTiles();

        isGenerated = true;
        isGenerating = false;
    }
}
