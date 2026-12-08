using UnityEngine;

public static class RadioTest
{
    // 밤 n번째 방송을 바로 띄움 (0 = 첫째 밤)
    public static string Play(int night)
    {
        var book = StoryBook.Get();
        StorySubtitles.Play(book.nightStart[night], true);
        return "playing night " + (night + 1);
    }

    public static string Hint()
    {
        var c = GameObject.Find("Tutorial Hint");
        var g = c != null ? c.GetComponentInChildren<CanvasGroup>() : null;
        var map = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        return "paused=" + PauseManager.IsPaused + " map=" + (map != null && map.IsMapOpen) + " quest=" + QuestManager.Instance?.CurrentQuest?.title +
               " subtitle=" + StorySubtitles.IsShowing + " tipAlpha=" + (g != null ? g.alpha.ToString("0.00") : "none");
    }
}
