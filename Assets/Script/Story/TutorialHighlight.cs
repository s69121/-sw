using UnityEngine;
using UnityEngine.UI;

// 튜토리얼 퀘스트 중 "지금 눌러야 할 UI"를 빛나는 테두리 + 작은 화살표로 짚어 줌.
//   제작창 열기       : 인벤토리가 열려 있으면 타워 탭 → (타워 탭이면) 설계도 칸
//   아이템 위치 표시  : 제작창의 재료 그림 (제작창이 닫혀 있으면 위와 같은 순서로 안내)
//   지도(M)가 열려 있으면 : 튜토리얼 퀘스트 중에는 언제나 지도 왼쪽 아이템 목록
//   방어 타워 설치하기    : 타워 탭 → 그 타워(CopperTower) 설계도 칸 → 제작 버튼
// 기존 인벤토리/제작창 스크립트는 고치지 않고 공개된 칸만 읽음. 클릭은 막지 않음.
// StoryManager가 자동으로 붙여 줌. StoryBook의 '튜토리얼 퀘스트' 체크를 끄면 함께 꺼짐.
[DisallowMultipleComponent]
public sealed class TutorialHighlight : MonoBehaviour
{
    [Tooltip("비우면 씬에서 InventoryUI.ShowTower가 연결된 버튼을 자동으로 찾음")]
    public Button towerTabButton;

    private static readonly Color Gold = new Color(1f, 0.70f, 0.35f, 1f);
    private static readonly Color MapCyan = new Color(0.3f, 0.9f, 1f, 1f);   // M 지도 목록 테두리와 같은 하늘색
    private bool pointFromRight;   // true면 M 지도 '스폰 아이템' 목록: 하늘색 + 은은한 빛, 오른쪽에서 가리킴 (위쪽 제목을 가리지 않게)
    private const float Pad = 5f, Thick = 3f;

    private InventoryUI inventoryUI;
    private TowerCraftUI craftUI;
    private MapUIManager mapUI;
    private bool tabSearched;

    private Canvas canvas;
    private RectTransform root, frame, arrow;
    private Image[] bars;
    private Image glow, arrowImage;
    private float shown;
    private bool pointFromSide;            // true면 화살표를 대상 왼쪽에 두고 안내 문구를 함께 보여 줌 (퀘스트창)
    private TMPro.TextMeshProUGUI label;
    private Image hintPlate, hintBar;   // 안내 문구 뒤 어두운 상자 + 왼쪽 금색 줄 (맵 위에서도 글자가 잘 보이게)
    private static readonly Color PlateColor = new Color(0.04f, 0.07f, 0.13f, 0.88f);

    private void LateUpdate()
    {
        RectTransform target = FindTarget();
        if (target == null)
        {
            if (root != null) { shown = 0f; root.gameObject.SetActive(false); }
            return;
        }
        if (root == null) Build();
        if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        Place(target);
    }

    // ───────── 지금 강조할 UI 고르기 ─────────

    private RectTransform FindTarget()
    {
        var book = StoryBook.Get();
        var quest = QuestManager.Instance != null ? QuestManager.Instance.CurrentQuest : null;
        if (book == null || !book.tutorialEnabled || quest == null) return null;
        // 프롤로그·획득 화면 중에는 숨김 (지도는 열면 게임이 멈추므로 지도가 열려 있을 때는 예외)
        if (PauseManager.IsPaused && !InventoryOpen() && !MapOpen()) return null;

        // 맨 처음 퀘스트('설계도 줍기') 동안: 오른쪽 위 퀘스트창을 옆에서 짚어 "퀘스트"라고 알려 줌
        pointFromSide = false;
        pointFromRight = false;
        if (quest.type == QuestType.ObtainBlueprint && quest.tutorialOnly && !InventoryOpen() && !MapOpen())
        {
            RectTransform panel = QuestManager.Instance.TrackerPanel;
            if (panel != null && panel.gameObject.activeInHierarchy) { pointFromSide = true; return panel; }
        }

        // '방어 타워 설치하기'(타워 설치) 퀘스트 중에만: 제작대(인벤토리 타워 탭)의 그 타워 설계도 칸 → 제작 버튼
        if (quest.type == QuestType.PlaceTower) return PlaceTowerTarget(quest.towerBlueprint);
        if (!quest.tutorialOnly) return null;

        // 튜토리얼 중 M으로 지도를 열면 언제나 왼쪽 아이템 목록을 짚어 줌
        if (MapOpen()) { pointFromRight = true; return MapListTarget(); }

        switch (quest.type)
        {
            case QuestType.OpenCraft:
                return InventoryStepTarget();
            case QuestType.TrackItem:
                if (CraftOpen()) return MaterialIconTarget();
                return InventoryStepTarget();
            default:
                return null;
        }
    }

    // 인벤토리가 열려 있으면: 재료 탭이면 타워 탭 버튼, 타워 탭이면 첫 번째 설계도 칸
    private RectTransform InventoryStepTarget()
    {
        if (!InventoryOpen() || CraftOpen()) return null;
        if (inventoryUI.currentType != ItemType.Tower)
        {
            Button tab = TowerTab();
            return tab != null && tab.gameObject.activeInHierarchy ? (RectTransform)tab.transform : null;
        }
        if (inventoryUI.slotParent == null) return null;
        foreach (Transform child in inventoryUI.slotParent)
        {
            var slot = child.GetComponent<InventorySlotUI>();
            if (slot != null && child.gameObject.activeInHierarchy && slot.itemIcon != null && slot.itemIcon.enabled)
                return (RectTransform)child;
        }
        return null;
    }

    // 인벤토리가 열려 있으면: 재료 탭 → 타워 탭 버튼 / 타워 탭 → 이 설계도 칸 / 이 설계도 제작창 → 제작 버튼
    // 이미 제작해서 설치 미리보기 중이면 강조 없음
    private RectTransform PlaceTowerTarget(ItemData blueprint)
    {
        if (blueprint == null || !InventoryOpen() || FindAnyObjectByType<TowerPreview>() != null) return null;

        if (CraftOpen() && craftUI.towerName != null && craftUI.towerName.text == blueprint.itemName)
            return craftUI.craftButton != null && craftUI.craftButton.gameObject.activeInHierarchy
                ? (RectTransform)craftUI.craftButton.transform : null;

        if (inventoryUI.currentType != ItemType.Tower)
        {
            Button tab = TowerTab();
            return tab != null && tab.gameObject.activeInHierarchy ? (RectTransform)tab.transform : null;
        }
        if (inventoryUI.slotParent == null) return null;
        foreach (Transform child in inventoryUI.slotParent)
        {
            var slot = child.GetComponent<InventorySlotUI>();
            if (slot != null && child.gameObject.activeInHierarchy && slot.itemIcon != null && slot.itemIcon.enabled &&
                slot.itemIcon.sprite == blueprint.icon)
                return (RectTransform)child;
        }
        return null;
    }

    // 첫 번째 재료 칸 전체 (회색 상자). 클릭 판정이 칸 전체에 있으므로(TowerCraftUI: 칸의 Button, 그림은 클릭 안 받음)
    // 강조도 그림만이 아니라 칸 전체를 감쌈
    private RectTransform MaterialIconTarget()
    {
        if (craftUI.materialListParent == null) return null;
        foreach (Transform child in craftUI.materialListParent)
        {
            if (!child.gameObject.activeInHierarchy) continue;
            return (RectTransform)child;
        }
        return null;
    }

    private RectTransform MapListTarget()
    {
        Transform list = mapUI.mapPanel.transform.Find("MapItemList");
        return list != null && list.gameObject.activeInHierarchy ? (RectTransform)list : null;
    }

    private Button TowerTab()
    {
        if (towerTabButton != null || tabSearched) return towerTabButton;
        tabSearched = true;
        // 씬에서 OnClick에 InventoryUI.ShowTower가 연결된 버튼
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentTarget(i) is InventoryUI && b.onClick.GetPersistentMethodName(i) == nameof(InventoryUI.ShowTower))
                    return towerTabButton = b;
        Debug.LogWarning("[TutorialHighlight] 타워 탭 버튼을 찾지 못했습니다. Inspector의 Tower Tab Button에 직접 넣어 주세요.");
        return null;
    }

    private bool InventoryOpen()
    {
        if (inventoryUI == null) inventoryUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        return inventoryUI != null && inventoryUI.inventoryPanel != null && inventoryUI.inventoryPanel.activeInHierarchy;
    }

    private bool CraftOpen()
    {
        if (craftUI == null) craftUI = FindAnyObjectByType<TowerCraftUI>(FindObjectsInactive.Include);
        return craftUI != null && craftUI.craftPanel != null && craftUI.craftPanel.activeInHierarchy;
    }

    private bool MapOpen()
    {
        if (mapUI == null) mapUI = FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        return mapUI != null && mapUI.mapPanel != null && mapUI.mapPanel.activeInHierarchy;
    }

    // ───────── 그리기 ─────────

    // 대상 UI의 화면 위치를 따라가며 테두리와 화살표를 놓음
    private void Place(RectTransform target)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Canvas source = target.GetComponentInParent<Canvas>();
        Camera cam = source != null && source.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? source.rootCanvas.worldCamera : null;

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (Vector3 c in corners)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, c);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            min = Vector2.Min(min, local);
            max = Vector2.Max(max, local);
        }

        shown = Mathf.Min(1f, shown + Time.unscaledDeltaTime * 5f);
        float t = Time.unscaledTime;
        float breathe = 0.5f + 0.5f * Mathf.Sin(t * 4f);

        // 테두리: 천천히 밝아졌다 어두워짐 (M 지도 목록은 지도와 같은 하늘색, 빛은 은은하게)
        Color accent = pointFromRight ? MapCyan : Gold;
        frame.anchoredPosition = (min + max) * 0.5f;
        frame.sizeDelta = max - min + Vector2.one * Pad * 2f;
        Color line = accent; line.a = shown * Mathf.Lerp(0.55f, 1f, breathe);
        foreach (Image bar in bars) bar.color = line;
        glow.rectTransform.sizeDelta = frame.sizeDelta + Vector2.one * Mathf.Lerp(10f, 22f, breathe);
        Color g = accent; g.a = shown * (pointFromRight ? Mathf.Lerp(0.02f, 0.08f, breathe) : Mathf.Lerp(0.10f, 0.28f, breathe));
        glow.color = g;

        // 화살표: 대상 위에서 아래를 가리키며 통통 튐. 화면 위쪽이 모자라면 아래에서 위를 가리킴
        float bounce = Mathf.Abs(Mathf.Sin(t * 5f)) * 10f;
        Color a = accent; a.a = shown;
        arrowImage.color = a;
        if (pointFromRight)
        {
            // M 지도 목록: 오른쪽에서 왼쪽을 가리킴 (목록 위 '스폰 아이템' 제목을 가리지 않게)
            hintPlate.gameObject.SetActive(false);
            arrow.anchoredPosition = new Vector2(max.x + Pad + 14f + bounce, (min.y + max.y) * 0.5f);
            arrow.localEulerAngles = new Vector3(0f, 0f, -90f);
            return;
        }
        if (pointFromSide)
        {
            // 퀘스트창: 왼쪽에서 오른쪽을 가리키고, 화살표 왼쪽에 안내 문구
            float y = (min.y + max.y) * 0.5f;
            arrow.anchoredPosition = new Vector2(min.x - Pad - 14f - bounce, y);
            arrow.localEulerAngles = new Vector3(0f, 0f, 90f);
            hintPlate.gameObject.SetActive(true);
            hintPlate.rectTransform.anchoredPosition = new Vector2(min.x - Pad - 44f - bounce, y);
            hintPlate.color = new Color(PlateColor.r, PlateColor.g, PlateColor.b, PlateColor.a * shown);
            hintBar.color = a;
            // 글자: 테두리·화살표와 같은 금색, 함께 숨 쉬듯 살짝 밝아짐 (어두운 상자 위라 또렷함)
            Color txt = Color.Lerp(Gold, new Color(1f, 0.95f, 0.7f), breathe * 0.5f); txt.a = shown;
            label.color = txt;
            return;
        }
        hintPlate.gameObject.SetActive(false);
        float top = root.rect.yMax;
        bool below = max.y + Pad + 50f > top;
        float x = (min.x + max.x) * 0.5f;
        arrow.anchoredPosition = below
            ? new Vector2(x, min.y - Pad - 20f - bounce)
            : new Vector2(x, max.y + Pad + 20f + bounce);
        arrow.localEulerAngles = new Vector3(0f, 0f, below ? 180f : 0f);
    }

    private void Build()
    {
        canvas = ScreenKit.CreateCanvas("Tutorial Highlight", 30700);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;   // 클릭을 막지 않음
        root = (RectTransform)canvas.transform;

        frame = ScreenKit.Rect("Frame", root);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);

        glow = ScreenKit.Box("Glow", frame, Gold);
        glow.sprite = SoftSprite();
        glow.type = Image.Type.Sliced;
        glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        bars = new Image[4];
        bars[0] = Bar(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, Thick));
        bars[1] = Bar(new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, Thick));
        bars[2] = Bar(new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(Thick, 0f));
        bars[3] = Bar(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(Thick, 0f));

        arrowImage = ScreenKit.Box("Arrow", root, Gold);
        arrowImage.sprite = ArrowSprite();
        arrow = arrowImage.rectTransform;
        arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
        arrow.pivot = new Vector2(0.5f, 0f);   // 화살촉이 아래(대상 쪽)
        arrow.sizeDelta = new Vector2(26f, 24f);

        // 퀘스트창을 가리킬 때만 쓰는 안내 문구 (화살표 왼쪽). 어두운 상자 + 왼쪽 금색 줄 + 금색 글자 (화면 아래 TIP 상자와 같은 모양)
        hintPlate = ScreenKit.Box("Hint", root, PlateColor);
        hintPlate.raycastTarget = false;
        RectTransform plate = hintPlate.rectTransform;
        plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 0.5f);
        plate.pivot = new Vector2(1f, 0.5f);

        hintBar = ScreenKit.Box("Bar", plate, Gold);
        hintBar.raycastTarget = false;
        RectTransform bar = hintBar.rectTransform;
        bar.anchorMin = new Vector2(0f, 0f); bar.anchorMax = new Vector2(0f, 1f);
        bar.pivot = new Vector2(0f, 0.5f);
        bar.sizeDelta = new Vector2(4f, 0f); bar.anchoredPosition = Vector2.zero;

        label = ScreenKit.Rect("Text", plate).gameObject.AddComponent<TMPro.TextMeshProUGUI>();
        label.text = "퀘스트";
        label.fontSize = 22f;
        label.fontStyle = TMPro.FontStyles.Bold;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.color = Gold;
        label.raycastTarget = false;
        KoreanUIFont.Apply(label);
        RectTransform text = label.rectTransform;
        text.anchorMin = Vector2.zero; text.anchorMax = Vector2.one;
        text.offsetMin = new Vector2(16f, 0f); text.offsetMax = new Vector2(-14f, 0f);
        // 상자 크기 = 글자 길이 + 여백
        plate.sizeDelta = new Vector2(label.GetPreferredValues(label.text).x + 30f, 44f);
        hintPlate.gameObject.SetActive(false);
    }

    private Image Bar(Vector2 aMin, Vector2 aMax, Vector2 size)
    {
        Image img = ScreenKit.Box("Line", frame, Gold);
        RectTransform rt = img.rectTransform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = Vector2.zero;
        return img;
    }

    // 아래를 가리키는 삼각형 화살표
    private static Sprite ArrowSprite()
    {
        const int w = 32, h = 30;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float half = (y + 0.5f) / h * (w * 0.5f);   // 아래(y=0)로 갈수록 좁아짐
                float d = half - Mathf.Abs(x + 0.5f - w * 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);
    }

    // 가장자리가 부드러운 사각 빛 (9-slice)
    private static Sprite SoftSprite()
    {
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x, s - 1 - x), Mathf.Min(y, s - 1 - y)) / 12f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge) * Mathf.Clamp01(edge)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
    }

    private void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }
}
