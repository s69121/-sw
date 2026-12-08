using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class TowerQuickCraftHUD : MonoBehaviour
{
    private readonly List<ItemData> blueprints = new List<ItemData>();
    private readonly Image[] icons = new Image[3];
    private InventoryManager inventory;
    private GameObject inventoryPanel;
    private MapUIManager map;
    private WaveSystem waves;
    private RectTransform hud;
    private TextMeshProUGUI selectedName;
    private TextMeshProUGUI message;
    private int selection;
    private float messageUntil;
    private Image glow;

    // 화면에 보이는 동안의 빠른 제작 칸 (TIP·자막이 겹치지 않게 피할 때 사용, 안 보이면 null)
    public static RectTransform VisibleRect { get; private set; }

    public void Initialize(GameObject panel)
    {
        inventory = InventoryManager.Instance;
        inventoryPanel = panel;
        map = FindFirstObjectByType<MapUIManager>();
        waves = FindFirstObjectByType<WaveSystem>();
        BuildHUD();
        inventory.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= Refresh;
        if (VisibleRect == hud) VisibleRect = null;
    }

    private void Update()
    {
        bool visible = blueprints.Count > 0 && !inventoryPanel.activeInHierarchy &&
            (map == null || map.mapPanel == null || !map.mapPanel.activeInHierarchy) &&
            !PauseManager.IsPaused && Time.timeScale > 0f &&
            !BossEntranceSequence.IsPlaying &&
            (waves == null || (!waves.IsCleared && !waves.IsGameOver));
        hud.gameObject.SetActive(visible);
        VisibleRect = visible ? hud : null;
        Keyboard keyboard = Keyboard.current;
        if (!visible || keyboard == null)
            return;

        message.enabled = Time.unscaledTime < messageUntil;
        UpdateQuestGlow();
        if (keyboard.zKey.wasPressedThisFrame)
            MoveSelection(-1);
        else if (keyboard.xKey.wasPressedThisFrame)
            MoveSelection(1);

        if (keyboard.rKey.wasPressedThisFrame)
            Craft();
    }

    // '빠른 설치' 퀘스트 중에는 빠른 제작 칸이 깜빡이며 빛남 (어디를 봐야 하는지 알려 줌)
    private void UpdateQuestGlow()
    {
        if (glow == null) return;
        bool highlight = QuestManager.Instance != null &&
            QuestManager.Instance.CurrentQuest?.type == QuestType.QuickPlaceTower;
        if (!highlight)
        {
            if (glow.enabled) { glow.enabled = false; hud.localScale = Vector3.one; }
            return;
        }
        float wave = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.5f));
        glow.enabled = true;
        glow.color = new Color(1f, 0.62f, 0.2f, 0.25f + 0.45f * wave);
        float scale = 1f + 0.04f * wave;
        hud.localScale = new Vector3(scale, scale, 1f);
    }

    private void Refresh()
    {
        ItemData previous = blueprints.Count > 0 ? blueprints[selection] : null;
        blueprints.Clear();
        foreach (InventorySlot slot in inventory.slots)
        {
            if (slot.item != null && slot.item.itemType == ItemType.Tower &&
                slot.count > 0 && !blueprints.Contains(slot.item))
                blueprints.Add(slot.item);
        }

        selection = Mathf.Max(0, blueprints.IndexOf(previous));
        RenderSlots();
    }

    private int Neighbor(int offset)
    {
        int count = blueprints.Count;
        if (count == 0)
            return -1;
        int index = selection + offset;
        return count >= 3 ? (index + count) % count : index;
    }

    private void MoveSelection(int offset)
    {
        int next = Neighbor(offset);
        if (next < 0 || next >= blueprints.Count)
            return;
        selection = next;
        RenderSlots();
    }

    private void RenderSlots()
    {
        for (int i = 0; i < icons.Length; i++)
        {
            int index = Neighbor(i - 1);
            Image icon = icons[i];
            icon.sprite = index >= 0 && index < blueprints.Count ? blueprints[index].icon : null;
            icon.enabled = icon.sprite != null;
        }
        selectedName.text = blueprints.Count > 0 ? blueprints[selection].itemName : string.Empty;
    }

    private void Craft()
    {
        if (TowerPreview.IsCrafting)
        {
            ShowMessage("타워를 배치하거나 우클릭으로 취소하세요");
            return;
        }

        ItemData blueprint = blueprints[selection];
        if (blueprint.previewPrefab == null)
            return;

        if (!TowerPreview.TryBeginCraft(blueprint, inventory, Vector3.zero, true))
        {
            ShowMessage("재료가 부족합니다");
            return;
        }

        messageUntil = 0f;
        message.enabled = false;
    }

    private void ShowMessage(string text)
    {
        message.text = text;
        messageUntil = Time.unscaledTime + 1.8f;
        message.enabled = true;
    }

    private void BuildHUD()
    {
        var canvasObject = new GameObject("Tower Quick Craft Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 1f;

        hud = CreateRect("Tower Quick Craft", canvas.transform, Vector2.zero, new Vector2(246f, 118f));
        hud.anchorMin = hud.anchorMax = new Vector2(1f, 0f);
        hud.pivot = new Vector2(1f, 0f);
        hud.anchoredPosition = new Vector2(-20f, 20f);

        // 퀘스트 강조용 빛 (카드 뒤에 깔림, 평소에는 꺼져 있음)
        RectTransform glowRect = CreateRect("Quest Glow", hud, new Vector2(0f, 2f), new Vector2(262f, 128f));
        glow = glowRect.gameObject.AddComponent<Image>();
        glow.raycastTarget = false;
        glow.enabled = false;
        var glowEdge = glowRect.gameObject.AddComponent<Outline>();
        glowEdge.effectColor = new Color(1f, 0.85f, 0.4f, 0.9f);
        glowEdge.effectDistance = new Vector2(3f, -3f);

        string[] keys = { "Z", "R", "X" };
        for (int i = 0; i < icons.Length; i++)
        {
            bool selected = i == 1;
            float x = (i - 1) * 78f;
            RectTransform card = CreateRect(keys[i] + " Blueprint", hud,
                new Vector2(x, 0f), new Vector2(72f, 72f));
            Image background = card.gameObject.AddComponent<Image>();
            background.raycastTarget = false;
            background.color = selected ? ScreenKit.Hex(0x422416, 0.96f)
                : ScreenKit.Hex(0x1b100c, 0.82f);
            if (selected)
            {
                var outline = card.gameObject.AddComponent<Outline>();
                outline.effectColor = ScreenKit.Hex(0xff9b45);
            }

            RectTransform iconRect = CreateRect("Icon", card, Vector2.zero, new Vector2(52f, 52f));
            Image icon = icons[i] = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = new Color(1f, 1f, 1f, selected ? 1f : 0.4f);
            CreateLabel(keys[i], hud, new Vector2(x, -48f), new Vector2(72f, 20f), 16f, Color.white);
        }

        selectedName = CreateLabel(string.Empty, hud, new Vector2(0f, 49f),
            new Vector2(246f, 24f), 17f, Color.white);
        message = CreateLabel(string.Empty, hud, new Vector2(-15f, 78f),
            new Vector2(276f, 28f), 19f, new Color(1f, 0.74f, 0.42f));
        message.enabled = false;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static TextMeshProUGUI CreateLabel(string text, Transform parent, Vector2 position,
        Vector2 size, float fontSize, Color color)
    {
        var label = CreateRect("Label", parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        KoreanUIFont.Apply(label);
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(1f, -1f);
        return label;
    }
}
