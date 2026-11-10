using System.Collections.Generic;
using UnityEngine;

// 게임 일시정지를 한 곳에서 관리.
// 여러 곳(인벤토리, 보스 등장 연출 등)이 동시에 멈춤을 요청할 수 있고,
// 요청한 곳이 하나라도 남아 있으면 멈춤, 모두 해제되면 다시 진행.
// Time.timeScale은 이 클래스만 바꾸도록 할 것.
public static class PauseManager
{
    private static readonly HashSet<object> owners = new HashSet<object>();

    public static bool IsPaused
    {
        get
        {
            Prune();
            return owners.Count > 0;
        }
    }

    // Enter Play Mode에서 Domain Reload가 꺼져 있어도 매번 초기 상태로 시작
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        owners.Clear();
        Time.timeScale = 1f;
    }

    public static void Request(object owner)
    {
        if (owner == null) return;
        owners.Add(owner);
        Apply();
    }

    public static void Release(object owner)
    {
        if (owner == null) return;
        owners.Remove(owner);
        Apply();
    }

    private static void Apply()
    {
        Prune();
        Time.timeScale = owners.Count > 0 ? 0f : 1f;
    }

    // 해제하지 않고 파괴된 오브젝트(씬 전환 등) 때문에 멈춤이 안 풀리는 것을 방지
    private static void Prune()
    {
        owners.RemoveWhere(o => o is Object unityObject && unityObject == null);
    }
}
