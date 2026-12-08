using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Play 모드 전용 확인: 프롤로그 건너뛰기 → 튜토리얼 건너뛰기(설계도 생김 → 빠른 제작 칸 보임) → 방송 자막 재생
public static class QuickCraftLayoutTest
{
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "not playing";
        if (StoryPrologue.IsPlaying)
        {
            // 테스트용: 프롤로그를 강제로 끝냄 (컴포넌트·화면 제거 → 일시정지 해제)
            var p = Object.FindAnyObjectByType<StoryPrologue>();
            typeof(StoryPrologue).GetProperty("IsPlaying").SetValue(null, false);
            if (p != null) Object.Destroy(p);
            var c = GameObject.Find("Prologue");
            if (c != null) Object.Destroy(c);
            await Task.Delay(500);
        }

        var qm = QuestManager.Instance;
        if (qm != null && qm.CanSkipTutorial) qm.SkipTutorial();
        await Task.Delay(1500);

        StorySubtitles.Play(new StoryBook.Scene(new StoryBook.Line
        {
            speaker = "긴급 재난 방송",
            text = "시민 여러분, 지금 즉시 가까운 대피소로 이동해 주십시오. 차원 균열 주변은 매우 위험합니다.",
            seconds = 20f
        }), true);
        await Task.Delay(2500);

        var hud = TowerQuickCraftHUD.VisibleRect;
        return $"prologue={StoryPrologue.IsPlaying} quickCraftVisible={hud != null} subtitle={StorySubtitles.IsShowing}";
    }

    static async Task PressEscape()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Escape));
        await Task.Delay(150);
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        await Task.Delay(300);
    }
}
