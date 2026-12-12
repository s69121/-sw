using System;
using UnityEngine;

// 게임의 모든 스토리 대사를 모아 둔 파일.
// Assets/Resources/Story/StoryBook.asset 을 클릭하면 Inspector에서 대사를 고칠 수 있음.
//   - 이름(speaker)을 비우면 내레이션(가운데 정렬, 기울임)으로 표시
//   - 자동 자막의 표시 시간(seconds)이 0이면 기본 시간을 사용
[CreateAssetMenu(fileName = "StoryBook", menuName = "Story/Story Book")]
public class StoryBook : ScriptableObject
{
    public enum Effect
    {
        [InspectorName("없음")] None,
        [InspectorName("탑에 불이 켜짐")] TowersLight,
        [InspectorName("하얀 섬광 (기억이 돌아옴)")] Flash,
        [InspectorName("소녀 실루엣 등장")] Silhouette,
        [InspectorName("탑이 꺼지며 어두워짐")] LightsOut,
        [InspectorName("심장이 멈춤")] HeartStop,
    }

    [Serializable]
    public class Line
    {
        [Tooltip("말하는 사람. 비우면 내레이션")]
        public string speaker;
        [TextArea(1, 4)] public string text;
        [Tooltip("자동 자막일 때 화면에 머무는 시간(초). 0이면 기본값")]
        [Min(0f)] public float seconds;
        [Tooltip("이 대사가 나올 때 함께 재생할 연출 (엔딩에서만 사용)")]
        public Effect effect;

        public Line() { }
        public Line(string speaker, string text, Effect effect = Effect.None, float seconds = 0f)
        {
            this.speaker = speaker; this.text = text; this.effect = effect; this.seconds = seconds;
        }
    }

    [Serializable]
    public class Scene
    {
        public Line[] lines = new Line[0];
        public bool IsEmpty => lines == null || lines.Length == 0;
        public Scene() { }
        public Scene(params Line[] lines) { this.lines = lines; }
    }

    [Serializable]
    public class BossLines
    {
        [Tooltip("보스 이름 (Enemy의 Display Name과 같아야 함)")]
        public string bossName;
        [Tooltip("보스 등장 연출이 끝난 뒤 (자동 자막)")]
        public Scene onAppear = new Scene();
        [Tooltip("보스가 쓰러졌을 때 (자동 자막)")]
        public Scene onDefeated = new Scene();
    }

    [Serializable]
    public class PortalLines
    {
        [Tooltip("포탈 구역 이름 (QuestManager '포탈 목록'의 구역 이름과 같아야 함)")]
        public string zoneName;
        [Tooltip("그 구역 포탈의 보스가 모두 나타났을 때 (자동 자막). 비우면 각 보스의 '등장' 대사를 차례로 보여 줌")]
        public Scene onAllAppear = new Scene();
        [Tooltip("경계 앞에서 F로 그 구역에 들어갔을 때 (자동 자막). 비우면 없음")]
        public Scene onEnter = new Scene();
    }

    static Line L(string speaker, string text, float seconds = 0f) => new Line(speaker, text, Effect.None, seconds);
    static Line L(string speaker, string text, Effect effect) => new Line(speaker, text, effect);
    const string Radio = "긴급 재난 방송";
    const string Me = "나";

    // ───────────────────────── 설정 ─────────────────────────

    [Header("자동 자막 (전투 중)")]
    [Tooltip("자동 자막 한 줄의 기본 표시 시간(초)")]
    [Min(0.5f)] public float defaultSeconds = 3.2f;
    [Tooltip("글자가 나오는 속도 (초당 글자 수)")]
    [Min(5f)] public float charsPerSecond = 28f;

    // ───────────────────────── 시작 화면 ─────────────────────────

    [Header("시작 화면 (StartPage 씬)")]
    public string titleText = "TOWER MAKER";
    public string titleSubtitle = "폐허 도시  ·  생존 디펜스";
    public string menuStart = "게임 시작";
    public string menuHowTo = "게임 방법";
    public string menuQuit = "종료";
    [Tooltip("오른쪽 아래 조작 안내")]
    public string titleHint = "↑↓ 선택   Enter 결정";

    [Header("시작 화면 - 게임 방법 창")]
    public string howToHeading = "생존 수칙";
    [Tooltip("<color=#ffb35a>글자</color> 처럼 쓰면 색을 바꿀 수 있음")]
    [TextArea(5, 10)]
    public string howToBody =
        "<color=#ffb35a>WASD</color>   폐허를 누비며 몰려오는 괴물을 피하기\n" +
        "<color=#ffb35a>자재 수집</color>   건물 깊은 곳일수록 귀한 자재\n" +
        "<color=#ffb35a>E</color>   인벤토리를 열어 자재로 타워 제작\n" +
        "<color=#ffb35a>M</color>   맵 열기\n" +
        "<color=#ffb35a>마우스 왼쪽</color>   타워 설치 — 타워가 알아서 싸운다\n\n" +
        "밤마다 커지는 무리를 버티고 <color=#ff5a3a>마왕</color>을 쓰러뜨려라!";
    public string howToClose = "아무 키나 눌러 닫기";

    [Header("시작 화면 하단 방송 자막 (반복)")]
    [TextArea(1, 3)]
    public string[] titleBroadcasts =
    {
        "[긴급 재난 방송] 도시 상공에 원인 불명의 균열 발생. 시민은 즉시 실내로 대피하십시오.",
        "[긴급 재난 방송] 균열에서 정체불명의 생명체가 출현하고 있습니다.",
        "[긴급 재난 방송] 도시 북쪽 연구소 인근 접근을 금지합니다.",
        "[긴급 재난 방송] ...이 방송은 자동으로 반복됩니다...",
    };

    // ───────────────────────── 프롤로그 (클릭으로 넘김) ─────────────────────────

    [Header("프롤로그: 게임 시작 직후 검은 화면 (클릭)")]
    [Tooltip("한 번 보면 '다시 도전' 때는 나오지 않음 (게임을 껐다 켜면 다시 나옴)")]
    public Scene prologue = new Scene(
        L("", "이 세계에 신은, 단 하나뿐이다."),
        L("", "그런데 인간은... 두 번째 신을 만들려 했다."),
        L("", "그리고 그날 밤, 하늘이 찢어졌다.", Effect.Flash),
        L(Me, "...여기는... 어디지."),
        L(Me, "아무것도... 기억나지 않아."));

    // ───────────────────────── 게임 중 (자동 자막) ─────────────────────────

    [Header("밤이 시작될 때 (자동 자막) - 1번째 = 첫째 밤")]
    public Scene[] nightStart =
    {
        new Scene(
            L(Radio, "도시 상공에 원인 불명의 균열 발생. 괴생명체가 출현하고 있습니다."),
            L(Radio, "이번 사태와 시 연구소의 '인공 신 계획' 사이의 관련성은 아직 확인되지 않았습니다."),
            L(Radio, "군 병력이 출동 중입니다. 실내에서 기다리십시오.")),
        new Scene(
            L(Radio, "군 병력 일부와 연락 두절. 대형 개체가 도심으로 이동 중입니다.")),
        new Scene(
            L(Radio, "사망자가... 다시 움직인다는 보고가... (치직)"),
            L(Me, "탑을 세울 때마다... 누군가 부르는 것 같아.")),
        new Scene(
            L(Radio, "정부 기능 정지. 이 방송은 자동 송출입니다.")),
        new Scene(
            L(Radio, "...이 방송은 자동으로 반복됩니다... 이 방송은...", 4f),
            L(Me, "하늘이... 붉어진다.")),
    };

    [Header("처음 탑을 세웠을 때 (자동 자막)")]
    public Scene firstTower = new Scene(
        L(Me, "...이상하다. 처음 해 보는 건데."),
        L(Me, "손이... 알고 있어."));

    // ───────────────────────── 튜토리얼 (자동 자막 + 안내 박스) ─────────────────────────

    // 튜토리얼 단계는 QuestManager의 퀘스트로 진행됨. 방법 안내(TIP)는 각 퀘스트의 'TIP 안내' 칸에서 고침.
    // 여기는 그 퀘스트가 시작될 때 나오는 주인공 자막만 모아 둠.
    [Header("튜토리얼 퀘스트 (TIP 상자 + 자막)")]
    [Tooltip("끄면 화면 아래 TIP 상자를 보여 주지 않음 (퀘스트 자체는 그대로 진행)")]
    public bool tutorialEnabled = true;

    [Tooltip("'설계도 획득' 퀘스트가 시작될 때")]
    public Scene tutorialStart = new Scene(
        L(Me, "맨손으로는... 버틸 수 없어."),
        L(Me, "머릿속에 뭔가 떠오른다. 도면... 같은 것."));

    [Tooltip("'제작창 열기' 퀘스트가 시작될 때 (= 처음 설계도를 주운 뒤)")]
    public Scene tutorialFirstBlueprint = new Scene(
        L(Me, "...이 도면, 내 글씨다."),
        L(Me, "내가 그린 거라면... 만들 수 있을지도 몰라."));

    [Tooltip("'지도에서 아이템 확인' 퀘스트가 시작될 때 (= 처음 재료 위치를 표시한 뒤)")]
    public Scene tutorialTracked = new Scene(
        L(Me, "단말기에 신호가 잡힌다... 이 근처인가."));

    [Header("낮·밤 TIP (SurvivalTimeManager 시간 진행, TIP 상자에 잠깐 표시)")]
    [Tooltip("밤이 시작될 때")]
    [TextArea(1, 3)] public string nightTip =
        "<color=#ff6a6a>밤</color>에는 괴물이 몰려오고 이동이 느려집니다. 타워 곁에서 버티세요!";
    [Tooltip("낮이 시작될 때")]
    [TextArea(1, 3)] public string dayTip =
        "<color=#ffb35a>낮</color>입니다. 포탈 구역(경찰서·공장·연구소)에 들어가 <color=#ffb35a>안정화</color>하면 마왕이 약해집니다.";
    [Tooltip("포탈 3곳을 모두 안정화해 마왕 등장 준비가 시작될 때. {0} = 남은 시간(초)")]
    [TextArea(1, 3)] public string finalBossPrepTip =
        "모든 포탈을 안정화했습니다! <color=#ff6a6a>마왕</color>이 {0}초 뒤에 나타납니다. 타워를 지어 두세요.";
    [Tooltip("15분이 끝나 마왕이 나타날 때")]
    [TextArea(1, 3)] public string finalBossTip =
        "<color=#ff6a6a>마왕</color>이 나타났습니다! 안정화하지 못한 포탈만큼 마왕이 강합니다.";
    [Tooltip("마왕이 나타났을 때 아직 안정화하지 못한 포탈이 있으면 위 TIP 뒤에 붙는 문장")]
    [TextArea(1, 3)] public string finalBossClosedTip =
        " 남은 포탈 구역에는 더 이상 들어갈 수 없습니다.";

    [Header("시간 제한 안내 (15분 동안 순서대로 알려 줌)")]
    [Tooltip("튜토리얼이 끝나 시간이 흐르기 시작할 때 방송. {0} = 남은 시간(분), {1} = 전 구역 점거 후 마왕 준비 시간(초, SurvivalTimeManager)")]
    public Scene timerStartRadio = new Scene(
        L(Radio, "마왕 출현까지 {0}분. 그 전에 자재를 모으고 포탈 세 곳을 제거하십시오. 세 곳을 모두 제거하면 {1}초 뒤 마왕이 나타납니다."));
    [Tooltip("시작 방송 뒤 TIP")]
    [TextArea(1, 3)] public string firstGoalTip =
        "<color=#ffb35a>M</color> 지도에서 <color=#ff6a6a>포탈</color> 위치를 확인하세요. 자재를 모으며 가까운 구역부터 안정화하세요.";
    [Tooltip("포탈을 하나 안정화할 때마다 TIP. {0} = 다음 구역, {1} = 남은 시간(분:초)")]
    [TextArea(1, 3)] public string nextGoalTip =
        "다음 목표: <color=#ff6a6a>{0}</color> 포탈 제거 · 마왕 출현까지 <color=#ffb35a>{1}</color>";
    [Tooltip("남은 시간 5분 방송. {0} = 남은 포탈 수")]
    public Scene fiveMinutesRadio = new Scene(
        L(Radio, "마왕 출현까지 5분. 아직 남은 포탈 {0}곳. 마왕이 나타나면 포탈 구역에 들어갈 수 없습니다."));
    [Tooltip("남은 시간 1분 방송. {0} = 남은 포탈 수")]
    public Scene oneMinuteRadio = new Scene(
        L(Radio, "마왕 출현까지 1분. 곧 포탈 구역이 닫힙니다. 타워를 지어 대비하십시오."));

    [Header("(예전) 웨이브 시작 TIP - 시간 진행(SurvivalTimeManager)이 없을 때만 사용")]
    [Tooltip("웨이브 목표 TIP이 떠 있는 시간(초). 그동안은 퀘스트 TIP 대신 보여 줌")]
    [Min(1f)] public float waveTipSeconds = 9f;
    [Tooltip("보스가 없는 웨이브. {0} = 남은 시간(초)")]
    [TextArea(1, 3)] public string waveTipSurvive =
        "이번 밤은 <color=#ffb35a>{0}초 동안 버티면</color> 끝납니다. <color=#ffb35a>설계도</color>가 도시 곳곳에 숨겨져 있어요!";
    [Tooltip("중간 보스 웨이브. {0} = 보스 등장까지 남은 시간(초)")]
    [TextArea(1, 3)] public string waveTipBoss =
        "이번 밤은 <color=#ff6a6a>보스를 쓰러뜨려야</color> 끝납니다. 보스는 {0}초 뒤에 나타납니다. 쓰러뜨리면 <color=#ffb35a>설계도</color>를 얻어요!";
    [Tooltip("마왕 웨이브. {0} = 마왕 등장까지 남은 시간(초)")]
    [TextArea(1, 3)] public string waveTipFinalBoss =
        "마지막 밤. <color=#ff6a6a>마왕을 쓰러뜨려야</color> 끝납니다. 마왕은 {0}초 뒤에 나타납니다.";

    [Header("보스 대사 (자동 자막 / 마왕 등장 대사만 게임을 멈추고 클릭으로 넘김)")]
    public BossLines[] bosses =
    {
        new BossLines
        {
            bossName = "외눈박이 거인",
            onAppear = new Scene(
                L("외눈박이 거인", "그분께서 말씀하셨다..."),
                L("외눈박이 거인", "신을 빚는 탑을... 전부 부숴라...")),
            onDefeated = new Scene(
                L("외눈박이 거인", "그분께서... 그 탑을... 막으라고..."),
                L(Radio, "도심 북부에서 대형 개체 쓰러짐 확인. ...생존자가 있습니까? 응답하십시오.")),
        },
        new BossLines
        {
            bossName = "네크로맨서",
            onAppear = new Scene(
                L("네크로맨서", "기억을 잃고도 탑을 세우는가."),
                L("네크로맨서", "역시 네가... 신을 빚던 자로구나."),
                L("네크로맨서", "신은 단 하나뿐이어야 한다. 그 탑, 여기서 끝내 주마.")),
            onDefeated = new Scene(
                L("네크로맨서", "어리석군... 네가 쌓는 것이 무엇인지 아느냐..."),
                L("네크로맨서", "그것은... 신을 빚는 기계다..."),
                L(Me, "신을... 빚는다고?")),
        },
        new BossLines
        {
            bossName = "마왕",
            onAppear = new Scene(
                L("마왕", "신을 죽인 나조차, 신이 되지 못했다."),
                L("마왕", "그런데 딸 하나를 살리겠다고 신을 빚어내려 한 어리석은 인간이 있었지."),
                L("마왕", "신은 단 하나. 그 탑, 너와 함께 무너뜨려 주마."),
                L(Me, "...딸?")),
        },
    };

    [Header("포탈 보스 등장 대사 (그 구역 보스가 모두 나타났을 때, 자동 자막)")]
    [Tooltip("경찰서(거인)·공장(네크로맨서)처럼 보스가 하나면 비워 두면 위 '보스 대사'의 등장 대사가 나옴")]
    public PortalLines[] portalLines =
    {
        new PortalLines { zoneName = "경찰서" },
        new PortalLines { zoneName = "공장" },
        new PortalLines
        {
            zoneName = "연구소",
            onAllAppear = new Scene(
                L("외눈박이 거인", "왔다... 그분이 말한 자가..."),
                L("네크로맨서", "기다렸다, 신을 빚던 자여. 네 연구소가 네 무덤이 될 것이다."),
                L("외눈박이 거인", "탑도... 너도... 여기서 전부 부순다!"),
                L(Me, "둘이 한꺼번에...?")),
        },
    };

    [Header("포탈 안정화 방송 (n개째 안정화했을 때, 자동 자막)")]
    [Tooltip("위에서부터 1개째, 2개째, 3개째 안정화. QuestManager '안정화 효과 (마왕 약화)' 순서와 맞출 것")]
    public Scene[] stabilizeRadio =
    {
        new Scene(L(Radio, "균열 반응 하나 소멸 확인. 마왕군의 증원 신호가 끊겼습니다.")),
        new Scene(L(Radio, "두 번째 균열 안정화. 마왕의 생명 흡수 반응이 사라지고 있습니다.")),
        new Scene(L(Radio, "모든 균열 안정화 완료! 마왕을 감싸던 방어막이 무너졌습니다.")),
    };

    public PortalLines FindPortal(string zoneName)
    {
        if (portalLines == null || string.IsNullOrEmpty(zoneName)) return null;
        foreach (var p in portalLines) if (p != null && p.zoneName == zoneName) return p;
        return null;
    }

    // ───────────────────────── 엔딩 (클릭으로 넘김) ─────────────────────────

    [Header("트루 엔딩: 마왕을 쓰러뜨렸을 때 (클릭)")]
    public Scene trueEnding = new Scene(
        L("", "마왕이 쓰러졌다. 정적."),
        L("", "도시 곳곳의 탑에 하나씩 불이 켜진다.\n심장 박동처럼, 낮은 울림이 퍼져 나간다.", Effect.TowersLight),
        L("???", "...아빠?"),
        L("", "그 목소리를 듣는 순간, 모든 것이 쏟아져 들어온다.\n하얀 병실. 작은 손. 설계도. 그리고, 그 아이의 이름.", Effect.Flash),
        L("아빠", "...코코로."),
        L("코코로", "들려. 계속 들렸어.", Effect.Silhouette),
        L("코코로", "아빠가 밤마다 탑 쌓는 소리."),
        L("코코로", "아빠. 고마워."),
        L("", "빛이 하늘로 번지고, 균열이 천천히 닫힌다."),
        L("", "새벽. 구조대가 도시에 도착했다."),
        L("", "연구소 지하의 아이는, 고르게 숨 쉬고 있었다."),
        L("", "탑을 세운 사람은, 어디에도 없었다."));

    [Header("배드 엔딩: 플레이어가 쓰러졌을 때 (클릭)")]
    public Scene badEnding = new Scene(
        L("", "몸이 무너진다. 탑들이 하나씩 꺼져 간다.", Effect.LightsOut),
        L("???", "아빠."),
        L("", "그 목소리를 듣는 순간, 기억이 돌아온다.\n하지만, 너무 늦었다.", Effect.Flash),
        L("아빠", "...코코로."),
        L("아빠", "미안해. 미안해, 코코로.\n아빠가... 끝까지 못 지켰어."),
        L("코코로", "괜찮아. 울지 마.", Effect.Silhouette),
        L("아빠", "너를 살리고 싶었어. 그것뿐이었는데..."),
        L("코코로", "알아. 다 들렸어. 아빠가 밤새 탑 쌓는 소리."),
        L("코코로", "...그거면 됐어."),
        L("", "작은 심장 소리가 점점 느려지다가, 멈췄다.", Effect.HeartStop));

    [Header("엔딩 화면 - 클리어")]
    [Tooltip("Resources/UI/GameClearTitle 이미지가 있으면 이미지가 대신 나옴")]
    public string clearTitle = "SURVIVED";
    public string clearSubtitle = "인간은 신을 만들었다.";
    public string clearRetry = "다시 하기";

    [Header("엔딩 화면 - 게임 오버")]
    public string gameOverTitle = "GAME OVER";
    public string gameOverSubtitle = "이 세계의 신은, 마왕 하나뿐이다.";
    public string gameOverRetry = "다시 도전";

    [Header("엔딩 화면 - 공통")]
    public string toTitleButton = "타이틀로";

    // 비어 있으면 기본 글자 사용
    public static string Or(string text, string fallback) => string.IsNullOrEmpty(text) ? fallback : text;

    // ───────────────────────── 불러오기 ─────────────────────────

    static StoryBook cached;

    // StoryManager에 연결된 대사 파일을 사용하도록 지정
    public static void Use(StoryBook book)
    {
        if (book != null) cached = book;
    }

    public static StoryBook Get()
    {
        if (cached != null) return cached;
        cached = Resources.Load<StoryBook>("Story/StoryBook");
        if (cached == null) cached = CreateInstance<StoryBook>();   // 파일이 없으면 기본 대사 사용
        return cached;
    }

    public BossLines FindBoss(string name)
    {
        if (bosses == null || string.IsNullOrEmpty(name)) return null;
        foreach (var b in bosses) if (b != null && b.bossName == name) return b;
        return null;
    }
}
