using UnityEngine;
using UnityEngine.InputSystem;
public class DragObject : MonoBehaviour
{
    public bool dragging;
    bool fixedObject;

    void Update()
    {
        if (BossEntranceSequence.IsPlaying) { dragging = false; return; }
        if (fixedObject)
            return;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        Vector3 mousePos = new Vector3(
            mouseScreenPos.x,
            mouseScreenPos.y,
            -Camera.main.transform.position.z
        );

        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mouseWorldPos = worldPos;

            Collider2D col = Physics2D.OverlapPoint(mouseWorldPos);

            if (col != null && col.gameObject == gameObject)
            {
                dragging = true;
            }
        }

        if (Mouse.current.leftButton.isPressed && dragging)
        {
            transform.position = worldPos;
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            dragging = false;
        }
    }

    public void FixObject()
    {
        fixedObject = true;
        dragging = false;
    }
    /*private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("FixedPoint"))
        {
            transform.position = other.transform.position;
            fixedObject = true;
            dragging = false;
        }
    }*/
}
