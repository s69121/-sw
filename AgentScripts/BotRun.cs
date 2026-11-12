using UnityEditor;
using UnityEngine;

public static class BotRun
{
    public static string Start(int timeScale)
    {
        Application.runInBackground = true;
        var player = GameObject.FindWithTag("Player");
        var bot = player.GetComponent<AutoPlayBot>();
        if (bot == null)
        {
            bot = player.AddComponent<AutoPlayBot>();
            var list = new System.Collections.Generic.List<ItemData>();
            foreach (var guid in AssetDatabase.FindAssets("t:ItemData"))
            {
                var d = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null && d.itemType == ItemType.Tower) list.Add(d);
            }
            bot.towerBlueprints = list.ToArray();
        }
        bot.desiredTimeScale = timeScale;
        Time.timeScale = timeScale;
        return $"bot on, blueprints={bot.towerBlueprints.Length}, timeScale={Time.timeScale}";
    }

    public static string Report()
    {
        var bot = Object.FindAnyObjectByType<AutoPlayBot>();
        return bot != null ? bot.Report() : "no bot";
    }

    public static string Stop()
    {
        Time.timeScale = 1f;
        return "timeScale reset";
    }
}
