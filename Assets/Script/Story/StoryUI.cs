using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 스토리 대사 UI. 시작/엔딩 화면처럼 코드로 그림.
//   StorySubtitles : 전투 중 자동으로 넘어가는 자막 (게임은 계속 진행)
//   StoryDialogue  : 클릭(Space/Enter)으로 넘기는 대화창 (엔딩)
//   StoryArt       : 소녀 실루엣 픽셀 아트

static class StoryStyle
{
    public const string Radio = "긴급 재난 방송";
    public const string Me = "나";

    public static Color NameColor(string speaker)
    {
        if (speaker == Radio) return ScreenKit.Hex(0xff6a4a);
        if (speaker == Me || speaker == "아빠") return ScreenKit.Hex(0xffc46a);
        if (speaker == "코코로") return ScreenKit.Hex(0xfff0c0);
        if (speaker == "???") return ScreenKit.Hex(0xd8d0c8);
        return ScreenKit.Hex(0xe0607a);   // 마왕군
    }

    public static string NameLabel(string speaker) => speaker == Radio ? "● " + speaker : speaker;

    // 이름이 비면 내레이션: 가운데 정렬 + 기울임
    public static void ApplyBody(TMP_Text body, StoryBook.Line line, bool centerNarration)
    {
        bool narration = string.IsNullOrEmpty(line.speaker);
        body.fontStyle = narration ? FontStyles.Italic : FontStyles.Normal;
        body.color = narration ? ScreenKit.Hex(0xcfc6bc) : ScreenKit.Hex(0xf2ebe2);
        if (centerNarration) body.alignment = narration ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
        body.text = line.text ?? "";
        body.maxVisibleCharacters = 0;
    }
}

// ───────────────────────── 자동 자막 ─────────────────────────

public class StorySubtitles : MonoBehaviour
{
    static StorySubtitles instance;
    readonly Queue<StoryBook.Line> queue = new Queue<StoryBook.Line>();
    CanvasGroup group;
    TMP_Text nameText, body;
    Image accent;
    bool busy;
    float fade;

    public static bool IsShowing => instance != null && instance.busy;

    // ── 재난 방송 연출 ──
    // 말하는 사람이 '긴급 재난 방송'인 줄만: 위아래 경고 줄무늬 + 빨간 "● 긴급 재난 방송" 태그(점 깜빡임) + TV 주사선
    RectTransform radioDeco;
    Image radioTag;
    bool radioLine;
    float blinkTime;
    string speakerName = "";
    static Texture2D scanTex;

    static StorySubtitles Ensure()
    {
        if (instance != null) return instance;
        var canvas = ScreenKit.CreateCanvas("Story Subtitles", 30500);
        instance = canvas.gameObject.AddComponent<StorySubtitles>();
        instance.Build(canvas.transform);
        return instance;
    }

    // 장면을 자막 대기열에 넣음. interrupt면 지금 자막을 끊고 바로 보여 줌.
    public static void Play(StoryBook.Scene scene, bool interrupt = false)
    {
        if (scene == null || scene.IsEmpty) return;
        var s = Ensure();
        if (interrupt) { s.queue.Clear(); s.StopAllCoroutines(); s.busy = false; }
        foreach (var line in scene.lines) if (line != null && !string.IsNullOrEmpty(line.text)) s.queue.Enqueue(line);
        if (!s.busy) s.StartCoroutine(s.Run());
    }

    public static void Clear()
    {
        if (instance == null) return;
        instance.queue.Clear();
        instance.StopAllCoroutines();
        instance.busy = false;
        instance.fade = 0f;
    }

    void Build(Transform root)
    {
        var panel = ScreenKit.Box("Subtitle", root, ScreenKit.Hex(0x0c0909, 0.82f));
        ScreenKit.Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(PanelWidth, 92f), new Vector2(0f, 12f), new Vector2(0.5f, 0f));    // 화면 맨 아래
        panelRect = panel.rectTransform;
        group = panel.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        accent = ScreenKit.Box("Accent", panel.transform, ScreenKit.Hex(0xe0743a));
        var a = accent.rectTransform;
        a.anchorMin = new Vector2(0f, 0f); a.anchorMax = new Vector2(0f, 1f); a.pivot = new Vector2(0f, 0.5f);
        a.sizeDelta = new Vector2(8f, 0f); a.anchoredPosition = Vector2.zero;

        // 이름·본문은 상자 폭을 따라 늘어나게 (빠른 제작 칸을 피해 상자가 줄어들어도 글자가 안 넘치게)
        nameText = ScreenKit.Text("Name", panel.transform, "", 18f, Color.white, TextAlignmentOptions.Left);
        StretchTop(nameText.rectTransform, 28f, 12f, -10f, 28f);
        nameText.characterSpacing = 4f;

        body = ScreenKit.Text("Body", panel.transform, "", 22f, Color.white, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        StretchTop(body.rectTransform, 28f, 22f, -38f, 52f);

        BuildRadio(panel.transform);
    }

    const float PanelWidth = 820f;
    RectTransform panelRect;

    // 상자 위쪽 기준으로 좌우로 늘어나는 글자 칸 (left/right 여백, top = 위에서 떨어진 거리(음수), height)
    static void StretchTop(RectTransform rt, float left, float right, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(left, top - height);
        rt.offsetMax = new Vector2(-right, top);
    }

    // 방송 전용 장식 (방송이 아닐 때는 꺼 둠)
    void BuildRadio(Transform panel)
    {
        radioDeco = ScreenKit.Stretch(ScreenKit.Rect("Radio", panel));
        radioDeco.SetAsFirstSibling();   // 글자 뒤에

        // TV 주사선: 2픽셀마다 어두운 줄
        if (scanTex == null)
        {
            scanTex = new Texture2D(1, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            scanTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.28f));
            scanTex.SetPixel(0, 1, Color.clear);
            scanTex.Apply();
        }
        var scan = ScreenKit.Raw("Scanlines", radioDeco, scanTex);
        scan.uvRect = new Rect(0f, 0f, 1f, 92f / 2f);

        // 위아래 경고 줄무늬 (가는 띠)
        for (int i = 0; i < 2; i++)
        {
            var bar = ScreenKit.Raw(i == 0 ? "Hazard Top" : "Hazard Bottom", radioDeco, ScreenKit.Hazard());
            var rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0f, i == 0 ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, i == 0 ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, i == 0 ? 0f : 1f);
            rt.sizeDelta = new Vector2(0f, 6f);
            rt.anchoredPosition = Vector2.zero;
            bar.uvRect = new Rect(0f, 0f, 820f / 2f / 8f, 1f);
        }

        // 이름 뒤 빨간 태그
        radioTag = ScreenKit.Box("Tag", radioDeco, ScreenKit.Hex(0xb02a22));
        ScreenKit.Place(radioTag.rectTransform, new Vector2(0f, 1f), new Vector2(180f, 26f), new Vector2(20f, -9f), new Vector2(0f, 1f));

        radioDeco.gameObject.SetActive(false);
    }

    // 한 줄을 보여 주기 시작할 때: 방송이면 장식을 켜고 이름을 태그 안 흰 글씨로
    void SetRadio(bool on, string speaker)
    {
        radioLine = on;
        speakerName = speaker;
        radioDeco.gameObject.SetActive(on);
        if (!on) return;
        nameText.color = Color.white;
        accent.color = ScreenKit.Hex(0xe8a23a);
        nameText.text = "● " + speaker;
        nameText.ForceMeshUpdate();
        radioTag.rectTransform.sizeDelta = new Vector2(nameText.preferredWidth + 18f, 26f);
    }

    // 일시정지(인벤토리, 지도, 보스 등장 연출) 중에는 시간이 흐르지 않음
    float Dt => PauseManager.IsPaused || BossEntranceSequence.IsPlaying || MenuOpen() ? 0f : Time.unscaledDeltaTime;

    // ── 인벤토리(E)·지도(M)가 열려 있으면 자막을 스르르 숨기고, 닫으면 멈췄던 곳부터 이어서 보여 줌 ──
    InventoryUI inventoryUI;
    MapUIManager mapUI;
    float menuShow = 1f;   // 1 = 보임, 0 = 메뉴 때문에 숨김

    bool MenuOpen()
    {
        if (inventoryUI == null) inventoryUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        if (mapUI == null) mapUI = FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        return (inventoryUI != null && inventoryUI.IsInventoryOpen) || (mapUI != null && mapUI.IsMapOpen);
    }

    // 자막이 지금 화면에 실제로 보이는지 (메뉴에 가려 숨긴 동안은 false). TIP 상자가 자막과 겹치지 않게 할 때 사용
    public static bool IsVisibleOnScreen => instance != null && instance.busy && instance.menuShow > 0.01f;

    IEnumerator Run()
    {
        busy = true;
        var book = StoryBook.Get();
        while (queue.Count > 0)
        {
            var line = queue.Dequeue();
            nameText.text = StoryStyle.NameLabel(line.speaker);
            nameText.color = StoryStyle.NameColor(line.speaker);
            accent.color = StoryStyle.NameColor(line.speaker);
            StoryStyle.ApplyBody(body, line, false);
            bool radio = line.speaker == StoryStyle.Radio;
            SetRadio(radio, line.speaker);

            while (fade < 1f) { fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime * 6f); yield return null; }

            int total = body.text.Length;
            for (float shown = 0f; shown < total; )
            {
                shown += Dt * book.charsPerSecond;
                body.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                yield return null;
            }
            body.maxVisibleCharacters = total;

            float hold = line.seconds > 0f ? line.seconds : book.defaultSeconds;
            for (float t = 0f; t < hold; t += Dt) yield return null;
        }
        while (fade > 0f) { fade = Mathf.Max(0f, fade - Time.unscaledDeltaTime * 4f); yield return null; }
        busy = false;
    }

    // 보스 등장 연출 중에는 자막을 숨김
    void Update()
    {
        menuShow = Mathf.MoveTowards(menuShow, MenuOpen() ? 0f : 1f, Time.unscaledDeltaTime * 6f);
        group.alpha = BossEntranceSequence.IsPlaying ? 0f : fade * menuShow;
        QuickCraftSpace.Fit(panelRect, PanelWidth);   // 오른쪽 아래 빠른 제작 칸과 겹치지 않게
        UpdateRadio();
    }

    void UpdateRadio()
    {
        if (!radioLine || !busy || fade <= 0f || Dt <= 0f) return;
        // "●" 점 깜빡임 (0.5초마다)
        blinkTime += Time.unscaledDeltaTime;
        bool dot = Mathf.Repeat(blinkTime, 1f) < 0.5f;
        nameText.text = (dot ? "● " : "<alpha=#00>●<alpha=#FF> ") + speakerName;
    }

    void OnDestroy() { if (instance == this) instance = null; }
}

// ───────────────────────── 클릭 대화창 ─────────────────────────

public class StoryDialogue : MonoBehaviour
{
    TMP_Text nameText, body, hint;
    Image namePlate, nextMark;
    RectTransform nameRect;
    CanvasGroup group;
    public bool Skipped { get; private set; }

    public static StoryDialogue Create(Transform parent)
    {
        var root = ScreenKit.Stretch(ScreenKit.Rect("Dialogue", parent));
        var d = root.gameObject.AddComponent<StoryDialogue>();
        d.group = root.gameObject.AddComponent<CanvasGroup>();
        d.group.alpha = 0f;

        // 화면 폭에 맞춰 늘어나는 대화 상자 (좌우 여백 60)
        var box = ScreenKit.Box("Box", root, ScreenKit.Hex(0x0e0b0b, 0.97f));
        var br = box.rectTransform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 0f); br.pivot = new Vector2(0.5f, 0f);
        br.sizeDelta = new Vector2(-120f, 170f); br.anchoredPosition = new Vector2(0f, 28f);
        var bar = ScreenKit.HazardBar(box.transform, 1040f, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0.5f, 0f));
        bar.rectTransform.anchorMin = new Vector2(0f, 1f); bar.rectTransform.anchorMax = new Vector2(1f, 1f);
        bar.rectTransform.sizeDelta = new Vector2(0f, bar.rectTransform.sizeDelta.y);

        d.namePlate = ScreenKit.Box("Name Plate", box.transform, ScreenKit.Hex(0x1c1412, 0.96f));
        d.nameRect = ScreenKit.Place(d.namePlate.rectTransform, new Vector2(0f, 1f), new Vector2(200f, 40f), new Vector2(36f, 12f), new Vector2(0f, 0f));
        d.nameText = ScreenKit.Text("Name", d.namePlate.transform, "", 22f, Color.white);
        ScreenKit.Stretch(d.nameText.rectTransform);
        d.nameText.characterSpacing = 4f;
        d.nameText.fontStyle = FontStyles.Bold;

        d.body = ScreenKit.Text("Body", box.transform, "", 26f, Color.white, TextAlignmentOptions.TopLeft);
        d.body.textWrappingMode = TextWrappingModes.Normal;
        d.body.lineSpacing = 10f;
        var bodyRect = d.body.rectTransform;
        bodyRect.anchorMin = new Vector2(0f, 1f); bodyRect.anchorMax = new Vector2(1f, 1f); bodyRect.pivot = new Vector2(0.5f, 1f);
        bodyRect.sizeDelta = new Vector2(-80f, 120f); bodyRect.anchoredPosition = new Vector2(0f, -30f);

        d.nextMark = ScreenKit.Box("Next", box.transform, ScreenKit.Hex(0xffb35a));
        ScreenKit.Place(d.nextMark.rectTransform, new Vector2(1f, 0f), new Vector2(12f, 12f), new Vector2(-30f, 22f));

        d.hint = ScreenKit.Text("Hint", root, "클릭 / Space  다음     Esc  건너뛰기", 14f, new Color(1f, 1f, 1f, 0.4f), TextAlignmentOptions.Right);
        ScreenKit.Place(d.hint.rectTransform, new Vector2(1f, 0f), new Vector2(500f, 24f), new Vector2(-140f, 204f), new Vector2(1f, 0f));
        return d;
    }

    static bool NextPressed()
    {
        var kb = Keyboard.current; var mouse = Mouse.current;
        return (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
               (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                               kb.numpadEnterKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame));
    }

    static bool SkipPressed() { var kb = Keyboard.current; return kb != null && kb.escapeKey.wasPressedThisFrame; }

    // 장면을 한 줄씩 보여 줌. onLine은 각 줄이 시작될 때 호출 (연출용).
    public IEnumerator Play(StoryBook.Scene scene, Action<StoryBook.Line> onLine)
    {
        var book = StoryBook.Get();
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) { group.alpha = t / 0.35f; yield return null; }
        group.alpha = 1f;
        if (scene == null || scene.IsEmpty) yield break;

        foreach (var line in scene.lines)
        {
            if (line == null) continue;
            onLine?.Invoke(line);
            bool narration = string.IsNullOrEmpty(line.speaker);
            namePlate.gameObject.SetActive(!narration);
            if (!narration)
            {
                nameText.text = line.speaker;
                nameText.color = StoryStyle.NameColor(line.speaker);
                nameRect.sizeDelta = new Vector2(Mathf.Max(140f, nameText.GetPreferredValues(line.speaker).x + 48f), 40f);
            }
            StoryStyle.ApplyBody(body, line, true);
            nextMark.enabled = false;

            // 글자 출력. 도중에 누르면 문장 전체를 바로 보여 줌.
            int total = body.text.Length;
            float shown = 0f;
            yield return null;
            while (shown < total)
            {
                if (SkipPressed()) { Skipped = true; yield break; }
                if (NextPressed()) break;
                shown += Time.unscaledDeltaTime * book.charsPerSecond;
                body.maxVisibleCharacters = (int)shown;
                yield return null;
            }
            body.maxVisibleCharacters = total;
            yield return null;

            // 다음으로 넘어가기 대기
            while (true)
            {
                nextMark.enabled = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;
                if (SkipPressed()) { Skipped = true; yield break; }
                if (NextPressed()) break;
                yield return null;
            }
        }
    }

    public IEnumerator Hide()
    {
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / 0.3f; yield return null; }
        group.alpha = 0f;
    }
}

// ───────────────────────── 실루엣 픽셀 아트 ─────────────────────────

public static class StoryArt
{
    const int W = 64, H = 96;
    static Texture2D girl;

    // 빛으로 된 소녀의 윤곽. 얼굴은 그리지 않음.
    public static Texture2D GirlSilhouette()
    {
        if (girl != null) return girl;
        var mask = new bool[W, H];
        void Fill(int x, int y) { if (x >= 0 && x < W && y >= 0 && y < H) mask[x, y] = true; }
        const float oy = 4f;

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = x - 31.5f, fy = y - oy, ax = Mathf.Abs(dx);
                // 머리 (정수리 둥글게)
                if (dx * dx + (fy - 69f) * (fy - 69f) <= 8.3f * 8.3f && fy >= 65f) Fill(x, y);
                // 단발 머리: 옆으로 살짝 부푼 볼륨, 끝은 안으로 말림 (목과 어깨 사이에 틈)
                if (fy >= 58f && fy < 69f && ax <= (fy < 60f ? 8.3f : 9.6f - (fy - 60f) * 0.06f)) Fill(x, y);
                // 머리 리본 (오른쪽 위): 매듭 + 양쪽 고리
                if (Mathf.Abs(dx - 9f) <= 1f && Mathf.Abs(fy - 77.5f) <= 1f) Fill(x, y);
                if (Mathf.Abs(dx - 9f) <= 3.5f && Mathf.Abs(fy - 77.5f) <= 0.6f + Mathf.Abs(dx - 9f) * 0.6f) Fill(x, y);
                // 목
                if (ax <= 2f && fy >= 55f && fy <= 59f) Fill(x, y);
                // 원피스: 둥근 어깨 → 가슴 → 허리 → 퍼지는 치마
                if (fy >= 20f && fy <= 56f)
                {
                    float half = fy >= 53f ? 9f - (fy - 53f) * 1.2f
                               : fy >= 45f ? 7.5f
                               : fy >= 40f ? Mathf.Lerp(6f, 7.5f, (fy - 40f) / 5f)
                               : 6f + (40f - fy) * 0.4f;
                    if (ax <= half) Fill(x, y);
                }
                // 팔 (몸 옆으로 살짝 떨어져 내려옴) + 손
                if (fy >= 33f && fy <= 54f && Mathf.Abs(ax - (10f + (54f - fy) * 0.08f)) <= 1.0f) Fill(x, y);
                if (fy >= 30.5f && fy < 33f && Mathf.Abs(ax - 11.7f) <= 1.5f) Fill(x, y);
                // 다리 + 발
                if (fy >= 3f && fy < 20f && Mathf.Abs(ax - 3f) <= 1.2f) Fill(x, y);
                if (fy >= 1f && fy < 3f && Mathf.Abs(ax - 3.6f) <= 1.8f) Fill(x, y);
            }

        // 바깥 거리 (빛 번짐)
        var dist = new int[W, H];
        var q = new Queue<Vector2Int>();
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            { dist[x, y] = mask[x, y] ? 0 : 99; if (mask[x, y]) q.Enqueue(new Vector2Int(x, y)); }
        while (q.Count > 0)
        {
            var p = q.Dequeue();
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var n = p + d;
                if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= H || dist[n.x, n.y] <= dist[p.x, p.y] + 1) continue;
                dist[n.x, n.y] = dist[p.x, p.y] + 1;
                q.Enqueue(n);
            }
        }

        int[,] bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };
        Color core = ScreenKit.Hex(0xfff2d0), low = ScreenKit.Hex(0xffc878), rim = Color.white, glow = ScreenKit.Hex(0xffd890);
        girl = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = Color.clear;
                if (mask[x, y])
                {
                    bool edge = x == 0 || y == 0 || x == W - 1 || y == H - 1 ||
                                !mask[x - 1, y] || !mask[x + 1, y] || !mask[x, y - 1] || !mask[x, y + 1];
                    if (edge) { c = rim; c.a = 1f; }
                    else
                    {
                        // 안쪽은 반투명 빛. 가슴(심장) 쪽이 가장 밝음
                        float heart = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(33.5f, 52f)) / 14f);
                        float t = Mathf.Clamp01(y / (float)H * 0.6f + heart);
                        float step = Mathf.Round((t + (bayer[x & 3, y & 3] / 16f - 0.5f) * 0.25f) * 4f) / 4f;
                        c = Color.Lerp(low, core, step);
                        c.a = Mathf.Lerp(0.5f, 0.92f, step);
                    }
                }
                else if (dist[x, y] <= 7)
                {
                    float k = 1f - dist[x, y] / 8f;
                    if (bayer[x & 3, y & 3] < k * k * 14f) { c = glow; c.a = 0.25f + k * 0.35f; }
                }
                px[y * W + x] = c;
            }
        girl.SetPixels(px);
        girl.Apply();
        return girl;
    }
}

// 탑 위에 켜지는 빛 (트루 엔딩)
public class TowerGlow : MonoBehaviour
{
    SpriteRenderer sr;
    float born, delay;
    static Sprite sprite;

    public static void Attach(Transform tower, float delay)
    {
        if (sprite == null)
        {
            var tex = ScreenKit.Puff();
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 12f);
        }
        var go = new GameObject("Tower Glow");
        go.transform.position = tower.position + Vector3.up * 0.4f;
        var g = go.AddComponent<TowerGlow>();
        g.sr = go.AddComponent<SpriteRenderer>();
        g.sr.sprite = sprite;
        g.sr.sortingOrder = 5000;
        g.sr.color = new Color(1f, 0.85f, 0.5f, 0f);
        g.born = Time.unscaledTime;
        g.delay = delay;
    }

    void Update()
    {
        float t = Time.unscaledTime - born - delay;
        if (t < 0f) return;
        float on = Mathf.Clamp01(t / 0.6f);
        float beat = StoryHeart.Beat(Time.unscaledTime);
        sr.color = new Color(1f, 0.85f, 0.5f, on * (0.45f + beat * 0.35f));
        transform.localScale = Vector3.one * (1.1f + beat * 0.25f);
    }
}

public static class StoryHeart
{
    // 두-근 하는 심장 박동 (0~1)
    public static float Beat(float t, float bpm = 62f)
    {
        float p = Mathf.Repeat(t * bpm / 60f, 1f);
        float a = Mathf.Exp(-Mathf.Pow((p - 0.08f) / 0.05f, 2f));
        float b = Mathf.Exp(-Mathf.Pow((p - 0.28f) / 0.06f, 2f)) * 0.7f;
        return Mathf.Clamp01(a + b);
    }
}
