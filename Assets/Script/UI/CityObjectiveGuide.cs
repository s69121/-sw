using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CityObjectiveGuide : MonoBehaviour
{
    private enum Step { Materials, Craft, Police, Factory, Lab, Complete }

    private const int Required = 2;
    private const string Iron = "철광석";
    private const string Rusty = "녹슨 부품";
    private const string Gear = "톱니";
    private static readonly Color Accent = new Color(0.3f, 0.9f, 1f);

    private Step step;
    private CityAccessProgression access;
    private InventoryManager inventory;
    private TMP_Text title, detail;
    private RectTransform arrow;
    private Transform player;

    public void Initialize(RectTransform minimap, CityAccessProgression progression)
    {
        access = progression;
        var panel = new GameObject("Objective guide", typeof(Image)).GetComponent<Image>();
        RectTransform rect = panel.rectTransform;
        rect.SetParent(minimap, false);
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(0f, 108f);
        rect.anchoredPosition = new Vector2(0f, -8f);
        panel.color = new Color(0.02f, 0.06f, 0.14f, 0.92f);
        panel.raycastTarget = false;

        title = CreateLabel("Objective", rect, 19f, Accent, new Vector2(10f, 73f), new Vector2(-10f, -7f));
        detail = CreateLabel("Instructions", rect, 16f, Color.white, new Vector2(10f, 6f), new Vector2(-10f, -35f));
        var pointer = CreateLabel("Objective arrow", transform, 34f, new Color(1f, 0.85f, 0.25f),
            Vector2.zero, Vector2.zero);
        pointer.text = "▲";
        pointer.alignment = TextAlignmentOptions.Center;
        pointer.outlineColor = new Color32(5, 15, 36, 255);
        pointer.outlineWidth = 0.25f;
        arrow = pointer.rectTransform;
        arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
        arrow.sizeDelta = new Vector2(46f, 46f);
        arrow.gameObject.SetActive(false);

        TowerCraftUI.TowerCrafted += OnTowerCrafted;
        Refresh(null);
    }

    public void Refresh(Transform playerTarget)
    {
        player = playerTarget;
        if (step == Step.Materials && inventory != InventoryManager.Instance)
        {
            StopWatchingInventory();
            inventory = InventoryManager.Instance;
            if (inventory != null) inventory.OnInventoryChanged += UpdateMaterials;
            UpdateMaterials();
        }
        if (step == Step.Police && access.KeyCollected) step = Step.Factory;
        if (step == Step.Factory && access.FactoryUnlocked && access.GeneratorPowered) step = Step.Lab;
        if (step == Step.Lab && access.LabUnlocked) step = Step.Complete;

        switch (step)
        {
            case Step.Materials:
                title.text = "1/5  재료 수집";
                if (inventory == null) detail.text = "철광석 0/2 · 녹슨 부품 0/2\n톱니 0/2";
                break;
            case Step.Craft:
                title.text = "2/5  타워 제작";
                detail.text = "[E] 인벤토리에서 청사진을 선택해 타워 하나를 제작하세요.";
                break;
            case Step.Police:
                title.text = "3/5  경찰서";
                detail.text = "경찰서에서 [F]를 눌러 공장 열쇠를 주우세요.";
                break;
            case Step.Factory:
                title.text = "4/5  공장";
                detail.text = access.FactoryUnlocked
                    ? "발전기를 [F]로 가동해 연구소 키카드를 얻으세요."
                    : "공장 출입문에서 [F]를 눌러 문을 여세요.";
                break;
            case Step.Lab:
                title.text = "5/5  연구소";
                detail.text = "연구소 출입문에서 [F]를 눌러 문을 여세요.";
                break;
            case Step.Complete:
                title.text = "가이드 완료";
                detail.text = "모든 목표를 달성했습니다.";
                break;
        }
    }

    private void UpdateMaterials()
    {
        if (inventory == null || step != Step.Materials) return;
        int iron = 0, rusty = 0, gear = 0;
        foreach (InventorySlot slot in inventory.slots)
        {
            if (slot.item == null || slot.item.itemType != ItemType.Material) continue;
            switch (slot.item.itemName)
            {
                case Iron: iron += slot.count; break;
                case Rusty: rusty += slot.count; break;
                case Gear: gear += slot.count; break;
            }
        }

        detail.text = $"철광석 {Mathf.Min(iron, Required)}/{Required} · 녹슨 부품 {Mathf.Min(rusty, Required)}/{Required}\n톱니 {Mathf.Min(gear, Required)}/{Required}";
        if (iron < Required || rusty < Required || gear < Required) return;
        step = Step.Craft;
        StopWatchingInventory();
    }

    private void OnTowerCrafted()
    {
        if (step == Step.Craft) step = Step.Police;
    }

    private void LateUpdate()
    {
        if (arrow == null) return;
        Camera camera = Camera.main;
        if (step < Step.Police || step > Step.Lab || player == null || camera == null ||
            PauseManager.IsPaused || !access.TryGetGuideTarget(player.position, out Vector2 target))
        {
            arrow.gameObject.SetActive(false);
            return;
        }

        Vector2 screen = camera.WorldToScreenPoint(target);
        Rect bounds = camera.pixelRect;
        const float inset = 42f;
        Vector2 half = Vector2.Max(Vector2.one, bounds.size * 0.5f - Vector2.one * inset);
        Vector2 fromCenter = screen - bounds.center;
        float limit = Mathf.Max(Mathf.Abs(fromCenter.x) / half.x, Mathf.Abs(fromCenter.y) / half.y);
        Vector2 arrowScreen = limit > 1f
            ? bounds.center + fromCenter / limit
            : screen + Vector2.up * 27f;
        Vector2 direction = screen - arrowScreen;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, arrowScreen, null, out Vector2 local))
        {
            arrow.gameObject.SetActive(false);
            return;
        }

        arrow.anchoredPosition = local;
        arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        arrow.gameObject.SetActive(true);
    }

    private static TMP_Text CreateLabel(string name, Transform parent, float size, Color color, Vector2 min, Vector2 max)
    {
        var label = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var rect = label.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
        label.font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");
        if (label.font == null) KoreanUIFont.Apply(label);
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        return label;
    }

    private void StopWatchingInventory()
    {
        if (inventory != null) inventory.OnInventoryChanged -= UpdateMaterials;
        inventory = null;
    }

    private void OnDestroy()
    {
        StopWatchingInventory();
        TowerCraftUI.TowerCrafted -= OnTowerCrafted;
    }
}
