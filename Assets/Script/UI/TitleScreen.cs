using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 시작 화면. 씬의 빈 오브젝트에 붙이면 화면 전체를 코드로 만듦.
//   해 질 녘 무너진 도시 + 연기 + 불씨, 타이틀, 긴급 방송 자막, 메뉴(시작 / 게임 방법 / 종료)
public class TitleScreen : MonoBehaviour
{
    [Tooltip("게임 시작 시 불러올 씬 이름 (Build Settings에 등록되어 있어야 함)")]
    public string gameScene = "Alpha";
    public int backgroundSeed = 1207;
    [Header("게임 설정")]
    public SettingsWindow settingsWindow;

    static readonly string[] Broadcasts =
    {
        "[긴급 재난 방송] 도시 전역에 괴생명체 출현. 생존자는 즉시 방어 시설을 구축하십시오.",
        "[긴급 재난 방송] 공장 · 경찰서 · 연구소에 남은 자재를 확보하십시오.",
        "[긴급 재난 방송] 밤이 깊어질수록 무리는 커집니다. 마지막 밤, 그것이 옵니다.",
        "[긴급 재난 방송] ...이 방송은 자동으로 반복됩니다...",
    };

    MenuList menu;
    ScreenFader fader;
    GameObject howTo;
    TMP_Text title, broadcast;
    RectTransform titleGroup;
    bool leaving;
    int howToOpenedFrame;

    void Start()
    {
        Time.timeScale = 1f;
        Transform root = ScreenKit.CreateCanvas("Title Screen Canvas", 100).transform;

        ScreenKit.BuildScene(root, ScreenKit.Dusk, backgroundSeed,
            backdrop: Resources.Load<Texture2D>("UI/IndustrialDusk"));
        ScreenKit.Vignette(root, 0.75f);

        // ── 타이틀 ──
        titleGroup = ScreenKit.Place(ScreenKit.Rect("Title", root), new Vector2(0.5f, 1f), new Vector2(900f, 220f), new Vector2(0f, -150f));
        var shadow = ScreenKit.Text("Shadow", titleGroup, "TOWER MAKER", 104f, new Color(0f, 0f, 0f, 0.75f));
        ScreenKit.Place(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000f, 130f), new Vector2(8f, 22f));
        shadow.fontStyle = FontStyles.Bold;
        shadow.characterSpacing = 4f;
        title = ScreenKit.Text("Main", titleGroup, "TOWER MAKER", 104f, Color.white);
        ScreenKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1000f, 130f), new Vector2(0f, 30f));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 4f;
        title.enableVertexGradient = true;
        title.colorGradient = new VertexGradient(ScreenKit.Hex(0xffe0a0), ScreenKit.Hex(0xffe0a0), ScreenKit.Hex(0xe0602a), ScreenKit.Hex(0xc04020));
        title.outlineWidth = 0.18f;
        title.outlineColor = new Color32(26, 12, 10, 255);

        ScreenKit.HazardBar(titleGroup, 640f, new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(0.5f, 0.5f));
        var sub = ScreenKit.Text("Subtitle", titleGroup, "폐허 도시  ·  생존 디펜스", 26f, ScreenKit.Hex(0xe8d6c0));
        ScreenKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(700f, 40f), new Vector2(0f, -84f));
        sub.characterSpacing = 14f;

        // ── 메뉴 ──
        var menuRect = ScreenKit.Place(ScreenKit.Rect("Menu", root), new Vector2(0.5f, 0.5f), new Vector2(340f, 288f), new Vector2(0f, -110f));
        var layout = menuRect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        menu = menuRect.gameObject.AddComponent<MenuList>();
        Vector2 size = new Vector2(320f, 56f);
        menu.Add("게임 시작", size, StartGame);
        menu.Add("게임 방법", size, () => ShowHowTo(true));
        menu.Add("게임 설정", size, ShowSettings);
        menu.Add("종료", size, Quit);

        // ── 하단 긴급 방송 자막 ──
        var bar = ScreenKit.Box("Broadcast Bar", root, new Color(0f, 0f, 0f, 0.7f));
        bar.rectTransform.anchorMin = new Vector2(0f, 0f); bar.rectTransform.anchorMax = new Vector2(1f, 0f);
        bar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bar.rectTransform.sizeDelta = new Vector2(0f, 40f); bar.rectTransform.anchoredPosition = Vector2.zero;
        var rec = ScreenKit.Text("REC", bar.transform, "●", 16f, ScreenKit.Hex(0xff3a2a), TextAlignmentOptions.Left);
        ScreenKit.Place(rec.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 40f), new Vector2(24f, 0f), new Vector2(0f, 0.5f));
        StartCoroutine(Blink(rec));
        broadcast = ScreenKit.Text("Broadcast", bar.transform, "", 18f, ScreenKit.Hex(0xffd8a0), TextAlignmentOptions.Left);
        ScreenKit.Place(broadcast.rectTransform, new Vector2(0f, 0.5f), new Vector2(1100f, 40f), new Vector2(50f, 0f), new Vector2(0f, 0.5f));
        StartCoroutine(BroadcastLoop());

        var hint = ScreenKit.Text("Hint", root, "↑↓ 선택   Enter 결정", 15f, new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.Right);
        ScreenKit.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(400f, 30f), new Vector2(-24f, 52f), new Vector2(1f, 0f));

        BuildHowTo(root);
        if (settingsWindow != null)
        {
            settingsWindow.OnClosed += OnSettingsClosed;
        }
        fader = ScreenFader.Create(root, 1f);
        StartCoroutine(fader.Fade(1f, 0f, 1.2f));
    }

    void Update()
    {
        float t = Time.unscaledTime;
        // 천천히 떠오르는 움직임 + 가끔 전기가 나간 듯 깜빡임
        titleGroup.anchoredPosition = new Vector2(0f, -150f + Mathf.Round(Mathf.Sin(t * 1.2f) * 1.5f) * 4f);
        bool glitch = Mathf.Repeat(t, 6.5f) > 6.15f && Mathf.Sin(t * 60f) > 0f;
        title.alpha = glitch ? 0.35f : 1f;
        title.rectTransform.anchoredPosition = new Vector2(glitch ? 8f : 0f, 30f);

        if (howTo.activeSelf && Time.frameCount > howToOpenedFrame)
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if ((kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                (mouse != null && mouse.leftButton.wasPressedThisFrame))
                ShowHowTo(false);
        }
    }

    void StartGame()
    {
        if (leaving) return;
        leaving = true;
        menu.Interactable = false;
        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        yield return fader.Fade(0f, 1f, 0.7f);
        SceneManager.LoadScene(gameScene);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ShowHowTo(bool on)
    {
        howTo.SetActive(on);
        if (on) { howToOpenedFrame = Time.frameCount; menu.Interactable = false; }
        else StartCoroutine(EnableMenuNextFrame());
    }

    IEnumerator EnableMenuNextFrame() { yield return null; menu.Interactable = !leaving; }

    void ShowSettings()
    {
        if (leaving)
            return;

        if (settingsWindow == null)
        {
            Debug.LogWarning(
                "SettingsWindow가 연결되지 않았습니다."
            );

            return;
        }

        if (howTo != null && howTo.activeSelf)
            return;

        menu.Interactable = false;

        settingsWindow.OpenSettings();

        if (!settingsWindow.IsOpen)
        {
            menu.Interactable = !leaving;
        }
    }

    void OnSettingsClosed()
    {
        StartCoroutine(EnableMenuNextFrame());
    }


    void BuildHowTo(Transform root)
    {
        var shade = ScreenKit.Box("How To Play", root, new Color(0f, 0f, 0f, 0.72f));
        ScreenKit.Stretch(shade.rectTransform);
        shade.raycastTarget = true;
        howTo = shade.gameObject;

        var panel = ScreenKit.Box("Panel", shade.transform, ScreenKit.Hex(0x16110f, 0.96f));
        ScreenKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(720f, 420f), Vector2.zero);
        ScreenKit.HazardBar(panel.transform, 720f, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0.5f, 1f));

        var h = ScreenKit.Text("Heading", panel.transform, "생존 수칙", 34f, ScreenKit.Hex(0xffb35a));
        ScreenKit.Place(h.rectTransform, new Vector2(0.5f, 1f), new Vector2(680f, 50f), new Vector2(0f, -50f));
        h.characterSpacing = 10f;

        string body =
            "<color=#ffb35a>WASD</color>   폐허를 누비며 몰려오는 괴물을 피하기\n" +
            "<color=#ffb35a>자재 수집</color>   건물 깊은 곳일수록 귀한 자재\n" +
            "<color=#ffb35a>E</color>   인벤토리를 열어 자재로 타워 제작\n" +
            "<color=#ffb35a>M</color>   맵 열기\n" +
            "<color=#ffb35a>마우스 왼쪽</color>   타워 설치 — 타워가 알아서 싸운다\n\n" +
            "밤마다 커지는 무리를 버티고 <color=#ff5a3a>마왕</color>을 쓰러뜨려라!";
        var b = ScreenKit.Text("Body", panel.transform, body, 21f, ScreenKit.Hex(0xe0d6ca), TextAlignmentOptions.TopLeft);
        b.textWrappingMode = TextWrappingModes.Normal;
        b.lineSpacing = 22f;
        ScreenKit.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, 260f), new Vector2(0f, -20f));

        var close = ScreenKit.Text("Close", panel.transform, "아무 키나 눌러 닫기", 15f, new Color(1f, 1f, 1f, 0.45f));
        ScreenKit.Place(close.rectTransform, new Vector2(0.5f, 0f), new Vector2(400f, 30f), new Vector2(0f, 26f));
        howTo.SetActive(false);
    }

    IEnumerator BroadcastLoop()
    {
        for (int i = 0; ; i++)
        {
            string line = Broadcasts[i % Broadcasts.Length];
            for (int c = 1; c <= line.Length; c++)
            {
                broadcast.text = line.Substring(0, c);
                yield return new WaitForSecondsRealtime(0.045f);
            }
            yield return new WaitForSecondsRealtime(3.2f);
        }
    }

    IEnumerator Blink(TMP_Text t)
    {
        while (true)
        {
            t.alpha = 1f; yield return new WaitForSecondsRealtime(0.6f);
            t.alpha = 0.15f; yield return new WaitForSecondsRealtime(0.4f);
        }
    }
    private void OnDestroy()
    {
        if (settingsWindow != null)
        {
            settingsWindow.OnClosed -= OnSettingsClosed;
        }
    }
}
