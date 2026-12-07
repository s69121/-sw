using System.Collections.Generic;
using UnityEngine;

// 타워 공격 우선순위 (플레이어 둔화탄 = 표적 지시)
//   1) 이미 쏘고 있던 적이 '지시된 적'이면 죽거나 사거리를 벗어날 때까지 계속 쏨 (표적이 휙휙 바뀌지 않게)
//   2) 새로 고를 때는 지시된 적 중 '가장 최근에 맞힌 적'
//   3) 지시된 적이 없으면 지금처럼 타워에서 가장 가까운 적
//   - '지시된 적' = 플레이어 둔화탄에 맞아 파란 원이 떠 있는 적 (둔화가 끝나면 지시도 끝남)
//   - 충격파 타워의 둔화는 지시로 치지 않음
//   - 칼날·충격파 타워는 주변 전체를 공격하므로 이 규칙을 쓰지 않음
public static class TowerTargeting
{
    private struct Mark { public float at; public float until; }

    private static readonly Dictionary<Enemy, Mark> marks = new Dictionary<Enemy, Mark>();
    private static readonly List<Enemy> expired = new List<Enemy>();

    // 타워가 후보를 모을 때 같이 쓰는 목록 (매 프레임 새로 만들지 않게)
    public static readonly List<Enemy> Candidates = new List<Enemy>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        marks.Clear();
        Candidates.Clear();
    }

    // 플레이어 둔화탄이 맞혔을 때 호출
    public static void MarkTarget(Enemy enemy, float duration)
    {
        if (enemy == null || duration <= 0f) return;
        marks[enemy] = new Mark { at = Time.time, until = Time.time + duration };
        if (marks.Count > 64) Cleanup();
    }

    public static bool IsMarked(Enemy enemy) =>
        enemy != null && marks.TryGetValue(enemy, out Mark m) && m.until > Time.time;

    // candidates 중에서 공격할 적을 고름. current = 지금 쏘고 있는 적 (없으면 null)
    public static Enemy Pick(Enemy current, List<Enemy> candidates, Vector2 from)
    {
        if (current != null && IsMarked(current) && candidates.Contains(current)) return current;

        Enemy latest = null, nearest = null;
        float latestAt = float.NegativeInfinity, nearestDistance = float.PositiveInfinity;
        foreach (Enemy enemy in candidates)
        {
            if (enemy == null) continue;
            if (marks.TryGetValue(enemy, out Mark m) && m.until > Time.time && m.at > latestAt)
            {
                latestAt = m.at;
                latest = enemy;
            }
            float distance = ((Vector2)enemy.transform.position - from).sqrMagnitude;
            if (distance < nearestDistance) { nearestDistance = distance; nearest = enemy; }
        }
        return latest != null ? latest : nearest;
    }

    // 사거리 안에 지시된 적이 하나라도 있는지 (에너지 타워가 조준을 바꿀지 판단할 때)
    public static bool AnyMarked(List<Enemy> candidates)
    {
        foreach (Enemy enemy in candidates)
            if (IsMarked(enemy)) return true;
        return false;
    }

    private static void Cleanup()
    {
        expired.Clear();
        foreach (var kv in marks)
            if (kv.Key == null || kv.Value.until <= Time.time) expired.Add(kv.Key);
        foreach (Enemy enemy in expired) marks.Remove(enemy);
    }
}
