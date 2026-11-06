using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CameraDeadZoneFollow : MonoBehaviour
{
    [SerializeField, InspectorName("추적 대상")]
    private Transform target;
    [SerializeField, InspectorName("화면 유격 반경"), Tooltip("화면 중앙 기준 유격 반경. 0.18은 각 방향으로 화면의 18%입니다.")]
    private Vector2 deadZoneHalfSize = new Vector2(0.12f, 0.12f);
    [SerializeField, Min(0.01f), InspectorName("카메라 반응 시간")]
    private float smoothTime = 0.15f;

    private Camera sceneCamera;
    private Vector3 followVelocity;

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 viewport = sceneCamera.WorldToViewportPoint(target.position);
        float x = Mathf.Clamp(viewport.x, 0.5f - deadZoneHalfSize.x, 0.5f + deadZoneHalfSize.x);
        float y = Mathf.Clamp(viewport.y, 0.5f - deadZoneHalfSize.y, 0.5f + deadZoneHalfSize.y);
        if (Mathf.Approximately(x, viewport.x) && Mathf.Approximately(y, viewport.y)) return;

        float depth = Mathf.Abs(target.position.z - transform.position.z);
        Vector3 edge = sceneCamera.ViewportToWorldPoint(new Vector3(x, y, depth));
        Vector3 desired = transform.position + target.position - edge;
        desired.z = transform.position.z;
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref followVelocity, smoothTime);
    }
}
