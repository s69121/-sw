using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 튜토리얼 이동 제한: 튜토리얼 동안(QuestManager.HoldingWaves = '빠른 설치' 퀘스트를 끝낼 때까지)
// 플레이어가 시작 지점 주변 사각형 안에서만 움직이게 함. 초보자가 멀리 가서 헤매지 않도록.
//   - 바닥에 주황색 점선 경계, 미니맵에도 같은 사각형 표시 (HUDMiniMap이 Active/Area를 읽음)
//   - 경계에 닿으면 더 못 나가고 "튜토리얼을 마치면 더 멀리 갈 수 있어요" 안내
//   - 튜토리얼이 끝나면 "이동 제한 해제!" 알림과 함께 사라짐. '다시 도전' 때도 처음처럼 다시 생김
// 씬에 따로 붙일 필요 없음 (도시 맵이 있는 씬에서 자동 생성). 씬에 직접 붙이면 그걸 사용
[DisallowMultipleComponent]
public sealed class TutorialBoundary : MonoBehaviour
{
    public static bool Active { get; private set; }
    public static Rect Area { get; private set; }

    [Tooltip("시작 지점에서 경계까지 거리 (월드 칸). 시작 지점이 사거리 한가운데라 6이면 사거리+횡단보도+길 2칸 정도")]
    [Min(4f)] public float halfSize = 6f;
    public Color lineColor = new Color(1f, 0.52f, 0.12f, 0.85f);
    public float lineWidth = 0.18f;

    private const float NoticeSeconds = 2.2f;
    private const float UnlockNoticeSeconds = 3f;

    private Transform player;
    private Rigidbody2D body;
    private bool started;
    private LineRenderer line;
    private Material lineMaterial;
    private Texture2D dashTexture;

    private Canvas noticeCanvas;
    private Image noticePlate;
    private TextMeshProUGUI noticeText;
    private float noticeUntil = -1f, noticeLength = 1f, nextBumpNotice;

    // ===================== 자동 생성 =====================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Active = false; Area = default; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { TryCreate(); }

    private static void TryCreate()
    {
        if (FindAnyObjectByType<CityMap>() == null) return;            // 도시 맵이 있는 게임 씬에서만
        if (FindAnyObjectByType<TutorialBoundary>() != null) return;
        new GameObject("TutorialBoundary").AddComponent<TutorialBoundary>();
    }

    private void OnDestroy()
    {
        Active = false;
        if (noticeCanvas != null) Destroy(noticeCanvas.gameObject);
        if (lineMaterial != null) Destroy(lineMaterial);
        if (dashTexture != null) Destroy(dashTexture);
    }

    // ===================== 매 프레임 =====================
    private void Update()
    {
        if (!started)
        {
            player = FindPlayer();
            if (player == null || CityMap.Instance == null) return;
            started = true;
            if (!QuestManager.HoldingWaves) { Destroy(gameObject); return; }   // 튜토리얼이 없는 시작 → 제한 없음
            Begin();
        }

        // 튜토리얼 끝 → 제한 해제
        if (Active && !QuestManager.HoldingWaves)
        {
            Active = false;
            if (line != null) line.enabled = false;
            ShowNotice("이동 제한 해제! 이제 어디든 갈 수 있어요", UnlockNoticeSeconds);
        }

        if (Active && line != null)
        {
            // 천천히 밝아졌다 어두워지는 경계선 + 점선이 흐르는 느낌
            float breathe = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.5f);
            Color c = lineColor; c.a *= Mathf.Lerp(0.55f, 1f, breathe);
            line.startColor = line.endColor = c;
            lineMaterial.mainTextureOffset = new Vector2(-Time.unscaledTime * 0.6f, 0f);
        }

        UpdateNotice();
        if (!Active && noticeUntil < Time.unscaledTime) Destroy(gameObject);   // 해제 알림까지 끝나면 정리
    }

    // 플레이어 이동 처리 뒤에 경계 밖으로 나간 만큼 되돌림
    private void LateUpdate()
    {
        if (!Active || player == null) return;
        Vector2 pos = player.position;
        Rect a = Area;
        Vector2 clamped = new Vector2(Mathf.Clamp(pos.x, a.xMin, a.xMax), Mathf.Clamp(pos.y, a.yMin, a.yMax));
        if (clamped == pos) return;

        player.position = new Vector3(clamped.x, clamped.y, player.position.z);
        if (body != null)
        {
            body.position = clamped;
            Vector2 v = body.linearVelocity;
            if ((pos.x < a.xMin && v.x < 0f) || (pos.x > a.xMax && v.x > 0f)) v.x = 0f;
            if ((pos.y < a.yMin && v.y < 0f) || (pos.y > a.yMax && v.y > 0f)) v.y = 0f;
            body.linearVelocity = v;
        }
        if (Time.unscaledTime >= nextBumpNotice)
        {
            nextBumpNotice = Time.unscaledTime + NoticeSeconds + 1f;
            ShowNotice("튜토리얼을 마치면 더 멀리 갈 수 있어요", NoticeSeconds);
        }
    }

    // ===================== 준비 =====================
    private void Begin()
    {
        body = player.GetComponent<Rigidbody2D>();
        Rect b = CityMap.Instance.Bounds;
        Vector2 c = player.position;
        float xMin = Mathf.Max(b.xMin, c.x - halfSize), xMax = Mathf.Min(b.xMax, c.x + halfSize);
        float yMin = Mathf.Max(b.yMin, c.y - halfSize), yMax = Mathf.Min(b.yMax, c.y + halfSize);
        Area = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        Active = true;
        BuildLine();
    }

    private Transform FindPlayer()
    {
        WaveSystem ws = FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        if (ws != null && ws.playerTarget != null) return ws.playerTarget;
        GameObject go = GameObject.FindWithTag("Player");
        return go != null ? go.transform : null;
    }

    private void BuildLine()
    {
        // 점선 텍스처 (가로로 반복)
        dashTexture = new Texture2D(8, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        for (int x = 0; x < 8; x++) dashTexture.SetPixel(x, 0, x < 5 ? Color.white : Color.clear);
        dashTexture.Apply();
        lineMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = dashTexture };

        line = gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.textureMode = LineTextureMode.Tile;
        line.textureScale = new Vector2(1.2f, 1f);
        line.useWorldSpace = true;
        line.loop = true;
        line.widthMultiplier = lineWidth;
        line.numCornerVertices = 2;
        line.startColor = line.endColor = lineColor;
        Rect a = Area;
        line.positionCount = 4;
        line.SetPositions(new[]
        {
            new Vector3(a.xMin, a.yMin, 0f), new Vector3(a.xMin, a.yMax, 0f),
            new Vector3(a.xMax, a.yMax, 0f), new Vector3(a.xMax, a.yMin, 0f),
        });
        // 바닥 위, 플레이어 바로 아래에 그려지게 플레이어 그림과 같은 정렬 레이어 사용
        SpriteRenderer sr = player.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            line.sortingLayerID = sr.sortingLayerID;
            line.sortingOrder = sr.sortingOrder - 1;
        }
    }

    // ===================== 안내 문구 (화면 위쪽, 웨이브 타이머 아래) =====================
    private void ShowNotice(string message, float seconds)
    {
        if (noticeCanvas == null) BuildNotice();
        noticeText.text = message;
        noticePlate.rectTransform.sizeDelta = new Vector2(noticeText.GetPreferredValues(message).x + 48f, 46f);
        noticeLength = seconds;
        noticeUntil = Time.unscaledTime + seconds;
        noticeCanvas.gameObject.SetActive(true);
    }

    private void UpdateNotice()
    {
        if (noticeCanvas == null || !noticeCanvas.gameObject.activeSelf) return;
        float left = noticeUntil - Time.unscaledTime;
        if (left <= 0f) { noticeCanvas.gameObject.SetActive(false); return; }
        float shown = Mathf.Clamp01((noticeLength - left) / 0.15f) * Mathf.Clamp01(left / 0.4f);   // 빠르게 나타나고 천천히 사라짐
        noticePlate.color = new Color(0.12f, 0.045f, 0.018f, 0.9f * shown);
        noticeText.color = new Color(1f, 0.9f, 0.76f, shown);
        foreach (Transform child in noticePlate.transform)
            if (child.TryGetComponent(out Image bar)) { Color c = bar.color; c.a = shown; bar.color = c; }
    }

    private void BuildNotice()
    {
        noticeCanvas = ScreenKit.CreateCanvas("Tutorial Boundary Notice", 30600);
        noticeCanvas.GetComponent<GraphicRaycaster>().enabled = false;   // 클릭을 막지 않음
        RectTransform root = (RectTransform)noticeCanvas.transform;

        // 웨이브 타이머와 같은 모양: 어두운 갈색 바탕 + 주황 테두리
        noticePlate = ScreenKit.Box("Plate", root, new Color(0.12f, 0.045f, 0.018f, 0.9f));
        ScreenKit.Place(noticePlate.rectTransform, new Vector2(0.5f, 1f), new Vector2(420f, 46f), new Vector2(0f, -128f), new Vector2(0.5f, 1f));
        Edge(noticePlate.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 2f));
        Edge(noticePlate.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f));

        noticeText = ScreenKit.Rect("Text", noticePlate.transform).gameObject.AddComponent<TextMeshProUGUI>();
        ScreenKit.Stretch(noticeText.rectTransform);
        KoreanUIFont.Apply(noticeText);
        noticeText.fontSize = 24f;
        noticeText.fontStyle = FontStyles.Bold;
        noticeText.alignment = TextAlignmentOptions.Center;
        noticeText.raycastTarget = false;
        noticeCanvas.gameObject.SetActive(false);
    }

    private static void Edge(RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 size)
    {
        Image bar = ScreenKit.Box("Edge", parent, new Color(1f, 0.52f, 0.12f, 1f));
        RectTransform rt = bar.rectTransform;
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, aMin.y);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
    }
}
