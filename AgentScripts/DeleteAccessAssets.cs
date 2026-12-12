using System.Text;
using UnityEditor;

public static class DeleteAccessAssets
{
    // 경찰서 열쇠 / 공장 발전기(키카드) / 연구소 연구 일지 관련 파일 삭제
    public static string Run()
    {
        string[] paths =
        {
            "Assets/Script/CityAccessProgression.cs",
            "Assets/Script/Story/ResearchJournal.cs",
            "Assets/Resources/CityAccess",
        };
        var sb = new StringBuilder();
        foreach (string p in paths)
            sb.AppendLine($"{p}: {(AssetDatabase.DeleteAsset(p) ? "삭제" : "실패/없음")}");
        return sb.ToString();
    }
}
