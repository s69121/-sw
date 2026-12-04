using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 시작/엔딩 화면 공용 도구.
// 폐허 도시 실루엣(픽셀 아트)을 코드로 그려서 별도 이미지 없이 맵 분위기를 냄.
// 텍스처 1픽셀 = 화면(1280x720 기준) 4픽셀.
public static class ScreenKit
{
    public const float Ref = 4f;
    public const int ViewW = 320, ViewH = 180;

    public struct Palette
    {
        public Color skyTop, skyMid, horizon, sun;
        public Color far, mid, near;
        public Color rim, window;
        public Color particle, particle2;
        public bool particlesFall;        // true = 재가 떨어짐, false = 불씨가 올라감
    }

    // 해 질 녘 폐허 도시 (시작 화면)
    public static Palette Dusk => new Palette
    {
        skyTop = Hex(0x120d1c), skyMid = Hex(0x3b1d2e), horizon = Hex(0xc4562a), sun = Hex(0xffb35a),
        far = Hex(0x2a1c28), mid = Hex(0x1a1219), near = Hex(0x0c0909),
        rim = Hex(0xe0743a), window = Hex(0xffa040),
        particle = Hex(0xff8a2a), particle2 = Hex(0xffd36a), particlesFall = false,
    };

    // 새벽 (클리어)
    public static Palette Dawn => new Palette
    {
        skyTop = Hex(0x1d2a45), skyMid = Hex(0x56607a), horizon = Hex(0xf2b872), sun = Hex(0xfff0c0),
        far = Hex(0x3a3a4c), mid = Hex(0x23222e), near = Hex(0x111016),
        rim = Hex(0xffd08a), window = Hex(0xffe2a0),
        particle = Hex(0xffe6a8), particle2 = Hex(0xffffff), particlesFall = false,
    };

    // 핏빛 하늘 (게임 오버)
    public static Palette Blood => new Palette
    {
        skyTop = Hex(0x07050a), skyMid = Hex(0x2a080c), horizon = Hex(0x7a1414), sun = Hex(0xb02a1e),
        far = Hex(0x1c0b0e), mid = Hex(0x110709), near = Hex(0x060405),
        rim = Hex(0x8a2418), window = Hex(0xb8361e),
        particle = Hex(0x8a8080), particle2 = Hex(0x4a4446), particlesFall = true,
    };

    public static Color Hex(int rgb, float a = 1f) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

    // ───────────────────────── 텍스처 생성 ─────────────────────────

    static Texture2D NewTex(int w, int h, TextureWrapMode wrap) =>
        new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = wrap,
            hideFlags = HideFlags.DontSave,
        };

    // 하늘: Bayer 디더링 픽셀풍 그라데이션 + 해 + 연기 띠
    public static Texture2D Sky(Palette p, int seed)
    {
        var rng = new System.Random(seed);
        var tex = NewTex(ViewW, ViewH, TextureWrapMode.Clamp);
        var px = new Color[ViewW * ViewH];
        int[,] bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };
        Vector2 sun = new Vector2(ViewW * 0.68f, ViewH * 0.5f);
        const int steps = 7;
        for (int y = 0; y < ViewH; y++)
            for (int x = 0; x < ViewW; x++)
            {
                float t = y / (float)(ViewH - 1);
                float q = t * steps + (bayer[x & 3, y & 3] / 16f - 0.5f);
                float band = Mathf.Clamp01(Mathf.Round(q) / steps);
                Color c = band < 0.45f
                    ? Color.Lerp(p.horizon, p.skyMid, band / 0.45f)
                    : Color.Lerp(p.skyMid, p.skyTop, (band - 0.45f) / 0.55f);
                float d = Vector2.Distance(new Vector2(x, y), sun);
                if (d < 15f) c = p.sun;
                else if (d < 17f) c = Color.Lerp(p.sun, c, 0.5f);
                else if (d < 40f && bayer[x & 3, y & 3] < (40f - d) / 2.5f) c = Color.Lerp(c, p.sun, 0.25f);
                px[y * ViewW + x] = c;
            }
        for (int i = 0; i < 9; i++)
        {
            int cy = 40 + rng.Next(110), cx = rng.Next(ViewW), len = 40 + rng.Next(90);
            Color cc = Color.Lerp(p.skyMid, p.skyTop, 0.5f);
            for (int dx = 0; dx < len; dx++)
            {
                int x = (cx + dx) % ViewW;
                int thick = dx < 6 || dx > len - 6 ? 1 : 2;
                for (int dy = 0; dy < thick; dy++)
                {
                    int y = cy + dy;
                    if (y >= ViewH) continue;
                    bool lit = Vector2.Distance(new Vector2(x, y), sun) < 30f;
                    px[y * ViewW + x] = lit ? Color.Lerp(p.sun, p.horizon, 0.5f) : cc;
                }
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // 무너진 건물 실루엣 한 겹 (가로로 끊김 없이 반복)
    //   depth 0 = 먼 건물, 1 = 중간 건물(창문 불빛), 2 = 가까운 잔해 더미
    public static Texture2D Layer(Palette p, int depth, int seed, int width = 640)
    {
        var rng = new System.Random(seed);
        var tex = NewTex(width, ViewH, TextureWrapMode.Repeat);
        var px = new Color[width * ViewH];
        Color body = depth == 0 ? p.far : depth == 1 ? p.mid : p.near;
        Color rim = Color.Lerp(body, p.rim, depth == 0 ? 0.25f : depth == 1 ? 0.45f : 0.3f);

        void Set(int x, int y, Color c)
        {
            if (y < 0 || y >= ViewH) return;
            x = ((x % width) + width) % width;
            px[y * width + x] = c;
        }
        bool Solid(int x, int y)
        {
            if (y < 0 || y >= ViewH) return false;
            x = ((x % width) + width) % width;
            return px[y * width + x].a > 0f;
        }

        int ground = depth == 0 ? 52 : depth == 1 ? 30 : 14;

        if (depth < 2)
        {
            int x = 0;
            while (x < width)
            {
                int w = depth == 0 ? 10 + rng.Next(22) : 16 + rng.Next(30);
                int h = depth == 0 ? 20 + rng.Next(55) : 16 + rng.Next(48);
                int gap = rng.Next(depth == 0 ? 3 : 6);
                int collapse = rng.Next(3);                       // 0 평평, 1 왼쪽 붕괴, 2 오른쪽 붕괴
                int drop = 6 + rng.Next(Mathf.Max(1, h / 2));
                int[] top = new int[w];
                for (int i = 0; i < w; i++)
                {
                    float f = i / (float)(w - 1);
                    int t = ground + h;
                    if (collapse == 1) t -= (int)(drop * (1f - f));
                    if (collapse == 2) t -= (int)(drop * f);
                    t -= rng.Next(3) == 0 ? rng.Next(4) : 0;
                    top[i] = t;
                }
                for (int i = 0; i < w; i++)
                    for (int y = 0; y < top[i]; y++) Set(x + i, y, body);
                // 삐죽 나온 철근
                int rebars = collapse == 0 ? 0 : 1 + rng.Next(3);
                for (int r = 0; r < rebars; r++)
                {
                    int i = rng.Next(w), len = 2 + rng.Next(5), lean = rng.Next(3) - 1;
                    for (int k = 0; k < len; k++) Set(x + i + (k * lean) / 2, top[i] + k, body);
                }
                // 포격 구멍
                if (rng.Next(3) == 0 && w > 12 && h > 30)
                {
                    int hx = x + 3 + rng.Next(w - 8), hy = ground + 8 + rng.Next(h / 2), hr = 2 + rng.Next(4);
                    for (int dx = -hr; dx <= hr; dx++)
                        for (int dy = -hr; dy <= hr; dy++)
                            if (dx * dx + dy * dy <= hr * hr + rng.Next(3)) Set(hx + dx, hy + dy, Color.clear);
                }
                // 창문
                if (depth == 1)
                {
                    for (int wy = ground + 6; wy < ground + h - 8; wy += 6)
                        for (int wx = x + 3; wx < x + w - 3; wx += 5)
                        {
                            if (!Solid(wx, wy) || !Solid(wx + 1, wy + 2) || wy + 3 > top[Mathf.Clamp(wx - x, 0, w - 1)] - 3) continue;
                            int roll = rng.Next(100);
                            Color wc = roll < 6 ? p.window : roll < 10 ? Color.Lerp(p.window, body, 0.55f) : Color.Lerp(body, Color.black, 0.45f);
                            for (int a = 0; a < 2; a++) for (int b = 0; b < 3; b++) Set(wx + a, wy + b, wc);
                        }
                }
                else
                {
                    for (int wy = ground + 4; wy < ground + h - 6; wy += 5)
                        for (int wx = x + 2; wx < x + w - 2; wx += 4)
                            if (Solid(wx, wy) && rng.Next(100) < 4) Set(wx, wy, Color.Lerp(body, p.window, 0.5f));
                }
                x += w + gap;
            }
            // 크레인 / 굴뚝 / 송전탑
            int landmarks = depth == 0 ? 3 : 2;
            for (int l = 0; l < landmarks; l++)
            {
                int lx = rng.Next(width), kind = rng.Next(3);
                if (kind == 0)
                {
                    int h = 70 + rng.Next(40);
                    for (int y = ground; y < ground + h; y++) { Set(lx, y, body); Set(lx + 1, y, body); if ((y & 3) == 0) Set(lx + 2, y, body); }
                    int arm = 30 + rng.Next(20);
                    for (int i = -8; i < arm; i++) { Set(lx + i, ground + h, body); if ((i & 3) == 0) Set(lx + i, ground + h - 1, body); }
                    int hookLen = 8 + rng.Next(20);
                    for (int k = 0; k < hookLen; k++) Set(lx + arm - 4, ground + h - 1 - k, body);
                }
                else if (kind == 1)
                {
                    int h = 50 + rng.Next(50);
                    for (int y = ground; y < ground + h; y++) for (int i = 0; i < 4; i++) Set(lx + i, y, body);
                }
                else
                {
                    int h = 60 + rng.Next(30);
                    for (int y = 0; y < h; y++)
                    {
                        int half = Mathf.Max(1, (h - y) / 6);
                        Set(lx - half, ground + y, body); Set(lx + half, ground + y, body);
                        if (y % 6 == 0) for (int i = -half; i <= half; i++) Set(lx + i, ground + y, body);
                    }
                    for (int i = -6; i <= 6; i++) Set(lx + i, ground + h - 8, body);
                }
            }
            for (int xx = 0; xx < width; xx++) for (int y = 0; y < ground; y++) Set(xx, y, body);
        }
        else
        {
            // 잔해 언덕 + 부러진 가로등 + 철조망 + 철근 + 콘크리트 블록
            float ph1 = (float)rng.NextDouble() * 10f, ph2 = (float)rng.NextDouble() * 10f;
            int[] hgt = new int[width];
            for (int x = 0; x < width; x++)
            {
                float f = x / (float)width * Mathf.PI * 2f;
                float n = Mathf.Sin(f * 3f + ph1) * 7f + Mathf.Sin(f * 7f + ph2) * 4f + Mathf.Sin(f * 17f) * 2f;
                hgt[x] = ground + (int)n + rng.Next(2);
                for (int y = 0; y < hgt[x]; y++) Set(x, y, body);
            }
            for (int i = 0; i < 10; i++)
            {
                int x = rng.Next(width), baseY = hgt[x] - 1, kind = rng.Next(4);
                if (kind == 0)
                {
                    int h = 22 + rng.Next(14);
                    for (int y = 0; y < h; y++) Set(x, baseY + y, body);
                    int dir = rng.Next(2) == 0 ? -1 : 1;
                    for (int k = 0; k < 6; k++) Set(x + dir * k, baseY + h - k / 2, body);
                }
                else if (kind == 1)
                {
                    int span = 18 + rng.Next(10);
                    for (int s = 0; s < 3; s++)
                    {
                        int px0 = x + s * span;
                        for (int y = 0; y < 14; y++) Set(px0, hgt[((px0 % width) + width) % width] - 1 + y, body);
                        if (s < 2)
                            for (int k = 0; k <= span; k++)
                            {
                                float sag = Mathf.Sin(k / (float)span * Mathf.PI) * 3f;
                                Set(px0 + k, baseY + 12 - (int)sag, body);
                                if ((k & 1) == 0) Set(px0 + k, baseY + 8 - (int)sag, body);
                            }
                    }
                }
                else if (kind == 2)
                {
                    for (int r = 0; r < 4; r++)
                    {
                        int len = 6 + rng.Next(10), lean = rng.Next(5) - 2;
                        for (int k = 0; k < len; k++) Set(x + r * 2 + (k * lean) / 4, baseY + k, body);
                    }
                }
                else
                {
                    int w = 14 + rng.Next(8), h = 6 + rng.Next(4);
                    for (int a = 0; a < w; a++) for (int b = 0; b < h - (a < 2 || a > w - 3 ? 2 : 0); b++) Set(x + a, baseY + b, body);
                }
            }
        }

        // 노을빛 테두리
        var copy = (Color[])px.Clone();
        for (int y = 1; y < ViewH - 1; y++)
            for (int x = 0; x < width; x++)
            {
                if (copy[y * width + x].a <= 0f || copy[y * width + x] != body) continue;
                bool edgeTop = copy[(y + 1) * width + x].a <= 0f;
                bool edgeSide = copy[y * width + (x + 1) % width].a <= 0f;
                if (edgeTop || (edgeSide && depth < 2)) px[y * width + x] = rim;
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static Texture2D puff;
    public static Texture2D Puff()
    {
        if (puff != null) return puff;
        const int s = 12;
        puff = NewTex(s, s, TextureWrapMode.Clamp);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                float a = d < 0.55f ? 1f : d < 0.8f ? 0.6f : d < 1f ? 0.25f : 0f;
                puff.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        puff.Apply();
        return puff;
    }

    // 노랑/검정 경고 줄무늬 (가로 반복)
    public static Texture2D Hazard()
    {
        var tex = NewTex(8, 3, TextureWrapMode.Repeat);
        Color y = Hex(0xe8a23a), k = Hex(0x1a1414);
        for (int py = 0; py < 3; py++)
            for (int px = 0; px < 8; px++)
                tex.SetPixel(px, py, ((px + py) / 4) % 2 == 0 ? y : k);
        tex.Apply();
        return tex;
    }

    // ───────────────────────── UI 생성 도우미 ─────────────────────────

    public static Canvas CreateCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    public static Image Box(string name, Transform parent, Color color)
    {
        var img = Rect(name, parent).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static TMP_Text Text(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var t = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        KoreanUIFont.Apply(t);
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    public static RawImage Raw(string name, Transform parent, Texture tex)
    {
        var raw = Stretch(Rect(name, parent)).gameObject.AddComponent<RawImage>();
        raw.texture = tex;
        raw.raycastTarget = false;
        return raw;
    }

    // 경고 줄무늬 띠 (폭 width, 높이 3px)
    public static RawImage HazardBar(Transform parent, float width, Vector2 anchor, Vector2 pos, Vector2 pivot)
    {
        var r = Raw("Hazard", parent, Hazard());
        Place(r.rectTransform, anchor, new Vector2(width, 3f * Ref), pos, pivot);
        r.uvRect = new Rect(0, 0, width / Ref / 8f, 1f);
        return r;
    }

    // 하늘 + 3겹 실루엣 + 연기 + 불씨/재. 화면비가 달라도 꽉 채움.
    public static RectTransform BuildScene(Transform parent, Palette p, int seed, float scroll = 1f, Texture2D backdrop = null)
    {
        var holder = Stretch(Rect("Background", parent));
        holder.gameObject.AddComponent<RectMask2D>();
        var stage = Rect("Pixel Stage", holder);
        stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
        stage.sizeDelta = new Vector2(ViewW * Ref, ViewH * Ref);
        var fit = stage.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = backdrop != null ? backdrop.width / (float)backdrop.height : ViewW / (float)ViewH;

        if (backdrop != null)
        {
            Raw("Industrial Dusk", stage, backdrop);
        }
        else
        {
            Raw("Sky", stage, Sky(p, seed));
            var far = Raw("Far Ruins", stage, Layer(p, 0, seed + 1));
            var smoke = Stretch(Rect("Smoke", stage));
            var mid = Raw("Mid Ruins", stage, Layer(p, 1, seed + 2));
            var near = Raw("Near Rubble", stage, Layer(p, 2, seed + 3));
            var drift = stage.gameObject.AddComponent<ParallaxDrift>();
            drift.Add(far, 1.2f * scroll);
            drift.Add(mid, 3f * scroll);
            drift.Add(near, 7f * scroll);

            var plumes = smoke.gameObject.AddComponent<SmokePlumes>();
            plumes.color = Color.Lerp(p.mid, p.skyMid, 0.5f);
            plumes.glow = p.rim;
            plumes.seed = seed;
        }

        var fx = Stretch(Rect("Particles", stage));
        var parts = fx.gameObject.AddComponent<DriftParticles>();
        parts.colorA = p.particle;
        parts.colorB = p.particle2;
        parts.fall = p.particlesFall;
        return holder;
    }

    // 위아래 어두운 비네팅 (픽셀 단계)
    public static void Vignette(Transform parent, float strength)
    {
        var tex = NewTex(1, 32, TextureWrapMode.Clamp);
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < 32; y++)
        {
            float t = Mathf.Abs(y / 31f - 0.5f) * 2f;
            float a = t < 0.55f ? 0f : Mathf.Round((t - 0.55f) / 0.45f * 4f) / 4f * strength;
            tex.SetPixel(0, y, new Color(0, 0, 0, a));
        }
        tex.Apply();
        Raw("Vignette", parent, tex);
    }
}

// 실루엣 레이어를 1px 단위로 천천히 흘림 (가까울수록 빠름)
public class ParallaxDrift : MonoBehaviour
{
    readonly List<(RawImage img, float speed)> layers = new List<(RawImage, float)>();
    public void Add(RawImage img, float pxPerSec)
    {
        img.uvRect = new Rect(0f, 0f, ScreenKit.ViewW / (float)img.texture.width, 1f);
        layers.Add((img, pxPerSec));
    }
    void Update()
    {
        float t = Time.unscaledTime;
        foreach (var (img, speed) in layers)
        {
            if (img == null) continue;
            var r = img.uvRect; r.x = Mathf.Floor(t * speed) / img.texture.width; img.uvRect = r;
        }
    }
}

// 폐허에서 피어오르는 연기 기둥
public class SmokePlumes : MonoBehaviour
{
    public Color color = Color.gray, glow = Color.red;
    public int seed;
    class Puff { public RectTransform rt; public Image img; public float age, life, size, sway; public Vector2 origin; }
    readonly List<Puff> puffs = new List<Puff>();
    Vector2[] sources;
    float timer;
    Sprite sprite;
    System.Random rng;

    void Start()
    {
        rng = new System.Random(seed);
        var tex = ScreenKit.Puff();
        sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        float w = ScreenKit.ViewW * ScreenKit.Ref;
        sources = new[] { new Vector2(-w * 0.3f, -40f), new Vector2(w * 0.12f, -90f), new Vector2(w * 0.41f, -60f) };
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        timer -= dt;
        if (timer <= 0f) { timer = 0.18f; foreach (var s in sources) Spawn(s); }
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            var p = puffs[i];
            p.age += dt;
            float k = p.age / p.life;
            if (k >= 1f) { Destroy(p.rt.gameObject); puffs.RemoveAt(i); continue; }
            Vector2 pos = p.origin + new Vector2(k * 140f + Mathf.Sin(p.age * 1.3f + p.sway) * 10f, k * 260f);
            p.rt.anchoredPosition = new Vector2(Mathf.Round(pos.x / ScreenKit.Ref), Mathf.Round(pos.y / ScreenKit.Ref)) * ScreenKit.Ref;
            float size = Mathf.Round(Mathf.Lerp(p.size, p.size * 3.2f, k) / ScreenKit.Ref) * ScreenKit.Ref;
            p.rt.sizeDelta = new Vector2(size, size);
            Color c = Color.Lerp(Color.Lerp(glow, color, 0.6f), color, Mathf.Clamp01(k * 4f));
            c.a = (k < 0.1f ? k / 0.1f : 1f - k) * 0.55f;
            p.img.color = c;
        }
    }

    void Spawn(Vector2 origin)
    {
        var img = ScreenKit.Box("Puff", transform, color);
        img.sprite = sprite;
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        puffs.Add(new Puff
        {
            rt = img.rectTransform, img = img, life = 6f + (float)rng.NextDouble() * 3f,
            size = 24f + (float)rng.NextDouble() * 16f, sway = (float)rng.NextDouble() * 6f,
            origin = origin + new Vector2((float)rng.NextDouble() * 16f - 8f, 0f),
        });
    }
}

// 떠다니는 불씨(위로) 또는 재(아래로)
public class DriftParticles : MonoBehaviour
{
    public Color colorA = Color.yellow, colorB = Color.white;
    public bool fall;
    public int count = 46;
    class P { public RectTransform rt; public Image img; public Vector2 pos, vel; public float phase, flicker; }
    readonly List<P> ps = new List<P>();

    void Start()
    {
        for (int i = 0; i < count; i++)
        {
            var img = ScreenKit.Box("Mote", transform, colorA);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            float s = UnityEngine.Random.value < 0.25f ? ScreenKit.Ref * 2f : ScreenKit.Ref;
            img.rectTransform.sizeDelta = new Vector2(s, s);
            var p = new P { rt = img.rectTransform, img = img };
            Respawn(p, true);
            ps.Add(p);
        }
    }

    void Respawn(P p, bool anywhere)
    {
        float hw = ScreenKit.ViewW * ScreenKit.Ref / 2f, hh = ScreenKit.ViewH * ScreenKit.Ref / 2f;
        float y = anywhere ? UnityEngine.Random.Range(-hh, hh) : (fall ? hh + 10f : -hh - 10f);
        p.pos = new Vector2(UnityEngine.Random.Range(-hw, hw), y);
        float speed = UnityEngine.Random.Range(18f, 55f);
        p.vel = new Vector2(UnityEngine.Random.Range(8f, 30f), fall ? -speed : speed);
        p.phase = UnityEngine.Random.value * 10f;
        p.flicker = UnityEngine.Random.Range(4f, 11f);
        p.img.color = UnityEngine.Random.value < 0.4f ? colorB : colorA;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
        float hw = ScreenKit.ViewW * ScreenKit.Ref / 2f, hh = ScreenKit.ViewH * ScreenKit.Ref / 2f;
        foreach (var p in ps)
        {
            p.pos += (p.vel + new Vector2(Mathf.Sin(t * 1.7f + p.phase) * 14f, 0f)) * dt;
            if (p.pos.y > hh + 12f || p.pos.y < -hh - 12f || p.pos.x > hw + 12f) Respawn(p, false);
            p.rt.anchoredPosition = new Vector2(Mathf.Round(p.pos.x / ScreenKit.Ref), Mathf.Round(p.pos.y / ScreenKit.Ref)) * ScreenKit.Ref;
            var c = p.img.color;
            c.a = fall ? 0.75f : (Mathf.Sin(t * p.flicker + p.phase) > -0.3f ? 1f : 0.35f);
            p.img.color = c;
        }
    }
}

// 금속 패널 + 주황 포인트 메뉴 버튼
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public Action onClick;
    public MenuList list;
    public int index;
    Image panel, accent;
    TMP_Text label, arrow;
    RectTransform content;
    bool selected;
    float anim;

    public static MenuButton Create(Transform parent, string text, Vector2 size)
    {
        var root = ScreenKit.Rect("Button " + text, parent);
        root.sizeDelta = size;
        root.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);   // 클릭 영역
        var btn = root.gameObject.AddComponent<MenuButton>();

        btn.content = ScreenKit.Stretch(ScreenKit.Rect("Content", root));
        btn.panel = ScreenKit.Box("Panel", btn.content, ScreenKit.Hex(0x120e0e, 0.82f));
        ScreenKit.Stretch(btn.panel.rectTransform);
        var edge = ScreenKit.Box("Edge", btn.panel.transform, ScreenKit.Hex(0x3a2e2a));
        edge.rectTransform.anchorMin = new Vector2(0f, 1f); edge.rectTransform.anchorMax = new Vector2(1f, 1f);
        edge.rectTransform.pivot = new Vector2(0.5f, 1f);
        edge.rectTransform.sizeDelta = new Vector2(0f, 4f); edge.rectTransform.anchoredPosition = Vector2.zero;

        btn.accent = ScreenKit.Box("Accent", btn.content, ScreenKit.Hex(0xe0743a));
        var a = btn.accent.rectTransform;
        a.anchorMin = new Vector2(0f, 0f); a.anchorMax = new Vector2(0f, 1f); a.pivot = new Vector2(0f, 0.5f);
        a.sizeDelta = new Vector2(8f, 0f); a.anchoredPosition = Vector2.zero;

        btn.arrow = ScreenKit.Text("Arrow", btn.content, ">", 22f, ScreenKit.Hex(0xffb35a), TextAlignmentOptions.Left);
        ScreenKit.Place(btn.arrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, size.y), new Vector2(24f, 0f), new Vector2(0f, 0.5f));
        btn.arrow.fontStyle = FontStyles.Bold;

        btn.label = ScreenKit.Text("Label", btn.content, text, 26f, ScreenKit.Hex(0xd8cfc4), TextAlignmentOptions.Left);
        ScreenKit.Place(btn.label.rectTransform, new Vector2(0f, 0.5f), new Vector2(size.x - 60f, size.y), new Vector2(52f, 0f), new Vector2(0f, 0.5f));
        btn.label.characterSpacing = 6f;
        return btn;
    }

    public void SetSelected(bool on) => selected = on;

    void Update()
    {
        anim = Mathf.MoveTowards(anim, selected ? 1f : 0f, Time.unscaledDeltaTime * 7f);
        float e = Mathf.SmoothStep(0f, 1f, anim);
        content.anchoredPosition = new Vector2(Mathf.Round(e * 4f) * 4f, 0f);
        accent.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(8f, 14f, e), 0f);
        panel.color = Color.Lerp(ScreenKit.Hex(0x120e0e, 0.78f), ScreenKit.Hex(0x2a1810, 0.92f), e);
        label.color = Color.Lerp(ScreenKit.Hex(0xb8ada2), ScreenKit.Hex(0xffc46a), e);
        var ac = arrow.color; ac.a = e * (Mathf.Sin(Time.unscaledTime * 8f) > -0.4f ? 1f : 0.4f); arrow.color = ac;
    }

    public void OnPointerEnter(PointerEventData _) { if (list != null && list.Interactable) list.Select(index); }
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && list != null && list.Interactable) onClick?.Invoke();
    }
}

// 버튼 묶음 (마우스 + ↑↓/WS + Enter/Space)
public class MenuList : MonoBehaviour
{
    readonly List<MenuButton> buttons = new List<MenuButton>();
    public int Selected { get; private set; }
    public bool Interactable = true;

    public MenuButton Add(string text, Vector2 size, Action onClick)
    {
        var b = MenuButton.Create(transform, text, size);
        b.onClick = onClick; b.list = this; b.index = buttons.Count;
        buttons.Add(b);
        Select(0);
        return b;
    }

    public void Select(int i)
    {
        if (buttons.Count == 0) return;
        Selected = (i % buttons.Count + buttons.Count) % buttons.Count;
        for (int k = 0; k < buttons.Count; k++) buttons[k].SetSelected(k == Selected);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (!Interactable || kb == null) return;
        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Select(Selected - 1);
        if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Select(Selected + 1);
        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            buttons[Selected].onClick?.Invoke();
    }
}

// 검정 페이드 (8단계 픽셀풍)
public class ScreenFader : MonoBehaviour
{
    Image img;
    public static ScreenFader Create(Transform canvas, float startAlpha)
    {
        var img = ScreenKit.Box("Fader", canvas, new Color(0, 0, 0, startAlpha));
        ScreenKit.Stretch(img.rectTransform);
        img.raycastTarget = startAlpha > 0.01f;
        var f = img.gameObject.AddComponent<ScreenFader>();
        f.img = img;
        return f;
    }
    public System.Collections.IEnumerator Fade(float from, float to, float time)
    {
        img.raycastTarget = true;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float a = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            img.color = new Color(0, 0, 0, Mathf.Round(a * 8f) / 8f);
            yield return null;
        }
        img.color = new Color(0, 0, 0, to);
        img.raycastTarget = to > 0.01f;
    }
}
