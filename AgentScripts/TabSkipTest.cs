using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class TabSkipTest
{
    public static string Press(bool down)
    {
        var kb = Keyboard.current;
        InputSystem.QueueStateEvent(kb, down ? new KeyboardState(Key.Tab) : new KeyboardState());
        InputSystem.Update();
        return "tab " + (down ? "down" : "up") + " pressed=" + kb.tabKey.isPressed;
    }

    public static string State()
    {
        var qm = QuestManager.Instance;
        var fill = GameObject.Find("Hold Fill");
        return "quest=" + (qm.CurrentQuest != null ? qm.CurrentQuest.title : "-") + " canSkip=" + qm.CanSkipTutorial +
               " fillW=" + (fill ? ((RectTransform)fill.transform).sizeDelta.x.ToString("0") : "none");
    }
}
