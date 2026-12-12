using UnityEngine;
using UnityEngine.SceneManagement;

// 스토리 총괄 오브젝트. Hierarchy의 "StoryManager"를 클릭하면
// Inspector에서 모든 대사(StoryBook)를 바로 고칠 수 있음.
//
// 함께 붙어 있는 스크립트
//   - StoryPrologue : 게임 시작 직후 프롤로그 (클릭)
//   - StoryDirector : 전투 중 자동 자막 (밤 시작, 첫 탑, 보스)
//   - EndingWatcher : 클리어 / 게임 오버 시 엔딩 대화 → 엔딩 화면
//   - TutorialGuide : 현재 퀘스트의 TIP 상자 + 튜토리얼 자막
//   - TutorialHighlight : 튜토리얼 중 눌러야 할 UI 칸에 빛나는 테두리 + 화살표
//   - TutorialPickupGlow : 튜토리얼 중 주워야 할 설계도·재료 뒤에 은은한 빛
//
// WaveSystem 코드는 건드리지 않고 상태만 읽음.
// 씬에 StoryManager가 없으면 게임 시작 때 자동으로 만들어짐.
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public sealed class StoryManager : MonoBehaviour
{
    [Tooltip("대사 파일. 비우면 Resources/Story/StoryBook 사용")]
    public StoryBook storyBook;

    public static StoryManager Instance { get; private set; }

    private WaveSystem waves;
    public WaveSystem Waves => waves != null ? waves : (waves = FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include));   // 씬에서 꺼져 있어도 클리어/게임 오버 상태는 읽음

    private void Awake()
    {
        Instance = this;
        if (storyBook == null) storyBook = Resources.Load<StoryBook>("Story/StoryBook");
        StoryBook.Use(storyBook);
        Ensure<StoryPrologue>();
        Ensure<StoryDirector>();
        Ensure<EndingWatcher>();
        Ensure<TutorialGuide>();
        Ensure<TutorialHighlight>();
        Ensure<TutorialPickupGlow>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Ensure<T>() where T : Component
    {
        if (GetComponent<T>() == null) gameObject.AddComponent<T>();
    }

    // ── 씬에 StoryManager가 없으면 자동 생성 (WaveSystem이 있는 게임 씬만) ──
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        bool hasWaves = false;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<StoryManager>(true) != null) return;
            if (root.GetComponentInChildren<WaveSystem>(true) != null) hasWaves = true;
        }
        if (hasWaves) new GameObject("StoryManager").AddComponent<StoryManager>();
    }
}
