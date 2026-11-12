using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 인벤토리의 타워 아이템을 맵에 배치
//   인벤토리에서 타워 클릭 → 창이 닫히고 반투명 미리보기가 마우스를 따라다님
//   왼쪽 클릭: 그 자리에 배치 (인벤토리에서 1개 차감)   오른쪽 클릭 / Esc: 취소
public class TowerPlacer : MonoBehaviour
{
    public static TowerPlacer Instance { get; private set; }

    [Header("설치 범위 (플레이어 주변)")]
    [Tooltip("비워두면 Tag가 'Player'인 오브젝트 → PlayerMovement가 붙은 오브젝트 순으로 찾음. 없으면 화면 중앙 기준")]
    public Transform player;
    [Tooltip("플레이어로부터 이 거리 안에만 설치 가능")]
    public float placeRadius = 4f;
    public bool showRangeCircle = true;
    public Color rangeColor = new Color(0.4f, 1f, 0.4f, 0.8f);
    public float rangeLineWidth = 0.05f;

    [Header("배치 설정")]
    [Tooltip("다른 타워와 이 거리보다 가까우면 배치 불가")]
    public float minSpacing = 0.8f;
    public int sortingOrder = 10;
    public Color validColor = new Color(1f, 1f, 1f, 0.6f);
    public Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

    private Slot sourceSlot;
    private Recipe recipe;
    private GameObject ghost;
    private SpriteRenderer ghostRenderer;
    private int startFrame;
    private readonly List<Transform> placedTowers = new List<Transform>();
    private LineRenderer rangeCircle;
    private bool warnedNoPlayer;
    private const int CircleSegments = 64;

    public bool IsPlacing => recipe != null;

    public static TowerPlacer Get()
    {
        if (Instance == null) Instance = FindAnyObjectByType<TowerPlacer>();
        if (Instance == null) Instance = new GameObject("TowerPlacer").AddComponent<TowerPlacer>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // 배치 시작 (Slot 클릭 시 호출)
    public void Begin(Slot slot, Recipe towerRecipe)
    {
        Cancel();
        if (slot == null || towerRecipe == null) return;

        sourceSlot = slot;
        recipe = towerRecipe;
        startFrame = Time.frameCount;

        if (RecipeBook.Instance != null) RecipeBook.Instance.Close();

        ghost = new GameObject("TowerGhost_" + recipe.resultName);
        ghostRenderer = ghost.AddComponent<SpriteRenderer>();
        ghostRenderer.sprite = GetPreviewSprite(recipe);
        ghostRenderer.sortingOrder = sortingOrder + 1;
        if (recipe.towerPrefab != null) ghost.transform.localScale = recipe.towerPrefab.transform.localScale;

        FindPlayer();
        if (showRangeCircle) ShowRangeCircle(true);

        Debug.Log($"[TowerPlacer] [{recipe.resultName}] 배치 모드: 왼쪽 클릭 = 배치, 오른쪽 클릭/Esc = 취소");
    }

    public void Cancel()
    {
        if (ghost != null) Destroy(ghost);
        ghost = null;
        ghostRenderer = null;
        recipe = null;
        sourceSlot = null;
        ShowRangeCircle(false);
    }

    // ===== 설치 범위 =====
    private void FindPlayer()
    {
        if (player != null) return;
        GameObject tagged = GameObject.FindWithTag("Player");
        if (tagged != null) { player = tagged.transform; return; }
        PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
        if (pm != null) { player = pm.transform; return; }

        if (!warnedNoPlayer)
        {
            warnedNoPlayer = true;
            Debug.LogWarning("[TowerPlacer] 플레이어를 찾지 못해 화면 중앙을 기준으로 설치 범위를 정합니다. 플레이어 오브젝트의 Tag를 'Player'로 설정하세요.");
        }
    }

    // 설치 범위의 중심 (플레이어 위치, 없으면 카메라 중앙)
    private Vector3 GetRangeCenter()
    {
        Vector3 c;
        if (player != null) c = player.position;
        else if (Camera.main != null) c = Camera.main.transform.position;
        else c = Vector3.zero;
        c.z = 0f;
        return c;
    }

    public bool IsInRange(Vector3 pos)
    {
        return Vector2.Distance(GetRangeCenter(), pos) <= placeRadius;
    }

    private void ShowRangeCircle(bool show)
    {
        if (!show)
        {
            if (rangeCircle != null) rangeCircle.gameObject.SetActive(false);
            return;
        }

        if (rangeCircle == null)
        {
            GameObject obj = new GameObject("TowerRangeCircle");
            obj.transform.SetParent(transform, false);
            rangeCircle = obj.AddComponent<LineRenderer>();
            rangeCircle.useWorldSpace = false;
            rangeCircle.loop = true;
            rangeCircle.positionCount = CircleSegments;
            rangeCircle.sortingOrder = sortingOrder + 2;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) rangeCircle.material = new Material(shader);
        }

        rangeCircle.startWidth = rangeCircle.endWidth = rangeLineWidth;
        rangeCircle.startColor = rangeCircle.endColor = rangeColor;
        for (int i = 0; i < CircleSegments; i++)
        {
            float a = i * Mathf.PI * 2f / CircleSegments;
            rangeCircle.SetPosition(i, new Vector3(Mathf.Cos(a) * placeRadius, Mathf.Sin(a) * placeRadius, 0f));
        }
        rangeCircle.transform.position = GetRangeCenter();
        rangeCircle.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!IsPlacing || PauseManager.IsPaused) return;

        // 아이템이 다른 이유로 사라졌으면 취소
        if (sourceSlot == null || sourceSlot.itemName != recipe.resultName || sourceSlot.itemCount <= 0)
        {
            Cancel();
            return;
        }

        Mouse mouse = Mouse.current;
        Keyboard kb = Keyboard.current;
        Camera cam = Camera.main;
        if (mouse == null || cam == null) return;

        Vector3 world = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        world.z = 0f;
        ghost.transform.position = world;
        if (rangeCircle != null && rangeCircle.gameObject.activeSelf) rangeCircle.transform.position = GetRangeCenter();

        bool inRange = IsInRange(world);
        bool canPlace = inRange && CanPlaceAt(world);
        ghostRenderer.color = canPlace ? validColor : invalidColor;

        if (mouse.rightButton.wasPressedThisFrame || (kb != null && kb.escapeKey.wasPressedThisFrame))
        {
            Cancel();
            return;
        }

        if (Time.frameCount == startFrame || !mouse.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return; // UI 위 클릭 무시

        if (!canPlace)
        {
            Debug.Log(inRange
                ? "[TowerPlacer] 다른 타워와 너무 가까워서 배치할 수 없습니다."
                : "[TowerPlacer] 설치 범위 밖입니다. 플레이어 가까이에 설치하세요.");
            return;
        }

        Place(world);
    }

    private bool CanPlaceAt(Vector3 pos)
    {
        if (CityMap.Instance != null && !CityMap.Instance.Contains(pos)) return false; // 맵 밖 설치 불가
        if (!TowerPlacementRules.CanPlace(pos, out _, 0f)) return false;              // 벽 / 장애물 위 설치 불가

        placedTowers.RemoveAll(t => t == null);
        foreach (Transform t in placedTowers)
        {
            if (Vector2.Distance(t.position, pos) < minSpacing) return false;
        }
        return true;
    }

    private void Place(Vector3 pos)
    {
        GameObject tower;
        if (recipe.towerPrefab != null)
        {
            tower = Instantiate(recipe.towerPrefab, pos, Quaternion.identity);
        }
        else
        {
            // 프리팹이 연결되지 않았으면 아이콘으로 임시 타워 생성
            Debug.LogWarning($"[TowerPlacer] [{recipe.resultName}] 레시피에 towerPrefab이 없어 아이콘으로 대신 배치합니다. SlotManager > Crafting > recipes에서 연결하세요.");
            tower = new GameObject(recipe.resultName);
            tower.transform.position = pos;
            SpriteRenderer sr = tower.AddComponent<SpriteRenderer>();
            sr.sprite = recipe.resultSprite;
            sr.sortingOrder = sortingOrder;
        }
        tower.name = recipe.resultName;
        placedTowers.Add(tower.transform);

        string placedName = recipe.resultName;
        Slot slot = sourceSlot;
        Cancel();
        slot.UseItem(1);

        Debug.Log($"[TowerPlacer] [{placedName}] 배치 완료!");
    }

    private static Sprite GetPreviewSprite(Recipe r)
    {
        if (r.towerPrefab != null)
        {
            SpriteRenderer sr = r.towerPrefab.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        return r.resultSprite;
    }
}
