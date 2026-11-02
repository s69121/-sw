using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 레시피 북: 버튼을 누르면 Crafting.recipes 목록 창이 열리고/닫힘.
// 항목을 클릭하면 인벤토리의 재료를 차감해서 제작대 슬롯(WorkSlot)에 자동으로 채움.
// 열기/닫기는 씬의 Canvas/recipebutton 버튼으로 함. 레시피 목록 창은 코드로 생성됨.
public class RecipeBook : MonoBehaviour
{
    public static RecipeBook Instance { get; private set; }

    [Header("연결 (비워두면 자동으로 찾음)")]
    public Crafting crafting;

    [Header("폰트 (비워두면 OS의 '맑은 고딕'을 사용)")]
    public Font font;

    [Header("레시피 북 열기/닫기 버튼 (직접 만든 UI 버튼. 비워두면 이름으로 찾음)")]
    public Button toggleButton;
    public string toggleButtonName = "recipebutton";

    [Header("창 크기")]
    public Vector2 panelSize = new Vector2(720f, 820f);

    private RectTransform toggleButtonRect;
    private GameObject panel;
    private RectTransform panelRect;
    private RectTransform listContent;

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

    private static readonly Color CanColor = new Color(0.20f, 0.45f, 0.25f, 0.95f);
    private static readonly Color CannotColor = new Color(0.25f, 0.25f, 0.28f, 0.95f);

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
        if (Instance != null || FindFirstObjectByType<RecipeBook>() != null) return;

        Crafting c = FindFirstObjectByType<Crafting>();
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

        if (crafting == null) crafting = FindFirstObjectByType<Crafting>();
        if (font == null)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "AppleGothic", "Arial" }, 32);
        }
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        try
        {
            BuildUI();
            panel.SetActive(false);
            Debug.Log($"[RecipeBook] 준비 완료. 버튼: {(toggleButton != null ? toggleButton.name : "없음")}, 레시피 수: {(crafting != null && crafting.recipes != null ? crafting.recipes.Length : 0)}");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[RecipeBook] UI 생성 중 오류: " + e);
        }
    }

    private void OnEnable()
    {
        Slot.Changed += MarkDirty;
        WorkSlot.Changed += MarkDirty;
        dirty = true;
    }

    private void OnDisable()
    {
        Slot.Changed -= MarkDirty;
        WorkSlot.Changed -= MarkDirty;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ===== 열기/닫기 =====
    public void Toggle()
    {
        if (panel.activeSelf) Close();
        else Open();
    }

    public void Open()
    {
        panel.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        panel.SetActive(false);
    }

    // 마우스가 레시피 북 UI(버튼/창) 위에 있는지: WorkSlot 클릭과 겹치지 않게 하기 위함
    public static bool IsPointerOver(Vector2 screenPos)
    {
        if (Instance == null) return false;
        if (Instance.toggleButtonRect != null && Instance.toggleButtonRect.gameObject.activeInHierarchy)
        {
            Canvas c = Instance.toggleButtonRect.GetComponentInParent<Canvas>();
            Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;
            if (RectTransformUtility.RectangleContainsScreenPoint(Instance.toggleButtonRect, screenPos, cam)) return true;
        }
        if (Instance.panel != null && Instance.panel.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(Instance.panelRect, screenPos, null)) return true;
        return false;
    }

    // ===== 실시간 갱신 =====
    // 인벤토리 슬롯(Slot)이나 제작대 슬롯(WorkSlot)이 바뀌면 표시해 두었다가,
    // 같은 프레임의 LateUpdate에서 한 번만 갱신 (한 번에 여러 칸이 바뀌어도 1회만 계산)
    private void MarkDirty()
    {
        dirty = true;
    }

    private void LateUpdate()
    {
        if (!dirty) return;
        if (panel == null || !panel.activeSelf) return; // 닫혀 있으면 열 때 갱신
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
            bool canFill = crafting.CanFillFromRecipe(e.recipe);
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
        string status = canFill ? "" : "  <color=#ff9a9a>재료 부족</color>";
        return $"<b>{resultName}</b>{status}\n<size=24>{partsText}</size>";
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
        if (crafting == null) crafting = FindFirstObjectByType<Crafting>();
        builtFrom = crafting != null ? crafting.recipes : null;
        if (crafting == null || crafting.recipes == null || crafting.recipes.Length == 0)
        {
            Text empty = CreateText(listContent, "등록된 레시피가 없습니다.", 30, TextAnchor.MiddleCenter);
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 100f;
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
        crafting.TryFillFromRecipe(recipe);
        // 갱신은 Slot/WorkSlot 변경 이벤트로 자동 처리됨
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

        // 창
        panel = new GameObject("RecipeBookPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObj.transform, false);
        panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = panelSize;
        panel.GetComponent<Image>().color = new Color(0.12f, 0.10f, 0.08f, 0.95f);

        // 제목
        Text title = CreateText(panel.transform, "레시피 북", 40, TextAnchor.MiddleCenter);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -10f);
        titleRect.sizeDelta = new Vector2(0f, 70f);

        // 닫기 버튼
        Button closeButton = CreateButton(panel.transform, "CloseButton", "X", new Color(0.6f, 0.2f, 0.2f, 1f), 34);
        RectTransform closeRect = (RectTransform)closeButton.transform;
        closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-12f, -12f);
        closeRect.sizeDelta = new Vector2(60f, 60f);
        closeButton.onClick.AddListener(Close);

        // 안내 문구
        Text hint = CreateText(panel.transform, "항목을 클릭하면 재료가 제작대에 올라갑니다", 22, TextAnchor.MiddleCenter);
        hint.color = new Color(1f, 1f, 1f, 0.6f);
        RectTransform hintRect = hint.rectTransform;
        hintRect.anchorMin = new Vector2(0f, 1f);
        hintRect.anchorMax = new Vector2(1f, 1f);
        hintRect.pivot = new Vector2(0.5f, 1f);
        hintRect.anchoredPosition = new Vector2(0f, -80f);
        hintRect.sizeDelta = new Vector2(0f, 30f);

        // 스크롤 목록
        GameObject scrollObj = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObj.transform.SetParent(panel.transform, false);
        RectTransform scrollTf = (RectTransform)scrollObj.transform;
        scrollTf.anchorMin = new Vector2(0f, 0f);
        scrollTf.anchorMax = new Vector2(1f, 1f);
        scrollTf.offsetMin = new Vector2(20f, 20f);
        scrollTf.offsetMax = new Vector2(-20f, -120f);
        scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);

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
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.spacing = 10f;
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
    }

    private void ConnectToggleButton()
    {
        if (toggleButton == null && !string.IsNullOrEmpty(toggleButtonName))
        {
            // 비활성 오브젝트까지 포함해서 이름으로 찾기
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b.gameObject.name == toggleButtonName)
                {
                    toggleButton = b;
                    break;
                }
            }
        }

        if (toggleButton == null)
        {
            Debug.LogWarning($"[RecipeBook] '{toggleButtonName}' 버튼을 찾지 못했습니다. RecipeBook의 toggleButton에 직접 연결하세요.");
            return;
        }

        toggleButtonRect = (RectTransform)toggleButton.transform;
        toggleButton.onClick.RemoveListener(Toggle);
        toggleButton.onClick.AddListener(Toggle);
    }

    private void CreateEntry(Recipe recipe)
    {
        List<string> parts = Crafting.GetRecipeParts(recipe);
        bool canFill = crafting.CanFillFromRecipe(recipe);

        GameObject entry = new GameObject("Recipe_" + recipe.resultName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        entry.transform.SetParent(listContent, false);
        entry.GetComponent<LayoutElement>().preferredHeight = 110f;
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

        // 결과 아이콘
        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(entry.transform, false);
        RectTransform iconRect = (RectTransform)iconObj.transform;
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(15f, 0f);
        iconRect.sizeDelta = new Vector2(85f, 85f);
        Image icon = iconObj.GetComponent<Image>();
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        icon.sprite = recipe.resultSprite;
        icon.enabled = recipe.resultSprite != null;

        // 이름 + 재료
        Text label = CreateText(entry.transform, BuildLabel(recipe, parts, canFill), 30, TextAnchor.MiddleLeft);
        entries.Add(new Entry { recipe = recipe, background = bg, label = label, canFill = canFill });
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(115f, 5f);
        labelRect.offsetMax = new Vector2(-10f, -5f);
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
