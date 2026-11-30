
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class SettingsWindow : MonoBehaviour
{
    [Header("설정창")]
    public GameObject settingsPanel;

    [Header("씬별 설정")]
    public bool openWithEscape = true;
    public bool pauseGame = false;

    public event Action OnClosed;

    private bool ownsPause;
    private int openedFrame;

    public bool IsOpen =>
        settingsPanel != null &&
        settingsPanel.activeSelf;

    private void Awake()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (Time.frameCount == openedFrame)
            return;

        if (IsOpen)
        {
            CloseSettings();
        }
        else if (openWithEscape)
        {
            if (BossEntranceSequence.IsPlaying)
                return;

            OpenSettings();
        }
    }

    public void OpenSettings()
    {
        if (settingsPanel == null || IsOpen)
            return;

        if (pauseGame && BossEntranceSequence.IsPlaying)
            return;

        if (pauseGame && !ownsPause)
        {
            PauseManager.Request(this);
            ownsPause = true;
        }

        openedFrame = Time.frameCount;

        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (!IsOpen)
            return;

        settingsPanel.SetActive(false);

        SoundSettings.Save();

        ReleasePause();

        OnClosed?.Invoke();
    }

    public void ToggleSettings()
    {
        if (IsOpen)
            CloseSettings();
        else
            OpenSettings();
    }

    private void ReleasePause()
    {
        if (!ownsPause)
            return;

        PauseManager.Release(this);
        ownsPause = false;
    }

    private void OnDisable()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        ReleasePause();

        SoundSettings.Save();
    }
}
