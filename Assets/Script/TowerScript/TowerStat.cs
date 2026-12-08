using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TowerStat : MonoBehaviour
{
    public float Range = 2f;
    public int Damage = 10;
    public float Interval = 1f;

    public float DamagePlus = 1f;
    public float RangePlus = 1f;
    public float SpeedPlus = 1f;

    private static TowerStat selected;
    private Action<bool> setRangeVisible;
    private Canvas selectionCanvas;
    private RectTransform deleteButton;
    private Collider2D bodyCollider;

    internal static bool PointerOverDeleteButton
    {
        get
        {
            var mouse = Mouse.current;
            return selected != null && mouse != null && selected.deleteButton != null &&
                selected.deleteButton.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(selected.deleteButton, mouse.position.ReadValue());
        }
    }

    internal void ToggleSelection(Action<bool> showRange)
    {
        if (PauseManager.IsPaused || BossEntranceSequence.IsPlaying || PointerOverDeleteButton || InventoryOpen()) return;
        if (selected == this)
        {
            ClearSelection();
            return;
        }

        if (selected != null) selected.ClearSelection();
        selected = this;
        setRangeVisible = showRange;
        setRangeVisible(true);
        bodyCollider = GetComponent<Collider2D>();
        CreateDeleteButton();
        PositionDeleteButton();
    }

    private void CreateDeleteButton()
    {
        selectionCanvas = ScreenKit.CreateCanvas("Tower Selection Canvas", 10);
        var background = ScreenKit.Box("Delete Tower", selectionCanvas.transform, new Color32(153, 47, 45, 255));
        background.raycastTarget = true;
        deleteButton = ScreenKit.Place(background.rectTransform, Vector2.one * 0.5f,
            new Vector2(104f, 36f), Vector2.zero, new Vector2(0.5f, 0f));
        var button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(DeleteTower);
        ScreenKit.Stretch(ScreenKit.Text("Label", deleteButton, "타워 삭제", 16f, Color.white).rectTransform);
    }

    private void LateUpdate()
    {
        if (selected != this) return;
        // E 제작대(인벤토리)를 열면 선택을 풀어 삭제 버튼이 제작대 위에 뜨지 않게
        if (InventoryOpen()) { ClearSelection(); return; }
        PositionDeleteButton();
    }

    private static InventoryUI inventoryUI;
    private static bool InventoryOpen()
    {
        if (inventoryUI == null) inventoryUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        return inventoryUI != null && inventoryUI.IsInventoryOpen;
    }

    private void PositionDeleteButton()
    {
        Camera camera = Camera.main;
        Vector3 anchor = transform.position;
        anchor.y = bodyCollider != null ? bodyCollider.bounds.max.y : anchor.y + 0.6f;
        Vector3 viewport = camera != null ? camera.WorldToViewportPoint(anchor) : Vector3.zero;
        bool visible = !PauseManager.IsPaused && !BossEntranceSequence.IsPlaying &&
            viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
        deleteButton.gameObject.SetActive(visible);
        if (!visible) return;

        var canvasRect = (RectTransform)selectionCanvas.transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
            camera.WorldToScreenPoint(anchor), null, out Vector2 position);
        Rect bounds = canvasRect.rect;
        float halfWidth = deleteButton.rect.width * 0.5f;
        deleteButton.anchoredPosition = new Vector2(
            Mathf.Clamp(position.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth),
            Mathf.Clamp(position.y + 6f, bounds.yMin, bounds.yMax - deleteButton.rect.height));
    }

    private void DeleteTower()
    {
        if (selected != this || PauseManager.IsPaused || BossEntranceSequence.IsPlaying) return;
        TowerHealth health = GetComponentInParent<TowerHealth>();
        ClearSelection();
        Destroy(health != null ? health.gameObject : gameObject);
    }

    private void OnDisable()
    {
        if (selected == this) ClearSelection();
    }

    private void ClearSelection()
    {
        selected = null;
        setRangeVisible?.Invoke(false);
        setRangeVisible = null;
        if (selectionCanvas != null)
        {
            selectionCanvas.gameObject.SetActive(false);
            Destroy(selectionCanvas.gameObject);
        }
        selectionCanvas = null;
        deleteButton = null;
    }
}
