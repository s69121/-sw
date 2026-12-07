using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 튜토리얼 건너뛰기 버튼: 튜토리얼 중(QuestManager.CanSkipTutorial)에만 웨이브 타이머 오른쪽에 보임.
//   - 실수로 누르지 않게 두 번 눌러야 함 (첫 클릭 → "한 번 더 누르면 건너뜀", 3초 안에 다시 클릭)
//   - 건너뛰면 QuestManager.SkipTutorial: '빠른 설치'까지 퀘스트 완료 처리 + 보상 + 시작 지점 아이템 지급
//   - 프롤로그·대화창·일시정지 중에는 숨김
// 씬에 따로 붙일 필요 없음 (도시 맵이 있는 씬에서 자동 생성)
[DisallowMultipleComponent]
public sealed class TutorialSkipButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float ConfirmSeconds = 3f;
    private static readonly Color PlateColor = new Color(0.12f, 0.045f, 0.018f, 0.9f);
    private static readonly Color PlateHover = new Color(0.22f, 0.09f, 0.03f, 0.95f);
    private static readonly Color EdgeColor = new Color(1f, 0.52f, 0.12f, 1f);
    private static readonly Color TextColor = new Color(1f, 0.9f, 0.76f, 1f);
    private static readonly Color ConfirmColor = new Color(1f, 0.82f, 0.4f, 1f);

    private Canvas canvas;
    private Image plate;
    private TextMeshProUGUI label;
    private float confirmUntil = -1f;
    private bool hover;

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
        if (FindAnyObjectByType<CityMap>() == null) return;   // 도시 맵이 있는 게임 씬에서만
        if (FindAnyObjectByType<TutorialSkipButton>(FindObjectsInactive.Include) != null) return;   // 꺼진 캔버스 안에 있어도 찾음
        Build();
    }

    private static void Build()
    {
        Canvas c = ScreenKit.CreateCanvas("Tutorial Skip Button", 30550);
        RectTransform root = (RectTransform)c.transform;

        // 웨이브 타이머(가운데 위, 너비 약 370)의 오른쪽에 같은 높이로
        Image plate = ScreenKit.Box("Skip", root, PlateColor);
        plate.raycastTarget = true;
        ScreenKit.Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(215f, 40f), new Vector2(196f, -14f), new Vector2(0f, 1f));
        Edge(plate.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 2f));
        Edge(plate.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f));

        var label = ScreenKit.Rect("Label", plate.transform).gameObject.AddComponent<TextMeshProUGUI>();
        ScreenKit.Stretch(label.rectTransform);
        KoreanUIFont.Apply(label);
        label.fontSize = 19f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;

        var button = plate.gameObject.AddComponent<TutorialSkipButton>();
        button.canvas = c;
        button.plate = plate;
        button.label = label;
        c.gameObject.SetActive(false);
        // 캔버스가 꺼져 있으면 Update가 안 돌기 때문에, 보이기/숨기기는 따로 붙인 감시자가 맡음
        new GameObject("Tutorial Skip Watcher").AddComponent<Watcher>().button = button;
    }

    private static void Edge(RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 size)
    {
        Image bar = ScreenKit.Box("Edge", parent, EdgeColor);
        RectTransform rt = bar.rectTransform;
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, aMin.y);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
    }

    private static bool ShouldShow()
    {
        QuestManager qm = QuestManager.Instance;
        if (qm == null || !qm.CanSkipTutorial) return false;
        if (Time.timeScale <= 0f || PauseManager.IsPaused || StoryPrologue.IsPlaying) return false;
        if (FindAnyObjectByType<StoryDialogue>() != null) return false;
        // 인벤토리(제작창)·지도가 열려 있으면 그 창 위에 겹치므로 숨김
        if (inventoryUI == null) inventoryUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        if (inventoryUI != null && inventoryUI.IsInventoryOpen) return false;
        if (mapUI == null) mapUI = FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        if (mapUI != null && mapUI.IsMapOpen) return false;
        return true;
    }

    private static InventoryUI inventoryUI;
    private static MapUIManager mapUI;

    private void Update()
    {
        bool confirming = Time.unscaledTime < confirmUntil;
        label.text = confirming ? "한 번 더 누르면 건너뜀" : "튜토리얼 건너뛰기 >>";
        label.color = confirming ? ConfirmColor : TextColor;
        plate.color = hover || confirming ? PlateHover : PlateColor;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        if (Time.unscaledTime < confirmUntil)
        {
            confirmUntil = -1f;
            QuestManager.Instance?.SkipTutorial();
            canvas.gameObject.SetActive(false);
            return;
        }
        confirmUntil = Time.unscaledTime + ConfirmSeconds;
        AudioManager.Instance?.PlayItemPickup();
    }

    public void OnPointerEnter(PointerEventData e) => hover = true;
    public void OnPointerExit(PointerEventData e) => hover = false;

    private void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    // 튜토리얼 중일 때만 버튼 캔버스를 켬. 튜토리얼이 끝나면 둘 다 정리
    private sealed class Watcher : MonoBehaviour
    {
        public TutorialSkipButton button;

        private void Update()
        {
            if (button == null) { Destroy(gameObject); return; }
            QuestManager qm = QuestManager.Instance;
            // 튜토리얼이 끝났으면 (건너뛰었거나 '빠른 설치'까지 마침) 더 볼 일 없음
            if (qm != null && !qm.CanSkipTutorial && !QuestManager.HoldingWaves && Time.timeSinceLevelLoad > 1f)
            {
                Destroy(button.canvas.gameObject);
                Destroy(gameObject);
                return;
            }
            bool show = ShouldShow();
            if (button.canvas.gameObject.activeSelf != show)
            {
                button.canvas.gameObject.SetActive(show);
                if (!show) { button.confirmUntil = -1f; button.hover = false; }
            }
        }

        private void OnDestroy()
        {
            if (button != null && button.canvas != null) Destroy(button.canvas.gameObject);
        }
    }
}
