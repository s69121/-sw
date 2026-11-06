using UnityEngine;
using UnityEngine.InputSystem;

public class Tower : MonoBehaviour
{
    public float attackRange = 3f;

    public bool dragging = false;
    private Camera cam;

    [SerializeField]
    private GameObject range;
    private bool combatEnded;
    public void StopForVictory()
    {
        combatEnded = true;
        dragging = false;
        if (range != null) range.SetActive(false);
    }

    void Start()
    {
        cam = Camera.main;
        range.SetActive(false);
    }

    void Update()
    {
        if (BossEntranceSequence.IsPlaying || !dragging)
            return;

        Vector3 mousePos = Mouse.current.position.ReadValue();
        mousePos.z = -cam.transform.position.z;

        Vector3 worldPos = cam.ScreenToWorldPoint(mousePos);
        worldPos.z = transform.position.z;

        transform.position = worldPos;
    }

    void OnMouseDown()
    {
        if (combatEnded || BossEntranceSequence.IsPlaying) return;
        dragging = !dragging;
        range.SetActive(dragging);
    }
}
