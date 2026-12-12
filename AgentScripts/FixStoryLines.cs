using UnityEditor;

// StoryBook.asset: 새 시간 진행(낮·밤) / 포탈 습격 보스 방식에 맞게 대사 정리
public static class FixStoryLines
{
    static StoryBook.Line L(string speaker, string text) => new StoryBook.Line(speaker, text);
    const string Radio = "긴급 재난 방송";

    public static string Run()
    {
        var b = AssetDatabase.LoadAssetAtPath<StoryBook>("Assets/Resources/Story/StoryBook.asset");
        Undo.RecordObject(b, "Fix story lines");

        b.howToBody =
            "<color=#ffb35a>WASD</color>   폐허를 누비며 몰려오는 괴물을 피하기\n" +
            "<color=#ffb35a>자재 수집</color>   건물 깊은 곳일수록 귀한 자재\n" +
            "<color=#ffb35a>E</color>   인벤토리를 열어 자재로 타워 제작\n" +
            "<color=#ffb35a>M</color>   맵 열기 — 포탈 위치와 위험도 확인\n" +
            "<color=#ffb35a>F</color>   포탈 구역 진입 — 안정화할 때까지 나갈 수 없다\n" +
            "<color=#ffb35a>마우스 왼쪽</color>   타워 설치 — 타워가 알아서 싸운다\n\n" +
            "포탈을 <color=#7fdcff>안정화</color>할수록 <color=#ff5a3a>마왕</color>이 약해진다. 15분 안에 준비하라!";

        // 2번째 밤: 거인은 이제 공장 포탈 습격에서 나옴 / 3번째 밤: 네크로맨서는 연구소 포탈
        b.nightStart[1] = new StoryBook.Scene(
            L(Radio, "군 병력 일부와 연락 두절. 공장 지구에서 대형 개체 반응이 잡혔습니다."));
        b.nightStart[2] = new StoryBook.Scene(
            L(Radio, "연구소 인근에서... 사망자가 다시 움직인다는 보고가... (치직)"),
            L("나", "탑을 세울 때마다... 누군가 부르는 것 같아."));

        foreach (var boss in b.bosses)
            if (boss.bossName == "외눈박이 거인" && boss.onDefeated?.lines != null)
                foreach (var line in boss.onDefeated.lines)
                    if (line.speaker == Radio)
                        line.text = "대형 개체 쓰러짐 확인. ...생존자가 있습니까? 응답하십시오.";

        foreach (var p in b.portalLines)
        {
            switch (p.zoneName)
            {
                case "경찰서":
                    p.onEnter = new StoryBook.Scene(
                        L(Radio, "경찰서 내부에서 차원 균열 반응. 균열 주변이 봉쇄됩니다."),
                        L("나", "갇혔어... 저 포탈을 닫아야 나갈 수 있겠어."));
                    break;
                case "공장":
                    p.onEnter = new StoryBook.Scene(
                        L(Radio, "공장 지구 균열 반응 증가. 대형 개체가 접근 중입니다."),
                        L("나", "포탈을 부수면... 저 너머에서 뭔가 몰려오겠지."));
                    break;
                case "연구소":
                    p.onEnter = new StoryBook.Scene(
                        L(Radio, "연구소 균열 반응 최대치. 접근하지 마십시오. 반복합니다, 접근하지—"),
                        L("나", "여기가... 시작된 곳이야."));
                    break;
            }
        }

        EditorUtility.SetDirty(b);
        AssetDatabase.SaveAssetIfDirty(b);
        return "ok";
    }
}
