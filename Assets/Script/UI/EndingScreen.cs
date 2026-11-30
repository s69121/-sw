using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 엔딩 화면. FinalBossPresentation.ShowVictory / ShowGameOver에서 띄움.
//   클리어: 새벽빛이 드는 폐허 + 떠오르는 빛가루 / 게임 오버: 핏빛 하늘 + 떨어지는 재
//   버튼: 다시 하기(현재 씬 다시 불러오기) / 타이틀로
public class EndingScreen : MonoBehaviour
{
    public static string TitleSceneName = "StartPage";

    bool victory;
    MenuList menu;
    ScreenFader fader;
    bool leaving;

    public static EndingScreen Show(bool victory)
    {
        var s = new GameObject(victory ? "Ending - Clear" : "Ending - Game Over").AddComponent<EndingScreen>();
        s.victory = victory;
        return s;
    }

    void Start() => StartCoroutine(Play());

    IEnumerator Play()
    {
        bool win = victory;
        var book = StoryBook.Get();    // 화면의 글은 StoryBook(StoryManager)에서 수정
        var canvas = ScreenKit.CreateCanvas("Ending Canvas", 32000);
        canvas.transform.SetParent(transform, false);
        Transform root = canvas.transform;
        var group = canvas.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // 멈춘 전장 위로 어둠 → 배경이 서서히 덮음
        var shade = ScreenKit.Box("Shade", root, new Color(0f, 0f, 0f, 0.6f));
        ScreenKit.Stretch(shade.rectTransform);
        shade.raycastTarget = true;                                  // 뒤 게임 UI 클릭 막기
        var bg = ScreenKit.Stretch(ScreenKit.Rect("Background Group", root));
        var bgGroup = bg.gameObject.AddComponent<CanvasGroup>();
        bgGroup.alpha = 0f;
        ScreenKit.BuildScene(bg, win ? ScreenKit.Dawn : ScreenKit.Blood, win ? 4242 : 666, win ? 0.6f : 0.25f);
        ScreenKit.Vignette(bg, win ? 0.6f : 0.9f);
        ScreenKit.Stretch(ScreenKit.Box("Dim", bg, new Color(0f, 0f, 0f, win ? 0.2f : 0.3f)).rectTransform);

        // ── 제목 ──
        var titleRect = ScreenKit.Place(ScreenKit.Rect("Title", root), new Vector2(0.5f, 0.5f), new Vector2(1000f, 240f), new Vector2(0f, 110f));
        Sprite art = win ? Resources.Load<Sprite>("UI/GameClearTitle") : null;
        Graphic titleGraphic;
        if (art != null)
        {
            var img = ScreenKit.Box("Art", titleRect, Color.white);
            img.sprite = art;
            img.preserveAspect = true;
            ScreenKit.Stretch(img.rectTransform);
            titleGraphic = img;
        }
        else
        {
            var t = ScreenKit.Text("Text", titleRect, win ? StoryBook.Or(book.clearTitle, "SURVIVED") : StoryBook.Or(book.gameOverTitle, "GAME OVER"), 120f, Color.white);
            ScreenKit.Stretch(t.rectTransform);
            t.fontStyle = FontStyles.Bold;
            t.characterSpacing = 6f;
            t.enableVertexGradient = true;
            t.colorGradient = win
                ? new VertexGradient(ScreenKit.Hex(0xfff2c0), ScreenKit.Hex(0xfff2c0), ScreenKit.Hex(0xe8a23a), ScreenKit.Hex(0xe8a23a))
                : new VertexGradient(ScreenKit.Hex(0xff6a4a), ScreenKit.Hex(0xff6a4a), ScreenKit.Hex(0x7a0c0c), ScreenKit.Hex(0x7a0c0c));
            t.outlineWidth = 0.18f;
            t.outlineColor = new Color32(10, 4, 4, 255);
            titleGraphic = t;
        }
        SetAlpha(titleGraphic, 0f);

        var bar = ScreenKit.HazardBar(root, 560f, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(0.5f, 0.5f));
        if (!win) bar.color = new Color(1f, 0.4f, 0.35f);
        bar.color = new Color(bar.color.r, bar.color.g, bar.color.b, 0f);

        var sub = ScreenKit.Text("Subtitle", root,
            (win ? book.clearSubtitle : book.gameOverSubtitle) ?? "",
            26f, win ? ScreenKit.Hex(0xfff0d0) : ScreenKit.Hex(0xd8b0a8));
        ScreenKit.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900f, 40f), new Vector2(0f, -52f));
        sub.characterSpacing = 4f;
        sub.alpha = 0f;

        // ── 버튼 ──
        var menuRect = ScreenKit.Place(ScreenKit.Rect("Menu", root), new Vector2(0.5f, 0.5f), new Vector2(300f, 130f), new Vector2(0f, -160f));
        var layout = menuRect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        var menuGroup = menuRect.gameObject.AddComponent<CanvasGroup>();
        menuGroup.alpha = 0f;
        menu = menuRect.gameObject.AddComponent<MenuList>();
        menu.Interactable = false;
        Vector2 bsize = new Vector2(280f, 54f);
        menu.Add(win ? StoryBook.Or(book.clearRetry, "다시 하기") : StoryBook.Or(book.gameOverRetry, "다시 도전"), bsize, () => Leave(SceneManager.GetActiveScene().name));
        menu.Add(StoryBook.Or(book.toTitleButton, "타이틀로"), bsize, () => Leave(TitleSceneName));

        fader = ScreenFader.Create(root, 0f);

        // ── 연출 ──
        yield return Tween(0.6f, k => group.alpha = k);
        yield return Tween(1.2f, k => bgGroup.alpha = k);

        // 제목이 위에서 툭 떨어짐
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.5f;
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            titleRect.anchoredPosition = new Vector2(0f, 110f + Mathf.Round((1f - ease) * 15f) * 4f);
            SetAlpha(titleGraphic, Mathf.Round(k * 4f) / 4f);
            yield return null;
        }
        titleRect.anchoredPosition = new Vector2(0f, 110f);
        SetAlpha(titleGraphic, 1f);
        if (!win) StartCoroutine(Shake(titleRect));

        yield return Tween(0.4f, k => { SetAlpha(bar, k); sub.alpha = k; });
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Tween(0.35f, k => menuGroup.alpha = k);
        menu.Interactable = true;
    }

    void Update()
    {
        if (menu == null || !menu.Interactable) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.rKey.wasPressedThisFrame) Leave(SceneManager.GetActiveScene().name);
        if (kb.escapeKey.wasPressedThisFrame) Leave(TitleSceneName);
    }

    void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        menu.Interactable = false;
        StartCoroutine(LeaveRoutine(scene));
    }

    IEnumerator LeaveRoutine(string scene)
    {
        yield return fader.Fade(0f, 1f, 0.6f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }

    static IEnumerator Tween(float time, System.Action<float> step)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            step(Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        step(1f);
    }

    static IEnumerator Shake(RectTransform rt)
    {
        Vector2 basePos = rt.anchoredPosition;
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            float amp = (1f - t / 0.35f) * 3f;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Round(Random.Range(-amp, amp)), Mathf.Round(Random.Range(-amp, amp))) * 4f;
            yield return null;
        }
        rt.anchoredPosition = basePos;
    }
}
