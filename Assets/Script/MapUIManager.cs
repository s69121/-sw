using UnityEngine;

public class MapUIManager : MonoBehaviour
{
    public GameObject mapPanel;

    private bool isMapOpen = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleMap();
        }
    }

    void ToggleMap()
    {
        isMapOpen = !isMapOpen;

        mapPanel.SetActive(isMapOpen);

        // 지도가 열려 있는 동안 게임 일시정지 (닫으면 다시 진행)
        if (isMapOpen) PauseManager.Request(this);
        else PauseManager.Release(this);
    }

    // 지도가 열린 채로 오브젝트가 꺼지거나 씬이 바뀌어도 멈춤이 남지 않게
    void OnDisable()
    {
        PauseManager.Release(this);
    }
}