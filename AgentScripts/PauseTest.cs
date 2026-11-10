using UnityEngine;

public static class PauseTest
{
    public static string Run()
    {
        object inventory = new object(), boss = new object();
        string r = "";
        void Log(string step) => r += $"{step}: timeScale={Time.timeScale} paused={PauseManager.IsPaused}\n";

        Log("start");
        PauseManager.Request(inventory); Log("inventory open");
        PauseManager.Request(boss);      Log("boss starts");
        PauseManager.Release(inventory); Log("inventory closed (boss still on)");
        PauseManager.Release(boss);      Log("boss ends");
        PauseManager.Request(boss);      Log("boss starts");
        PauseManager.Request(inventory); Log("inventory open");
        PauseManager.Release(boss);      Log("boss ends (inventory still open)");
        PauseManager.Release(inventory); Log("inventory closed");
        Time.timeScale = 1f;
        return r;
    }
}
