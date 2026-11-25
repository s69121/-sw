using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// WaveSystem의 클리어 / 게임 오버 상태를 감시하다가
//   1) 엔딩 대화(StoryBook의 트루/배드 엔딩, 클릭으로 넘김)를 보여 주고
//   2) 엔딩 화면(EndingScreen)을 띄움.
// WaveSystem 코드는 건드리지 않음. 씬이 로드되면 WaveSystem 오브젝트에 자동으로 붙음.
[DisallowMultipleComponent]
[RequireComponent(typeof(WaveSystem))]
public sealed class EndingWatcher : MonoBehaviour
{
    [Tooltip("전투가 멈춘 뒤 엔딩이 시작되기까지 기다리는 시간(초, 실제 시간)")]
    public float delay = 1.0f;

    private WaveSystem waves;
    private bool started;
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
        if (started || waves == null) return;
        if (!waves.IsCleared && !waves.IsGameOver) return;

        if (endedAt < 0f) endedAt = Time.unscaledTime;
        if (Time.unscaledTime - endedAt < delay) return;

        started = true;
        StartCoroutine(PlayEnding(waves.IsCleared));
    }

    private IEnumerator PlayEnding(bool win)
    {
        StorySubtitles.Clear();
        var book = StoryBook.Get();

        var canvas = ScreenKit.CreateCanvas("Ending Story", 31500);
        Transform root = canvas.transform;

        var shade = ScreenKit.Box("Shade", root, new Color(0f, 0f, 0f, 0f));
        ScreenKit.Stretch(shade.rectTransform);
        shade.raycastTarget = true;                     // 뒤의 게임 UI 클릭 막기

        var girl = ScreenKit.Raw("Silhouette", root, StoryArt.GirlSilhouette());
        ScreenKit.Place(girl.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(64f * 3f, 96f * 3f), new Vector2(0f, 110f));
        girl.color = new Color(1f, 1f, 1f, 0f);

        var flash = ScreenKit.Box("Flash", root, new Color(1f, 1f, 1f, 0f));
        ScreenKit.Stretch(flash.rectTransform);

        var dialogue = StoryDialogue.Create(root);

        var state = new State { win = win, shade = shade, girl = girl, flash = flash, shadeTarget = win ? 0.6f : 0.65f };
        var animator = StartCoroutine(Animate(state));
        yield return dialogue.Play(win ? book.trueEnding : book.badEnding, line => OnLine(line, state));
        yield return dialogue.Hide();

        // 엔딩 화면으로
        StopCoroutine(animator);
        float from = shade.color.a;
        yield return Tween(0.8f, k => shade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, 1f, k)));
        EndingScreen.Show(win);
        yield return new WaitForSecondsRealtime(2.5f);
        Destroy(canvas.gameObject);
    }

    private sealed class State
    {
        public bool win, silhouette, heartStop;
        public Image shade, flash;
        public RawImage girl;
        public float shadeTarget, girlAlpha, flashAlpha, stopAt;
    }

    // 대사마다 지정된 연출을 켬
    private void OnLine(StoryBook.Line line, State s)
    {
        switch (line.effect)
        {
            case StoryBook.Effect.TowersLight:
                int i = 0;
                foreach (Tower t in FindObjectsByType<Tower>(FindObjectsSortMode.None))
                    if (t != null) TowerGlow.Attach(t.transform, (i++ % 12) * 0.18f);
                s.shadeTarget = 0.4f;
                break;
            case StoryBook.Effect.LightsOut:
                s.shadeTarget = 0.85f;
                break;
            case StoryBook.Effect.Flash:
                s.flashAlpha = 1f;
                break;
            case StoryBook.Effect.Silhouette:
                s.silhouette = true;
                break;
            case StoryBook.Effect.HeartStop:
                s.heartStop = true;
                s.stopAt = Time.unscaledTime;
                s.shadeTarget = 0.92f;
                break;
        }
    }

    // 배경 어두워짐, 섬광, 실루엣의 심장 박동을 매 프레임 갱신
    private IEnumerator Animate(State s)
    {
        float shade = 0f;
        while (true)
        {
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
            shade = Mathf.MoveTowards(shade, s.shadeTarget, dt * 0.5f);
            s.shade.color = new Color(0f, 0f, 0f, shade);

            s.flashAlpha = Mathf.MoveTowards(s.flashAlpha, 0f, dt * 0.8f);
            s.flash.color = new Color(1f, 1f, 1f, Mathf.Round(s.flashAlpha * 8f) / 8f);

            float target = s.silhouette ? (s.win ? 1f : 0.6f) : 0f;
            float bpm = 62f;
            if (s.heartStop)
            {
                float k = Mathf.Clamp01((now - s.stopAt) / 4f);
                bpm = Mathf.Lerp(50f, 18f, k);
                target = Mathf.Lerp(0.6f, 0f, k);
            }
            s.girlAlpha = Mathf.MoveTowards(s.girlAlpha, target, dt * 0.6f);
            float beat = StoryHeart.Beat(now, bpm);
            s.girl.color = new Color(1f, 1f, 1f, s.girlAlpha * (0.7f + beat * 0.3f));
            s.girl.rectTransform.localScale = Vector3.one * (1f + beat * 0.02f * s.girlAlpha);
            yield return null;
        }
    }

    private static IEnumerator Tween(float time, System.Action<float> step)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            step(Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        step(1f);
    }
}
