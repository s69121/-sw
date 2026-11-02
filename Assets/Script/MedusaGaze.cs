using UnityEngine;

// A visible green eye bolt. The tower is stunned only when the bolt reaches it.
public class MedusaGaze : MonoBehaviour
{
    private TowerTargeting target;
    private float duration;
    private float speed;
    private float expires;
    private LineRenderer beam;
    private Material beamMaterial;

    public static void Launch(Vector3 origin, TowerTargeting tower, float duration, float speed, int sortingLayer)
    {
        if (tower == null) return;
        GameObject shot = new GameObject("Medusa Eye Gaze");
        shot.transform.position = origin;
        MedusaGaze gaze = shot.AddComponent<MedusaGaze>();
        gaze.target = tower;
        gaze.duration = duration;
        gaze.speed = Mathf.Max(0.1f, speed);
        gaze.expires = Time.time + 8f;
        gaze.beam = shot.AddComponent<LineRenderer>();
        gaze.beamMaterial = new Material(Shader.Find("Sprites/Default"));
        gaze.beam.sharedMaterial = gaze.beamMaterial;
        gaze.beam.positionCount = 2;
        gaze.beam.useWorldSpace = true;
        gaze.beam.startWidth = 0.04f;
        gaze.beam.endWidth = 0.10f;
        gaze.beam.startColor = new Color(0.1f, 0.8f, 0.25f, 0.3f);
        gaze.beam.endColor = new Color(0.8f, 1f, 0.2f, 1f);
        gaze.beam.sortingLayerID = sortingLayer;
        gaze.beam.sortingOrder = 100;
        gaze.beam.SetPosition(0, origin);
        gaze.beam.SetPosition(1, origin);
    }

    private void Update()
    {
        if (BossEntranceSequence.IsPlaying) return;
        if (target == null || !target.CanReceiveGaze || Time.time >= expires)
        {
            Destroy(gameObject);
            return;
        }
        SpriteRenderer body = target.GetComponentInChildren<SpriteRenderer>();
        Vector3 destination = body != null ? body.bounds.center : target.transform.position;
        Vector3 previous = transform.position;
        transform.position = Vector3.MoveTowards(previous, destination, speed * Time.deltaTime);
        Vector3 direction = (destination - previous).normalized;
        beam.SetPosition(0, transform.position - direction * 0.4f);
        beam.SetPosition(1, transform.position);
        if ((transform.position - destination).sqrMagnitude < 0.0001f)
        {
            target.ApplyStun(duration);
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (beamMaterial != null) Destroy(beamMaterial);
    }
}
