using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TowerPreview : MonoBehaviour
{
    private static TowerPreview activePreview;
    private static bool startingCraft;

    internal static bool IsCrafting => startingCraft || activePreview != null;

    public GameObject towerPrefab;
    public Color validColor = new Color(1f, 1f, 1f, 0.7f);
    public Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.7f);

    private bool canInstall = false;
    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private InventoryManager craftingInventory;
    private Dictionary<ItemData, int> paidMaterials;
    private bool completed;
    private bool fromQuickCraft;   // 빠른 제작(Z/X/R)으로 시작했는지 (퀘스트 집계용)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCraftState()
    {
        activePreview = null;
        startingCraft = false;
    }

    public static bool TryBeginCraft(ItemData blueprint, InventoryManager inventory, Vector3 position, bool quickCraft = false)
    {
        if (IsCrafting || inventory == null || blueprint == null || blueprint.previewPrefab == null ||
            !blueprint.previewPrefab.TryGetComponent<TowerPreview>(out var prefab))
            return false;

        // 재료 변경 알림에서 제작이 다시 호출되어도 미리보기를 중복 생성하지 않음.
        startingCraft = true;
        try
        {
            if (!inventory.TryConsumeMaterials(blueprint.requiredMaterials, out var costs))
                return false;

            activePreview = Instantiate(prefab, position, Quaternion.identity);
            activePreview.craftingInventory = inventory;
            activePreview.paidMaterials = costs;
            activePreview.fromQuickCraft = quickCraft;
            return true;
        }
        finally
        {
            startingCraft = false;
        }
    }

    void Start()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) originalColors[i] = renderers[i].color;
        StartCoroutine(EnableInstall());
    }

    System.Collections.IEnumerator EnableInstall()
    {
        yield return null;
        canInstall = true;
    }

    void Update()
    {
        Mouse mouse = Mouse.current;
        if (completed || PauseManager.IsPaused || mouse == null) return;

        if (mouse.rightButton.wasPressedThisFrame)
        {
            CancelCraft();
            return;
        }

        Camera camera = Camera.main;
        if (camera == null) return;
        Vector3 mousePos = camera.ScreenToWorldPoint(mouse.position.ReadValue());
        mousePos.z = 0;

        transform.position = mousePos;

        // 설치할 수 없는 위치는 빨갛게 표시
        bool valid = TowerPlacementRules.CanPlace(mousePos, out string reason);
        Tint(valid ? validColor : invalidColor);

        if (canInstall && mouse.leftButton.wasPressedThisFrame && !TowerStat.PointerOverDeleteButton &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            if (!valid)
            {
                Debug.Log("[TowerPreview] " + reason);
                return;
            }
            Instantiate(towerPrefab, transform.position, Quaternion.identity);
            completed = true;
            QuestManager.Instance?.RecordTowerPlacement(towerPrefab, fromQuickCraft);
            Destroy(gameObject);
        }
    }

    private void CancelCraft()
    {
        completed = true;
        if (craftingInventory != null)
            craftingInventory.RefundMaterials(paidMaterials);
        Destroy(gameObject);
    }

    private void Tint(Color c)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = originalColors[i] * c;
    }
}
