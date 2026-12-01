using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스토리와 이어지는 튜토리얼. 플레이어가 그 기능이 필요해지는 순간에 하나씩 알려 줌.
//   1) 설계도가 없을 때      → 설계도를 주워야 타워를 만들 수 있음
//   2) 첫 설계도를 주운 뒤    → E 인벤토리 → 타워 탭 → 설계도 선택
//   3) 제작창이 열리면        → 재료 그림을 누르면 지도에 위치 표시
//   4) 위치를 표시하면        → M 지도에서 확인 (지도 목록 클릭도 가능)
//   5) 마무리                 → 재료가 모이면 제작 버튼
// 게임을 멈추지 않음. 자막(StorySubtitles) + 화면 아래 안내 박스.
// 대사·안내 문구는 StoryBook(StoryManager Inspector)에서 고칠 수 있음.
// WaveSystem 코드는 건드리지 않음. StoryManager가 자동으로 붙여 줌.
[DisallowMultipleComponent]
public sealed class TutorialGuide : MonoBehaviour
{
    private static bool finished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => finished = false;

    private StoryBook book;
    private TowerCraftUI craftUI;
    private MapUIManager mapUI;
    private bool tracked;

    private CanvasGroup group;
    private TMP_Text hintText;
    private Image accent;
    private RectTransform panel;
    private float alpha, targetAlpha, pop;
    private string currentHint;

    private void OnEnable() => MaterialMapTracker.Tracked += OnTracked;
    private void OnDisable() => MaterialMapTracker.Tracked -= OnTracked;
    private void OnTracked(ItemData item) { if (item != null) tracked = true; }

    private void Start()
    {
        book = StoryBook.Get();
        if (finished || book == null || !book.tutorialEnabled) { enabled = false; return; }
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        // 프롤로그가 끝나고 게임이 움직이기 시작한 뒤
        yield return WaitPlayable();
        for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) yield return null;

        // 1) 설계도 찾기
        if (!HasBlueprint())
        {
            StorySubtitles.Play(book.tutorialStart);
            while (!HasBlueprint()) { Show(book.hintFindBlueprint); yield return null; }
        }
        Hide();

        // 설계도 획득 화면(일시정지)이 닫힐 때까지
        yield return WaitPlayable();

        // 2) 제작창 열기
        StorySubtitles.Play(book.tutorialFirstBlueprint);
        tracked = false;
        while (!CraftOpen() && !tracked) { Show(book.hintOpenCraft); yield return null; }

        // 3) 재료 그림 눌러 위치 표시
        while (!tracked) { Show(book.hintTrackMaterial); yield return null; }

        // 4) 지도에서 확인
        StorySubtitles.Play(book.tutorialTracked);
        for (float seen = 0f; seen < 1.2f; )
        {
            Show(book.hintCheckMap);
            if (MapOpen()) seen += Time.unscaledDeltaTime;
            yield return null;
        }

        // 5) 마무리 안내
        for (float t = 0f; t < 6f; t += Time.unscaledDeltaTime) { Show(book.hintCraft); yield return null; }
        Hide();
        finished = true;
    }

    private static IEnumerator WaitPlayable()
    {
        while (PauseManager.IsPaused || BossEntranceSequence.IsPlaying) yield return null;
    }

    // ───────── 상태 확인 ─────────

    private static bool HasBlueprint()
    {
        var inventory = InventoryManager.Instance;
        if (inventory == null) return false;
        foreach (InventorySlot slot in inventory.slots)
            if (slot != null && slot.item != null && slot.item.itemType == ItemType.Tower && slot.count > 0) return true;
        return false;
    }

    private bool CraftOpen()
    {
        if (craftUI == null) craftUI = FindAnyObjectByType<TowerCraftUI>(FindObjectsInactive.Include);
        if (craftUI == null || craftUI.craftPanel == null) return true;   // 제작창이 없으면 이 단계는 건너뜀
        return craftUI.craftPanel.activeInHierarchy;
    }

    private bool MapOpen()
    {
        if (mapUI == null) mapUI = FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        if (mapUI == null || mapUI.mapPanel == null) return true;        // 지도가 없으면 이 단계는 건너뜀
        return mapUI.mapPanel.activeInHierarchy;
    }

    // ───────── 안내 박스 ─────────

    private void Show(string hint)
    {
        if (string.IsNullOrEmpty(hint)) { Hide(); return; }
        if (panel == null) Build();
        targetAlpha = 1f;
        if (hint == currentHint) return;
        currentHint = hint;
        hintText.text = hint;
        pop = 1f;
    }

    private void Hide()
    {
        targetAlpha = 0f;
        currentHint = null;
    }

    private void Build()
    {
        var canvas = ScreenKit.CreateCanvas("Tutorial Hint", 30600);
        Color gold = ScreenKit.Hex(0xffb35a);

        var box = ScreenKit.Box("Hint", canvas.transform, ScreenKit.Hex(0x0c0909, 0.88f));
        panel = ScreenKit.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(820f, 50f), new Vector2(0f, 114f), new Vector2(0.5f, 0f));
        group = box.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        accent = ScreenKit.Box("Accent", box.transform, gold);
        var a = accent.rectTransform;
        a.anchorMin = new Vector2(0f, 0f); a.anchorMax = new Vector2(0f, 1f); a.pivot = new Vector2(0f, 0.5f);
        a.sizeDelta = new Vector2(6f, 0f); a.anchoredPosition = Vector2.zero;

        var tag = ScreenKit.Text("Tag", box.transform, "TIP", 15f, gold, TextAlignmentOptions.Left);
        tag.fontStyle = FontStyles.Bold;
        tag.characterSpacing = 4f;
        ScreenKit.Place(tag.rectTransform, new Vector2(0f, 0.5f), new Vector2(50f, 40f), new Vector2(20f, 0f), new Vector2(0f, 0.5f));

        hintText = ScreenKit.Text("Body", box.transform, "", 18f, ScreenKit.Hex(0xf2ebe2), TextAlignmentOptions.Left);
        hintText.textWrappingMode = TextWrappingModes.Normal;
        hintText.enableAutoSizing = true;
        hintText.fontSizeMin = 12f;
        hintText.fontSizeMax = 18f;
        ScreenKit.Place(hintText.rectTransform, new Vector2(0f, 0.5f), new Vector2(740f, 44f), new Vector2(70f, 0f), new Vector2(0f, 0.5f));
    }

    private void Update()
    {
        if (group == null) return;
        alpha = Mathf.MoveTowards(alpha, targetAlpha, Time.unscaledDeltaTime * 5f);
        group.alpha = BossEntranceSequence.IsPlaying ? 0f : alpha;

        // 새 안내가 나오면 살짝 튀어나오고, 왼쪽 띠가 천천히 숨 쉬듯 깜빡임
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 4f);
        panel.localScale = Vector3.one * (1f + pop * pop * 0.06f);
        Color c = accent.color;
        c.a = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
        accent.color = c;
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel.root.gameObject);
    }
}
