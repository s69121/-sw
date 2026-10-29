using UnityEngine;

public class WorkSlot : MonoBehaviour
{
    public GameObject currentObject;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (currentObject == null)
        {
            currentObject = other.gameObject;
            other.transform.position = transform.position;

            DragObject dragObject = other.GetComponent<DragObject>();
            if (dragObject != null)
                dragObject.FixObject();
        }
    }
}