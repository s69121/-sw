using UnityEngine;
using UnityEngine.SceneManagement;

// WaveSystem의 클리어 / 게임 오버 상태를 감시하다가 엔딩 화면(EndingScreen)을 한 번 띄움.
// WaveSystem 코드는 건드리지 않음. 씬이 로드되면 WaveSystem 오브젝트에 자동으로 붙음.
[DisallowMultipleComponent]
[RequireComponent(typeof(WaveSystem))]
public sealed class EndingWatcher : MonoBehaviour
{
    [Tooltip("전투가 멈춘 뒤 엔딩 화면이 뜨기까지 기다리는 시간(초, 실제 시간)")]
    public float delay = 1.0f;

    private WaveSystem waves;
    private bool shown;
    private float endedAt = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (WaveSystem ws in root.GetComponentsInChildren<WaveSystem>(true))
                if (ws.GetComponent<EndingWatcher>() == null)
                    ws.gameObject.AddComponent<EndingWatcher>();
    }

    private void Awake() => waves = GetComponent<WaveSystem>();

    private void Update()
    {
        if (shown || waves == null) return;
        if (!waves.IsCleared && !waves.IsGameOver) return;

        if (endedAt < 0f) endedAt = Time.unscaledTime;
        if (Time.unscaledTime - endedAt < delay) return;

        shown = true;
        EndingScreen.Show(waves.IsCleared);
    }
}
