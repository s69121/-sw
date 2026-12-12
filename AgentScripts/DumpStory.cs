using System.Text;
using UnityEditor;

public static class DumpStory
{
    static void Scene(StringBuilder s, string name, StoryBook.Scene sc)
    {
        s.AppendLine("[" + name + "]");
        if (sc?.lines == null) return;
        foreach (var l in sc.lines) s.AppendLine($"  {l.speaker}: {l.text} ({l.seconds})");
    }

    public static string Run()
    {
        var b = AssetDatabase.LoadAssetAtPath<StoryBook>("Assets/Resources/Story/StoryBook.asset");
        var s = new StringBuilder();
        s.AppendLine("howTo: " + b.howToBody);
        foreach (var t in b.titleBroadcasts) s.AppendLine("broadcast: " + t);
        Scene(s, "prologue", b.prologue);
        for (int i = 0; i < b.nightStart.Length; i++) Scene(s, "night" + (i + 1), b.nightStart[i]);
        Scene(s, "firstTower", b.firstTower);
        s.AppendLine("tipSurvive: " + b.waveTipSurvive);
        s.AppendLine("tipBoss: " + b.waveTipBoss);
        s.AppendLine("tipFinal: " + b.waveTipFinalBoss);
        foreach (var bl in b.bosses) { Scene(s, bl.bossName + " appear", bl.onAppear); Scene(s, bl.bossName + " defeat", bl.onDefeated); }
        foreach (var p in b.portalLines) Scene(s, "portal " + p.zoneName, p.onAllAppear);
        for (int i = 0; i < b.stabilizeRadio.Length; i++) Scene(s, "stabilize" + (i + 1), b.stabilizeRadio[i]);
        Scene(s, "true", b.trueEnding);
        Scene(s, "bad", b.badEnding);
        s.AppendLine("clearSub: " + b.clearSubtitle + " / overSub: " + b.gameOverSubtitle);
        return s.ToString();
    }
}
