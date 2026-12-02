using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 연구소 안쪽에 놓인 연구 일지.
//   가까이 가서 F → 게임이 멈추고 일지 창이 열림 (StoryBook.journalPages 를 한 장씩)
//   스페이스 / 클릭 / Enter: 글자를 바로 다 보여 주고, 한 번 더 누르면 다음 장. 마지막 장에서 누르면 닫힘
//   한 번 끝까지 읽으면 Read = true → 퀘스트 '연구 일지 읽기' 완료. 다시 F로 몇 번이든 읽을 수 있음
// 공장 발전기(CityAccessProgression)의 F 상호작용과 같은 방식/모양을 따름.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ResearchJournal : MonoBehaviour
{
    public static ResearchJournal Instance { get; private set; }

    [Tooltip("이 거리 안에서 F를 누르면 읽기")]
    [Min(0.5f)] public float interactionRange = 1.65f;

    public bool Read { get; private set; }
    public bool IsOpen => open;

    private SpriteRenderer sprite;
    private Color baseColor;
    private PlayerMovement player;
    private StoryBook book;

    private TMP_Text prompt;
    private GameObject promptRoot;
    private GameObject journalRoot;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private TMP_Text footerText;

    private bool open;
    private int page;
    private float shownChars;
    private int totalChars;
    private int openedFrame;

    private void Awake()
    {
        Instance = this;
        sprite = GetComponent<SpriteRenderer>();
        baseColor = sprite.color;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        PauseManager.Release(this);
        if (promptRoot != null) Destroy(promptRoot);
        if (journalRoot != null) Destroy(journalRoot.transform.parent.gameObject);
    }

    private void OnDisable()
    {
        if (open) Close();
    }

    private void Start()
    {
        book = StoryBook.Get();
        BuildPrompt();
        BuildJournal();
    }

    private void Update()
    {
        if (open)
        {
            UpdateOpen();
            return;
        }

        // 아직 안 읽었으면 반짝반짝, 읽고 나면 조금 어둡게
        float glow = Read ? 0.7f : 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f);
        sprite.color = new Color(baseColor.r * glow, baseColor.g * glow, baseColor.b * glow, baseColor.a);

        if (PauseManager.IsPaused || Time.timeScale <= 0f || BossEntranceSequence.IsPlaying)
        {
            ShowPrompt(false);
            return;
        }

        if (player == null) player = FindAnyObjectByType<PlayerMovement>();
        bool near = player != null &&
            ((Vector2)(player.transform.position - transform.position)).sqrMagnitude <= interactionRange * interactionRange;
        ShowPrompt(near);
        if (near && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) Open();
    }

    // ───────── 일지 열기 / 넘기기 / 닫기 ─────────

    private string[] Pages => book != null && book.journalPages != null && book.journalPages.Length > 0
        ? book.journalPages
        : new[] { "…글씨가 번져 읽을 수 없다." };

    private void Open()
    {
        open = true;
        openedFrame = Time.frameCount;
        page = 0;
        ShowPrompt(false);
        PauseManager.Request(this);
        journalRoot.SetActive(true);
        ShowPage();
    }

    private void Close()
    {
        open = false;
        Read = true;
        journalRoot.SetActive(false);
        PauseManager.Release(this);
    }

    private void ShowPage()
    {
        string[] pages = Pages;
        string title = book != null && !string.IsNullOrWhiteSpace(book.journalTitle) ? book.journalTitle : "연구 일지";
        titleText.text = $"{title}   {page + 1}/{pages.Length}";
        bodyText.text = pages[page];
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        totalChars = bodyText.textInfo.characterCount;
        shownChars = 0f;
        footerText.text = page < pages.Length - 1 ? "스페이스 / 클릭: 다음 장" : "스페이스 / 클릭: 닫기";
    }

    private void UpdateOpen()
    {
        float speed = book != null ? book.charsPerSecond : 28f;
        shownChars = Mathf.Min(totalChars, shownChars + speed * Time.unscaledDeltaTime);
        bodyText.maxVisibleCharacters = Mathf.FloorToInt(shownChars);

        if (Time.frameCount == openedFrame || !AdvancePressed()) return;
        if (shownChars < totalChars)
        {
            shownChars = totalChars;          // 첫 번째 누름: 글자를 바로 다 보여 줌
            bodyText.maxVisibleCharacters = totalChars;
            return;
        }
        if (++page < Pages.Length) ShowPage();
        else Close();
    }

    private static bool AdvancePressed()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                               kb.numpadEnterKey.wasPressedThisFrame)) ||
               (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

    // ───────── UI ─────────

    private void ShowPrompt(bool visible)
    {
        if (promptRoot != null && promptRoot.activeSelf != visible) promptRoot.SetActive(visible);
    }

    private static Canvas CreateCanvas(string name, int order)
    {
        var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        return canvas;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        var text = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");
        if (text.font == null) KoreanUIFont.Apply(text);
        text.fontSize = size;
        text.color = color;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }

    // 공장 발전기 안내와 같은 모양의 "[F] 연구 일지 읽기" 상자
    private void BuildPrompt()
    {
        Canvas canvas = CreateCanvas("Research journal prompt", 402);
        promptRoot = canvas.gameObject;

        Image panel = CreateImage("Prompt background", canvas.transform, new Color(0.03f, 0.07f, 0.12f, 0.92f));
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0.14f);
        panel.rectTransform.sizeDelta = new Vector2(680f, 52f);

        prompt = CreateText("Interaction text", panel.transform, 24f, Color.white, TextAlignmentOptions.Center);
        prompt.rectTransform.anchorMin = Vector2.zero;
        prompt.rectTransform.anchorMax = Vector2.one;
        prompt.rectTransform.offsetMin = new Vector2(12f, 0f);
        prompt.rectTransform.offsetMax = new Vector2(-12f, 0f);
        prompt.text = "[F] 연구 일지 읽기";
        promptRoot.SetActive(false);
    }

    private void BuildJournal()
    {
        Canvas canvas = CreateCanvas("Research journal", 450);

        Image shade = CreateImage("Shade", canvas.transform, new Color(0f, 0f, 0f, 0.7f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        journalRoot = shade.gameObject;

        // 낡은 종이 느낌의 일지 면
        Image paper = CreateImage("Paper", shade.transform, new Color(0.86f, 0.80f, 0.68f, 1f));
        paper.rectTransform.anchorMin = paper.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        paper.rectTransform.sizeDelta = new Vector2(920f, 520f);

        Image edge = CreateImage("Edge", paper.transform, new Color(0.45f, 0.30f, 0.18f, 1f));
        edge.rectTransform.anchorMin = new Vector2(0f, 0f);
        edge.rectTransform.anchorMax = new Vector2(0f, 1f);
        edge.rectTransform.pivot = new Vector2(0f, 0.5f);
        edge.rectTransform.sizeDelta = new Vector2(10f, 0f);

        titleText = CreateText("Title", paper.transform, 30f, new Color(0.35f, 0.18f, 0.10f), TextAlignmentOptions.TopLeft);
        titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
        titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
        titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
        titleText.rectTransform.offsetMin = new Vector2(56f, -84f);
        titleText.rectTransform.offsetMax = new Vector2(-48f, -36f);

        bodyText = CreateText("Body", paper.transform, 27f, new Color(0.16f, 0.12f, 0.10f), TextAlignmentOptions.TopLeft);
        bodyText.rectTransform.anchorMin = Vector2.zero;
        bodyText.rectTransform.anchorMax = Vector2.one;
        bodyText.rectTransform.offsetMin = new Vector2(56f, 80f);
        bodyText.rectTransform.offsetMax = new Vector2(-48f, -104f);
        bodyText.lineSpacing = 18f;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        footerText = CreateText("Footer", paper.transform, 18f, new Color(0.35f, 0.25f, 0.18f, 0.8f), TextAlignmentOptions.BottomRight);
        footerText.rectTransform.anchorMin = Vector2.zero;
        footerText.rectTransform.anchorMax = new Vector2(1f, 0f);
        footerText.rectTransform.pivot = new Vector2(0.5f, 0f);
        footerText.rectTransform.offsetMin = new Vector2(56f, 28f);
        footerText.rectTransform.offsetMax = new Vector2(-48f, 64f);

        journalRoot.SetActive(false);
    }
}
