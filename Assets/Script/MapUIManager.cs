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
    }
}