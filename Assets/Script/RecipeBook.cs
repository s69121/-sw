using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 레시피 북 + 인벤토리 (마인크래프트 스타일 창)
// E 키(또는 recipebutton)를 누르면 화면 가운데에 [레시피 북 | 인벤토리] 창이 붙어서 열리고, 다시 누르면 닫힘.
// 씬의 인벤토리(Scroll View)를 실행 시 이 창의 오른쪽 칸으로 옮겨서 표시함.
// 레시피 목록은 SlotManager의 Crafting.recipes에서 가져옴 (인스펙터에서 수정).
// 항목을 클릭하면 인벤토리의 재료를 소모해서 바로 제작함.
public class RecipeBook : MonoBehaviour
{
    public static RecipeBook Instance { get; private set; }

    [Header("연결 (비워두면 자동으로 찾음)")]
    public Crafting crafting;

    [Header("열기/닫기 키")]
    public Key toggleKey = Key.E;

    [Header("인벤토리 창 (비워두면 'Scroll View' 오브젝트를 찾음)")]
    public RectTransform inventoryPanel;
    public string inventoryPanelName = "Scroll View";
    [Tooltip("인벤토리(Scroll View)를 창 안에서 몇 배로 키울지")]
    public float inventoryScale = 2.4f;

    [Header("타워 인벤토리 (인벤토리 바로 아래 한 줄, Slot1을 복제해서 만듦)")]
    public int towerSlotCount = 5;
    private const float TowerGap = 14f;
    private RectTransform towerRow;

    [Header("폰트 (비워두면 OS의 '맑은 고딕'을 사용)")]
    public Font font;

    [Header("레시피 북 열기/닫기 버튼 (직접 만든 UI 버튼. 비워두면 이름으로 찾음)")]
    public Button toggleButton;
    public string toggleButtonName = "recipebutton";

    [Header("창 크기 (1920x1080 기준)")]
    public float bookWidth = 460f;
    public float contentHeight = 560f;

    // 레이아웃 값
    private const float Pad = 18f;
    private const float Gap = 18f;
    private const float LabelHeight = 44f;

    // 마인크래프트 느낌 색상
    private static readonly Color WindowColor = new Color32(198, 198, 198, 255);
    private static readonly Color BorderColor = new Color32(30, 30, 30, 255);
    private static readonly Color InsetColor = new Color32(139, 139, 139, 255);
    private static readonly Color TitleColor = new Color32(63, 63, 63, 255);
    private static readonly Color CanColor = new Color32(120, 168, 96, 255);
    private static readonly Color CannotColor = new Color32(110, 110, 110, 255);

    private RectTransform toggleButtonRect;
    private GameObject panel;          // 전체 창 (레시피 북 + 인벤토리)
    private RectTransform panelRect;
    private CanvasGroup panelGroup;
    private RectTransform inventoryHolder;
    private RectTransform listContent;
    private bool isOpen;
    private bool inventoryAttached;

    private class Entry
    {
        public Recipe recipe;
        public Image background;
        public Text label;
        public bool canFill;
    }
    private readonly List<Entry> entries = new List<Entry>();
    private Recipe[] builtFrom;
    private bool dirty;

    // Crafting.Start와 별개로, 씬이 로드되면 RecipeBook이 없을 때 자동 생성 (예비 경로)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateOnLoad()
    {
        EnsureExists();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        EnsureExists();
    }

    public static void EnsureExists()
    {
        if (Instance != null || FindAnyObjectByType<RecipeBook>() != null) return;

        Crafting c = FindAnyObjectByType<Crafting>();
        if (c == null)
        {
            Debug.Log("[RecipeBook] 씬에 Crafting이 없어 레시피 북을 만들지 않습니다.");
            return;
        }
        if (!c.autoCreateRecipeBook) return;

        GameObject bookObj = new GameObject("RecipeBook");
        bookObj.AddComponent<RecipeBook>().crafting = c;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (crafting == null) crafting = FindAnyObjectByType<Crafting>();
        if (font == null)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "AppleGothic", "Arial" }, 32);
        }
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        try
        {
            BuildUI();
            SetOpen(false);
            AttachInventory(); // 시작하자마자 숨겨진 창 안으로 옮김 (화면에 잠깐 보이지 않도록)
            Debug.Log($"[RecipeBook] 준비 완료. 버튼: {(toggleButton != null ? toggleButton.name : "없음")}, 레시피 수: {(crafting != null && crafting.recipes != null ? crafting.recipes.Length : 0)}");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[RecipeBook] UI 생성 중 오류: " + e);
        }
    }

    private void Start()
    {
        AttachInventory();
    }

    private void OnEnable()
    {
        Slot.Changed += MarkDirty;
        dirty = true;
    }

    private void OnDisable()
    {
        Slot.Changed -= MarkDirty;
        PauseManager.Release(this);
    }

    private void OnDestroy()
    {
        PauseManager.Release(this);
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb[toggleKey].wasPressedThisFrame) Toggle();
    }

    // ===== 열기/닫기 =====
    public bool IsOpen => isOpen;

    public void Toggle()
    {
        if (isOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (panel == null) return;
        if (BossEntranceSequence.IsPlaying) return; // 보스 등장 연출 중에는 열 수 없음
        AttachInventory();
        SetOpen(true);
        Refresh();
    }

    public void Close()
    {
        SetOpen(false);
    }

    // 창은 비활성화하지 않고 CanvasGroup으로만 숨김
    // (인벤토리 Content가 계속 활성 상태라 다른 스크립트가 GameObject.Find로 찾을 수 있음)
    private void SetOpen(bool open)
    {
        isOpen = open;
        // 인벤토리(레시피 북)가 열려 있는 동안 게임 일시정지
        if (open) PauseManager.Request(this);
        else PauseManager.Release(this);
        if (panelGroup == null) return;
        panelGroup.alpha = open ? 1f : 0f;
        panelGroup.interactable = open;
        panelGroup.blocksRaycasts = open;
    }

    // 씬의 인벤토리(Scroll View)를 창 오른쪽 칸으로 옮김
    private void AttachInventory()
    {
        if (inventoryAttached || inventoryHolder == null) return;

        // Crafting에 연결된 Content의 Scroll View를 먼저 사용 (씬에서 비활성이어도 찾을 수 있음)
        if (inventoryPanel == null && crafting != null && crafting.inventoryParent != null)
        {
            ScrollRect sr = crafting.inventoryParent.GetComponentInParent<ScrollRect>(true);
            if (sr != null) inventoryPanel = (RectTransform)sr.transform;
        }
        if (inventoryPanel == null && !string.IsNullOrEmpty(inventoryPanelName))
        {
            foreach (ScrollRect sr in FindObjectsByType<ScrollRect>(FindObjectsInactive.Include))
            {
                if (sr.gameObject.name == inventoryPanelName) { inventoryPanel = (RectTransform)sr.transform; break; }
            }
        }
        if (inventoryPanel == null)
        {
            Debug.LogWarning($"[RecipeBook] 인벤토리 창 '{inventoryPanelName}'을(를) 찾지 못했습니다. RecipeBook의 inventoryPanel에 직접 연결하세요.");
            return;
        }

        // 예전에 숨김용으로 붙였던 CanvasGroup이 있으면 보이게 되돌림
        CanvasGroup oldGroup = inventoryPanel.GetComponent<CanvasGroup>();
        if (oldGroup != null)
        {
            oldGroup.alpha = 1f;
            oldGroup.interactable = true;
            oldGroup.blocksRaycasts = true;
        }

        float scale = Mathf.Max(0.1f, inventoryScale);

        // 인벤토리 격자 설정 (타워 칸도 같은 크기로 만들기 위해)
        GridLayoutGroup srcGrid = crafting != null && crafting.inventoryParent != null
            ? crafting.inventoryParent.GetComponent<GridLayoutGroup>() : null;
        Vector2 cell = srcGrid != null ? srcGrid.cellSize : new Vector2(40f, 40f);
        Vector2 spacing = srcGrid != null ? srcGrid.spacing : new Vector2(7f, 5f);

        // 오른쪽 칸 = 인벤토리(위) + 타워 인벤토리 한 줄(아래)
        float width = inventoryHolder.sizeDelta.x;
        float towerRowHeight = towerSlotCount > 0 ? cell.y * scale : 0f;
        float inventoryHeight = contentHeight - (towerSlotCount > 0 ? towerRowHeight + TowerGap : 0f);
        inventoryHolder.sizeDelta = new Vector2(width, inventoryHeight);

        inventoryPanel.SetParent(inventoryHolder, false);
        inventoryPanel.anchorMin = inventoryPanel.anchorMax = inventoryPanel.pivot = new Vector2(0.5f, 0.5f);
        inventoryPanel.anchoredPosition = Vector2.zero;
        inventoryPanel.localRotation = Quaternion.identity;
        inventoryPanel.localScale = new Vector3(scale, scale, 1f);
        inventoryPanel.sizeDelta = new Vector2(width / scale, inventoryHeight / scale);

        if (towerSlotCount > 0)
            BuildTowerRow(cell, spacing, scale, width, inventoryHolder.anchoredPosition.x,
                          inventoryHolder.anchoredPosition.y - inventoryHeight - TowerGap);

        Image bg = inventoryPanel.GetComponent<Image>();
        if (bg != null) bg.color = InsetColor;

        // 씬에서는 꺼 두고(게임 시작 전 화면에 안 보이게), 숨겨진 창 안으로 옮긴 뒤에 켬
        inventoryPanel.gameObject.SetActive(true);

        inventoryAttached = true;
    }

    // 타워 인벤토리: 인벤토리의 Slot1을 그대로 복제해서 한 줄로 배치 (마인크래프트 핫바처럼)
    private void BuildTowerRow(Vector2 cell, Vector2 spacing, float scale, float width, float x, float y)
    {
        Slot template = null;
        if (crafting != null && crafting.inventoryParent != null)
        {
            Slot[] slots = crafting.inventoryParent.GetComponentsInChildren<Slot>(true);
            if (slots.Length > 0) template = slots[0];
        }
        if (template == null)
        {
            Debug.LogWarning("[RecipeBook] 복제할 인벤토리 슬롯(Slot1)을 찾지 못해 타워 인벤토리를 만들지 못했습니다.");
            return;
        }

        GameObject rowObj = new GameObject("TowerInventory", typeof(RectTransform), typeof(Image), typeof(GridLayoutGroup));
        rowObj.transform.SetParent(panel.transform, false);
        towerRow = (RectTransform)rowObj.transform;
        towerRow.anchorMin = towerRow.anchorMax = towerRow.pivot = new Vector2(0f, 1f);
        towerRow.anchoredPosition = new Vector2(x, y);
        towerRow.localScale = new Vector3(scale, scale, 1f);
        towerRow.sizeDelta = new Vector2(width / scale, cell.y);
        rowObj.GetComponent<Image>().color = InsetColor;

        GridLayoutGroup grid = rowObj.GetComponent<GridLayoutGroup>();
        grid.cellSize = cell;
        grid.spacing = spacing;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        grid.constraintCount = 1;

        for (int i = 0; i < towerSlotCount; i++)
        {
            GameObject clone = Instantiate(template.gameObject, towerRow, false);
            clone.name = $"TowerSlot ({i + 1})";
            clone.SetActive(true);
            clone.GetComponent<Slot>().ClearSlot();
        }

        if (crafting != null) crafting.towerInventoryParent = towerRow;
    }

    // 마우스가 레시피 북 UI(버튼/창) 위에 있는지: 맵/타워 클릭과 겹치지 않게 하기 위함
    public static bool IsPointerOver(Vector2 screenPos)
    {
        if (Instance == null) return false;
        if (Instance.toggleButtonRect != null && Instance.toggleButtonRect.gameObject.activeInHierarchy)
        {
            Canvas c = Instance.toggleButtonRect.GetComponentInParent<Canvas>();
            Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
            if (RectTransformUtility.RectangleContainsScreenPoint(Instance.toggleButtonRect, screenPos, cam)) return true;
        }
        if (Instance.panelRect != null && Instance.isOpen &&
            RectTransformUtility.RectangleContainsScreenPoint(Instance.panelRect, screenPos, null)) return true;
        return false;
    }

    // ===== 실시간 갱신 =====
    // 인벤토리 슬롯(Slot)이 바뀌면 표시해 두었다가,
    // 같은 프레임의 LateUpdate에서 한 번만 갱신 (한 번에 여러 칸이 바뀌어도 1회만 계산)
    private void MarkDirty()
    {
        dirty = true;
    }

    private void LateUpdate()
    {
        if (!dirty) return;
        if (!isOpen) return; // 닫혀 있으면 열 때 갱신
        dirty = false;

        if (RecipesChanged()) Refresh();
        else UpdateEntryStates();
    }

    // 레시피 목록 자체가 바뀌었는지 (인스펙터에서 추가/삭제 등)
    private bool RecipesChanged()
    {
        Recipe[] recipes = crafting != null ? crafting.recipes : null;
        if (recipes != builtFrom) return true;
        int count = 0;
        if (recipes != null) foreach (Recipe r in recipes) if (r != null) count++;
        return count != entries.Count;
    }

    // 항목을 새로 만들지 않고 색상/문구만 바꿈 (클릭 중인 버튼이 파괴되지 않도록)
    private void UpdateEntryStates()
    {
        if (crafting == null) return;
        foreach (Entry e in entries)
        {
            if (e.background == null || e.label == null) continue;
            bool canFill = crafting.CanCraft(e.recipe);
            if (canFill == e.canFill) continue;
            e.canFill = canFill;
            e.background.color = canFill ? CanColor : CannotColor;
            e.label.text = BuildLabel(e.recipe, Crafting.GetRecipeParts(e.recipe), canFill);
        }
    }

    private static string BuildLabel(Recipe recipe, List<string> parts, bool canFill)
    {
        string resultName = string.IsNullOrEmpty(recipe.resultName) ? "(이름 없음)" : recipe.resultName;
        if (recipe.isTower) resultName += " (타워)";
        string partsText = parts.Count > 0 ? string.Join(" + ", parts) : "(재료 없음)";
        string status = canFill ? "" : "  <color=#7a1f1f>재료 부족</color>";
        return $"<b>{resultName}</b>{status}\n<size=19>{partsText}</size>";
    }

    // ===== 목록 전체 다시 만들기 (열 때 / 레시피 목록이 바뀌었을 때) =====
    public void Refresh()
    {
        if (listContent == null) return;
        dirty = false;

        for (int i = listContent.childCount - 1; i >= 0; i--)
        {
            GameObject child = listContent.GetChild(i).gameObject;
            child.SetActive(false); // 파괴는 프레임 끝이라 레이아웃에 남지 않게 바로 숨김
            Destroy(child);
        }
        entries.Clear();
        if (crafting == null) crafting = FindAnyObjectByType<Crafting>();
        builtFrom = crafting != null ? crafting.recipes : null;
        if (crafting == null || crafting.recipes == null || crafting.recipes.Length == 0)
        {
            Text empty = CreateText(listContent, "등록된 레시피가 없습니다.", 24, TextAnchor.MiddleCenter);
            empty.color = TitleColor;
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;
            return;
        }

        foreach (Recipe recipe in crafting.recipes)
        {
            if (recipe == null) continue;
            CreateEntry(recipe);
        }
    }

    private void OnEntryClicked(Recipe recipe)
    {
        if (crafting == null) return;
        crafting.TryCraft(recipe);
        // 갱신은 Slot 변경 이벤트로 자동 처리됨
    }

    // ===== UI 생성 =====
    private void BuildUI()
    {
        // 전용 캔버스 (Screen Space Overlay, 다른 UI보다 위)
        GameObject canvasObj = new GameObject("RecipeBookCanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // 직접 만든 레시피 버튼(Canvas/recipebutton)에 열기/닫기 연결
        ConnectToggleButton();

        float inventoryWidth = contentHeight * 1.1f;
        float windowWidth = Pad + bookWidth + Gap + inventoryWidth + Pad;
        float windowHeight = Pad + LabelHeight + contentHeight + Pad;

        // 전체 창 (화면 가운데, 회색 + 검은 테두리)
        panel = new GameObject("CraftingWindow", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(CanvasGroup));
        panel.transform.SetParent(canvasObj.transform, false);
        panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(windowWidth, windowHeight);
        panel.GetComponent<Image>().color = WindowColor;
        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = BorderColor;
        outline.effectDistance = new Vector2(4f, -4f);
        panelGroup = panel.GetComponent<CanvasGroup>();

        // 칸 제목
        CreateLabel("레시피 북", Pad, bookWidth, windowHeight);
        CreateLabel("인벤토리", Pad + bookWidth + Gap, inventoryWidth, windowHeight);

        // 닫기 버튼
        Button closeButton = CreateButton(panel.transform, "CloseButton", "X", new Color32(160, 60, 60, 255), 26);
        RectTransform closeRect = (RectTransform)closeButton.transform;
        closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-10f, -10f);
        closeRect.sizeDelta = new Vector2(40f, 40f);
        closeButton.onClick.AddListener(Close);

        // 왼쪽: 레시피 목록 (스크롤)
        GameObject scrollObj = new GameObject("RecipeScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObj.transform.SetParent(panel.transform, false);
        RectTransform scrollTf = (RectTransform)scrollObj.transform;
        PlaceInWindow(scrollTf, Pad, bookWidth);
        scrollObj.GetComponent<Image>().color = InsetColor;

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewport.transform.SetParent(scrollObj.transform, false);
        RectTransform viewportRect = (RectTransform)viewport.transform;
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = viewportRect.offsetMax = Vector2.zero;

        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        listContent = (RectTransform)content.transform;
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = scrollObj.GetComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = listContent;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        // 오른쪽: 인벤토리(Scroll View)가 들어갈 자리
        GameObject holder = new GameObject("InventoryHolder", typeof(RectTransform));
        holder.transform.SetParent(panel.transform, false);
        inventoryHolder = (RectTransform)holder.transform;
        PlaceInWindow(inventoryHolder, Pad + bookWidth + Gap, inventoryWidth);
    }

    // 창 안 아래쪽 내용 영역에 배치 (왼쪽 위 기준)
    private void PlaceInWindow(RectTransform rt, float x, float width)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -(Pad + LabelHeight));
        rt.sizeDelta = new Vector2(width, contentHeight);
    }

    private void CreateLabel(string textValue, float x, float width, float windowHeight)
    {
        Text label = CreateText(panel.transform, textValue, 28, TextAnchor.MiddleLeft);
        label.color = TitleColor;
        label.fontStyle = FontStyle.Bold;
        RectTransform rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x + 4f, -Pad);
        rt.sizeDelta = new Vector2(width, LabelHeight);
    }

    private void ConnectToggleButton()
    {
        if (toggleButton == null && !string.IsNullOrEmpty(toggleButtonName))
        {
            // 비활성 오브젝트까지 포함해서 이름으로 찾기
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                if (b.gameObject.name == toggleButtonName)
                {
                    toggleButton = b;
                    break;
                }
            }
        }

        if (toggleButton == null) return; // 버튼이 없어도 E 키로 열 수 있음

        toggleButtonRect = (RectTransform)toggleButton.transform;
        toggleButton.onClick.RemoveListener(Toggle);
        toggleButton.onClick.AddListener(Toggle);
    }

    private void CreateEntry(Recipe recipe)
    {
        List<string> parts = Crafting.GetRecipeParts(recipe);
        bool canFill = crafting.CanCraft(recipe);

        GameObject entry = new GameObject("Recipe_" + recipe.resultName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(Outline));
        entry.transform.SetParent(listContent, false);
        entry.GetComponent<LayoutElement>().preferredHeight = 84f;
        Outline outline = entry.GetComponent<Outline>();
        outline.effectColor = new Color32(55, 55, 55, 255);
        outline.effectDistance = new Vector2(2f, -2f);
        Image bg = entry.GetComponent<Image>();
        bg.color = canFill ? CanColor : CannotColor;
        Button button = entry.GetComponent<Button>();
        button.targetGraphic = bg;
        // 클릭 후 '선택됨' 상태로 색이 남지 않도록
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
        Recipe captured = recipe;
        button.onClick.AddListener(() => OnEntryClicked(captured));

        // 결과 아이콘 (어두운 칸 안에)
        GameObject iconBg = new GameObject("IconSlot", typeof(RectTransform), typeof(Image));
        iconBg.transform.SetParent(entry.transform, false);
        RectTransform iconBgRect = (RectTransform)iconBg.transform;
        iconBgRect.anchorMin = iconBgRect.anchorMax = iconBgRect.pivot = new Vector2(0f, 0.5f);
        iconBgRect.anchoredPosition = new Vector2(10f, 0f);
        iconBgRect.sizeDelta = new Vector2(66f, 66f);
        Image iconBgImg = iconBg.GetComponent<Image>();
        iconBgImg.color = new Color32(85, 85, 85, 255);
        iconBgImg.raycastTarget = false;

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(iconBg.transform, false);
        RectTransform iconRect = (RectTransform)iconObj.transform;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(6f, 6f);
        iconRect.offsetMax = new Vector2(-6f, -6f);
        Image icon = iconObj.GetComponent<Image>();
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        icon.sprite = recipe.resultSprite;
        icon.enabled = recipe.resultSprite != null;

        // 이름 + 재료
        Text label = CreateText(entry.transform, BuildLabel(recipe, parts, canFill), 24, TextAnchor.MiddleLeft);
        label.color = new Color32(30, 30, 30, 255);
        entries.Add(new Entry { recipe = recipe, background = bg, label = label, canFill = canFill });
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(88f, 4f);
        labelRect.offsetMax = new Vector2(-8f, -4f);
    }

    private Button CreateButton(Transform parent, string name, string label, Color color, int fontSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.color = color;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = img;

        Text text = CreateText(obj.transform, label, fontSize, TextAnchor.MiddleCenter);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        return button;
    }

    private Text CreateText(Transform parent, string content, int fontSize, TextAnchor alignment)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.supportRichText = true;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }
}
