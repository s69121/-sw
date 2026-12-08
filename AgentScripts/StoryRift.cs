using UnityEditor;
using UnityEngine;

// 스토리 수정: 마왕은 '하늘'이 아니라 '차원 균열'로 옴 + 코코로는 연구소 지하 냉동 캡슐에서 잠들어 있음
public static class StoryRift
{
    static SerializedObject so;

    static void Set(string path, string value)
    {
        var p = so.FindProperty(path);
        if (p == null) throw new System.Exception("없는 항목: " + path);
        p.stringValue = value;
    }

    // scenePath(예: "trueEnding.lines") 의 index 위치에 줄 하나 끼워 넣기
    static void Insert(string arrayPath, int index, string speaker, string text)
    {
        var arr = so.FindProperty(arrayPath);
        arr.InsertArrayElementAtIndex(index);
        var e = arr.GetArrayElementAtIndex(index);
        e.FindPropertyRelative("speaker").stringValue = speaker;
        e.FindPropertyRelative("text").stringValue = text;
        e.FindPropertyRelative("seconds").floatValue = 0f;
        e.FindPropertyRelative("effect").enumValueIndex = 0;
    }

    public static string Apply()
    {
        var book = Resources.Load<StoryBook>("Story/StoryBook");
        Undo.RecordObject(book, "스토리: 차원 균열 + 냉동 캡슐");
        so = new SerializedObject(book);

        // ── 하늘 → 차원 균열 ──
        Set("titleBroadcasts.Array.data[0]", "[긴급 재난 방송] 도심에 원인 불명의 차원 균열 발생. 시민은 즉시 실내로 대피하십시오.");
        Set("titleBroadcasts.Array.data[1]", "[긴급 재난 방송] 차원 균열에서 정체불명의 생명체가 출현하고 있습니다.");
        Set("prologue.lines.Array.data[2].text", "그리고 그날 밤, 차원이 찢어졌다.");
        Set("nightStart.Array.data[0].lines.Array.data[0].text", "도심에 원인 불명의 차원 균열 발생. 괴생명체가 출현하고 있습니다.");
        Set("nightStart.Array.data[4].lines.Array.data[1].text", "균열이... 점점 벌어진다.");

        // ── 연구 일지: 냉동 캡슐 + 균열이 열린 밤 ──
        Set("journalPages.Array.data[1]",
            "<color=#7a3b1c>7월 3일</color>\n" +
            "코코로를 연구소 지하 냉동 캡슐에 재웠다.\n" +
            "잠든 동안은 심장이 버텨 준다. 그 사이에 신을 만든다.\n" +
            "신이라면 어떤 병이든 고칠 수 있다. 탑의 설계를 마쳤다.");
        Set("journalPages.Array.data[2]",
            "<color=#7a3b1c>날짜 없음</color>\n" +
            "탑을 처음 가동한 밤, 차원에 균열이 열렸다.\n" +
            "그 너머의 무언가가 탑을 노린다. 신은 하나뿐이어야 한다고…\n" +
            "멈출 수 없다. 조금만 더 자고 있으렴, 코코로.");

        // ── 마왕 등장 ──
        Insert("bosses.Array.data[2].onAppear.lines", 0, "마왕", "균열 너머까지 들리더군. 신을 빚는 소리가.");
        Set("bosses.Array.data[2].onAppear.lines.Array.data[2].text",
            "딸을 얼음 상자에 재워 두고, 신을 빚어내려 한 어리석은 인간이 있었지.");

        // ── 트루 엔딩 ──
        Set("trueEnding.lines.Array.data[5].text", "들려. 캡슐 안에서도... 계속 들렸어.");
        Set("trueEnding.lines.Array.data[8].text", "빛이 번지고, 차원의 균열이 천천히 닫힌다.");
        Set("trueEnding.lines.Array.data[10].text", "연구소 지하. 냉동 캡슐의 서리가 천천히 녹는다.");
        Insert("trueEnding.lines", 11, "", "그 안의 아이는, 고르게 숨 쉬고 있었다.");

        // ── 배드 엔딩 ──
        Set("badEnding.lines.Array.data[9].text", "차가운 캡슐 속, 작은 심장 소리가 점점 느려지다가, 멈췄다.");

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(book);
        AssetDatabase.SaveAssetIfDirty(book);
        return "saved " + AssetDatabase.GetAssetPath(book);
    }
}
