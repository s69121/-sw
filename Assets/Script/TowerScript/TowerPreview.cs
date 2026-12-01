using UnityEngine;
using UnityEngine.InputSystem;

public class TowerPreview : MonoBehaviour
{
    public GameObject towerPrefab;
    public Color validColor = new Color(1f, 1f, 1f, 0.7f);
    public Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.7f);

    private bool canInstall = false;
    private SpriteRenderer[] renderers;
    private Color[] originalColors;

    void Start()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) originalColors[i] = renderers[i].color;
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

        // 벽 / 장애물 / 맵 밖 / 다른 타워 근처면 빨갛게 표시하고 설치 불가
        bool valid = TowerPlacementRules.CanPlace(mousePos, out string reason);
        Tint(valid ? validColor : invalidColor);

        if (canInstall && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (!valid)
            {
                Debug.Log("[TowerPreview] " + reason);
                return;
            }
            Instantiate(towerPrefab, transform.position, Quaternion.identity);
            QuestManager.Instance?.RecordTowerPlacement(towerPrefab);
            Destroy(gameObject);
        }
    }

    private void Tint(Color c)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = originalColors[i] * c;
    }
}
