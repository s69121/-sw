using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 게임 시작 직후 검은 화면에서 프롤로그(StoryBook의 prologue)를 클릭으로 넘기며 보여 줌.
//   - 보는 동안 게임은 일시정지 (PauseManager 사용, 첫 웨이브 타이머도 멈춤)
//   - 한 번 보면 '다시 도전'으로 씬을 다시 불러올 때는 건너뜀
//   - WaveSystem 코드는 건드리지 않음. StoryManager가 자동으로 붙여 줌.
[DisallowMultipleComponent]
public sealed class StoryPrologue : MonoBehaviour
{
    private static bool shown;
    public static bool IsPlaying { get; private set; }


    private static int endedFrame = -1;

    public static bool IsPauseInputBlocked =>
        IsPlaying || Time.frameCount == endedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        shown = false;
        IsPlaying = false;
        endedFrame = -1;
    }

    // 씬이 시작되자마자(첫 프레임 전에) 멈춰야 첫 웨이브 타이머가 흐르지 않음
    private void Awake()
    {
        var book = StoryBook.Get();
        if (shown || book == null || book.prologue == null || book.prologue.IsEmpty) { enabled = false; return; }
        shown = true;
        IsPlaying = true;
        PauseManager.Request(this);
    }

    private void Start()
    {
        if (enabled) StartCoroutine(Play());
    }

    private IEnumerator Play()
    {
        var canvas = ScreenKit.CreateCanvas("Prologue", 31000);
        Transform root = canvas.transform;
        var shade = ScreenKit.Box("Shade", root, Color.black);
        ScreenKit.Stretch(shade.rectTransform);
        shade.raycastTarget = true;                     // 뒤의 게임 클릭 막기
        var flash = ScreenKit.Box("Flash", root, new Color(1f, 1f, 1f, 0f));
        ScreenKit.Stretch(flash.rectTransform);
        var dialogue = StoryDialogue.Create(root);

        float flashAlpha = 0f;
        var flasher = StartCoroutine(Flash(flash, () => flashAlpha, v => flashAlpha = v));
        yield return dialogue.Play(StoryBook.Get().prologue, line =>
        {
            if (line.effect == StoryBook.Effect.Flash) flashAlpha = 1f;
        });
        yield return dialogue.Hide();
        StopCoroutine(flasher);
        flash.color = new Color(1f, 1f, 1f, 0f);

        // 검은 화면이 걷히며 게임 시작
        IsPlaying = false;
        endedFrame = Time.frameCount;
        PauseManager.Release(this);
        for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime)
        {
            shade.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t / 1.2f));
            yield return null;
        }

        Destroy(canvas.gameObject);
    }

    private void OnDestroy() => PauseManager.Release(this);

    private static IEnumerator Flash(Image img, System.Func<float> get, System.Action<float> set)
    {
        while (true)
        {
            float a = Mathf.MoveTowards(get(), 0f, Time.unscaledDeltaTime * 0.8f);
            set(a);
            img.color = new Color(1f, 1f, 1f, Mathf.Round(a * 8f) / 8f);
            yield return null;
        }
    }
}
