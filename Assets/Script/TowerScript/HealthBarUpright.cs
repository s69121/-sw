using UnityEngine;

// 타워 몸통이 적을 향해 회전해도 체력바는 회전하지 않고 타워 위치에 똑바로 붙어 있게 함.
// 몸통 오브젝트 자체가 회전하는 타워(철, 미니건, 금, 다이아)의 HealthBar 오브젝트에 붙임.
// 체력 계산과 체력바 줄이기는 기존 TowerHealth가 그대로 담당.
[DisallowMultipleComponent]
public sealed class HealthBarUpright : MonoBehaviour
{
    private void LateUpdate()
    {
        transform.rotation = Quaternion.identity;
        if (transform.parent != null) transform.position = transform.parent.position;
    }
}
