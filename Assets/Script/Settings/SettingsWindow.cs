
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
public class SettingsWindow : MonoBehaviour
{
    [Header("설정창")]
    public GameObject settingsPanel;

    [Header("씬별 설정")]
    public bool openWithEscape = true;
    public bool pauseGame = false;
    [Header("시작 화면 이동")]
    public string titleSceneName = "StartPage";

    public GameObject returnToTitleButton;

    public MapUIManager mapUIManager;
    public InventoryUI inventoryUI;

    private bool returningToTitle;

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
        // 프롤로그 진행 및 종료 연출 중 ESC 입력 무시
        if (StoryPrologue.IsPauseInputBlocked)
            return;

        // 엔딩 중 ESC는 대사 건너뛰기 / 타이틀로 가기에 쓰이므로 설정창을 열지 않음
        if (EndingWatcher.IsPlaying && !IsOpen)
            return;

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
        else if (CloseGamePanels())
        {
            // E(제작창)·M(지도)이 열려 있으면 ESC는 설정창을 여는 대신 그 창만 닫음
        }
        else if (openWithEscape)
        {
            if (BossEntranceSequence.IsPlaying)
                return;

            OpenSettings();
        }
    }
    public void ReturnToTitle()
    {
        if (returningToTitle)
            return;

        // 씬이 등록되어 있는지 확인
        if (!Application.CanStreamedLevelBeLoaded(titleSceneName))
        {
            Debug.LogError(
                "시작 화면 씬을 찾을 수 없습니다: "
                + titleSceneName);

            return;
        }

        returningToTitle = true;

        // 기존 효과음 설정 저장
        SoundSettings.Save();

        // 지도창 닫기 및 일시정지 해제
        if (mapUIManager != null)
            mapUIManager.CloseMap();

        // 인벤토리창 닫기
        if (inventoryUI != null)
            inventoryUI.CloseInventory();

        // 설정창 닫기 및 일시정지 해제
        CloseSettings();

        // 게임 시간 정상화
        Time.timeScale = 1f;

        // 시작 화면 씬으로 이동
        SceneManager.LoadScene(
            titleSceneName,
            LoadSceneMode.Single);
    }
    // 열려 있는 제작창(인벤토리)·지도를 닫음. 하나라도 닫았으면 true
    private static bool CloseGamePanels()
    {
        bool closed = false;
        MapUIManager map = FindAnyObjectByType<MapUIManager>();
        if (map != null && map.IsMapOpen)
        {
            map.CloseMap();
            closed = true;
        }
        InventoryUI inventory = FindAnyObjectByType<InventoryUI>();
        if (inventory != null && inventory.inventoryPanel != null && inventory.inventoryPanel.activeSelf)
        {
            inventory.CloseInventory();
            closed = true;
        }
        return closed;
    }

    public void OpenSettings()
    {
        // 프롤로그 중 설정창 열기 금지
        if (StoryPrologue.IsPauseInputBlocked || EndingWatcher.IsPlaying)
            return;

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
        if (returnToTitleButton != null)
        {
            bool isTitleScene =
                SceneManager.GetActiveScene().name
                == titleSceneName;

            returnToTitleButton.SetActive(!isTitleScene);
        }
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
