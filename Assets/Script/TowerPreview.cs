using UnityEngine;
using UnityEngine.InputSystem;

public class TowerPreview : MonoBehaviour
{
    public GameObject towerPrefab;
    private bool canInstall = false;
    void Start()
    {
        StartCoroutine(EnableInstall());
    }

    System.Collections.IEnumerator EnableInstall()
    {
        yield return null;
        canInstall = true;
    }

    void Update()
    {
        if (PauseManager.IsPaused) return;

        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mousePos.z = 0;

        transform.position = mousePos;

        if (canInstall && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Instantiate(towerPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
