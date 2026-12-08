using System.Collections.Generic;
using UnityEngine;

// 튜토리얼 '표적 지시' 연습: 둔화탄 퀘스트(QuestType.SlowShotEnemy)가 튜토리얼 중에 뜨면
// 플레이어가 지은 타워 근처에 움직이지 않는 연습용 고블린을 세워 둠.
//   - 고블린은 걷지도 공격하지도 않음 (추적 대상을 주지 않아서 Enemy가 그대로 서 있음)
//   - 타워가 고블린을 쏨 → 둔화탄으로 맞힌 고블린을 타워가 먼저 쏘는 걸 직접 보게 함
//   - 다 죽으면(퀘스트가 안 끝났으면) 잠시 뒤 다시 나옴. 처치해도 현상금 점수 없음
//   - 퀘스트가 끝나면 남은 고블린은 흐려지며 사라짐
// QuestManager와 같은 오브젝트에 붙여서 고블린 프리팹을 연결해 두면 됨.
[DisallowMultipleComponent]
public sealed class TutorialTargetPractice : MonoBehaviour
{
    [Tooltip("연습용으로 세워 둘 적 (고블린)")]
    public Enemy practicePrefab;
    [Tooltip("한 번에 세워 둘 수"), Min(1)] public int count = 3;
    [Tooltip("체력 배율 (타워가 너무 빨리 잡아 버리지 않게)"), Min(1f)] public float healthMultiplier = 4f;
    [Tooltip("다 죽었을 때 다시 나올 때까지(초)"), Min(0.5f)] public float respawnDelay = 2.5f;

    private static readonly HashSet<Enemy> dummies = new HashSet<Enemy>();
    // 연습용 적인지 (QuestManager가 현상금 점수에서 뺄 때 사용)
    public static bool IsDummy(Enemy enemy) => enemy != null && dummies.Contains(enemy);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { dummies.Clear(); }

    private readonly List<Enemy> alive = new List<Enemy>();
    private bool running;
    private float respawnAt = -1f;

    private void Update()
    {
        QuestDefinition quest = QuestManager.Instance != null ? QuestManager.Instance.CurrentQuest : null;
        bool want = practicePrefab != null && quest != null && quest.type == QuestType.SlowShotEnemy &&
                    QuestManager.HoldingWaves;   // 웨이브가 시작되기 전(튜토리얼 중)에만

        if (!want)
        {
            if (running) Finish();
            return;
        }

        alive.RemoveAll(e => e == null || e.health <= 0f);
        if (!running) { running = true; SpawnMissing(); return; }
        // 죽은 만큼 잠시 뒤 다시 세움 (항상 여러 마리 중에서 골라 맞힐 수 있게)
        if (alive.Count >= count) { respawnAt = -1f; return; }
        if (respawnAt < 0f) respawnAt = Time.time + respawnDelay;
        else if (Time.time >= respawnAt) { respawnAt = -1f; SpawnMissing(); }
    }

    private void OnDisable() { if (running) Finish(); }

    private void Finish()
    {
        running = false;
        respawnAt = -1f;
        foreach (Enemy e in alive)
            if (e != null) e.ClearAtWaveEnd();   // 처치 기록 없이 1초 동안 흐려지며 사라짐
        alive.Clear();
    }

    // ===================== 배치 =====================
    private void SpawnMissing()
    {
        int need = count - alive.Count;
        if (need <= 0) return;
        Transform player = FindPlayer();
        if (player == null) return;
        TowerStat tower = NearestTower(player.position);

        Vector2 center;
        float radius;
        if (tower != null)
        {
            center = tower.transform.position;
            radius = Mathf.Max(0.9f, tower.Range * tower.RangePlus * 0.7f);   // 타워 사거리 안쪽
        }
        else
        {
            center = player.position;   // 타워가 이미 사라졌으면 플레이어 앞에
            radius = 2.5f;
        }

        // 플레이어 반대편부터 고르게 돌며 설 수 있는 자리를 찾음
        Vector2 away = (center - (Vector2)player.position);
        float baseAngle = away.sqrMagnitude > 0.01f ? Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg : 90f;
        var placed = new List<Vector2>();
        foreach (Enemy e in alive) placed.Add(e.transform.position);   // 살아 있는 고블린과 겹치지 않게
        int target = placed.Count + need;
        const int Steps = 24;
        for (int pass = 0; pass < 3 && placed.Count < target; pass++)
        {
            float r = radius * (pass == 0 ? 1f : pass == 1 ? 0.75f : 1.2f);
            for (int i = 0; i < Steps && placed.Count < target; i++)
            {
                // 먼저 360/count 간격으로 고르게, 자리가 안 되면 조금씩(17°) 돌려 가며 다시 시도
                float angle = baseAngle + i * (360f / count) + (i / count) * 17f;
                Vector2 p = center + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * r;
                if (!GoodSpot(p, player.position, tower, placed)) continue;
                placed.Add(p);
            }
        }
        for (int i = target - need; i < placed.Count; i++) Spawn(placed[i]);
    }

    private bool GoodSpot(Vector2 p, Vector2 player, TowerStat tower, List<Vector2> placed)
    {
        if (TutorialBoundary.Active && !TutorialBoundary.Area.Contains(p)) return false;
        if (Vector2.Distance(p, player) < 1.2f) return false;
        foreach (Vector2 q in placed) if (Vector2.Distance(p, q) < 1.1f) return false;
        if (!EnemyNavigator.CanReach(p, player)) return false;   // 벽·소품 위가 아닌 걸을 수 있는 칸
        if (tower != null && !TowerSight.CanSee(tower.transform.position, p)) return false;
        return true;
    }

    private void Spawn(Vector2 p)
    {
        Enemy e = Instantiate(practicePrefab, new Vector3(p.x, p.y, 0f), Quaternion.identity);
        e.name = practicePrefab.name + " (연습)";
        e.maxHealth *= healthMultiplier;
        e.health = e.maxHealth;
        e.QuestSourcePrefab = practicePrefab.gameObject;
        // 추적 대상을 주지 않음 → 걷지도, 플레이어를 때리지도 않고 제자리에 서 있음
        dummies.Add(e);
        alive.Add(e);
    }

    private static TowerStat NearestTower(Vector2 from)
    {
        TowerStat best = null;
        float bestD = float.MaxValue;
        foreach (TowerStat t in FindObjectsByType<TowerStat>())
        {
            if (t == null || !t.isActiveAndEnabled) continue;
            if (t.GetComponent<TowerPreview>() != null || t.GetComponent<BuffTower>() != null) continue;
            TowerHealth h = t.GetComponent<TowerHealth>();
            if (h != null && h.currentHealth <= 0f) continue;
            float d = ((Vector2)t.transform.position - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = t; }
        }
        return best;
    }

    private static Transform FindPlayer()
    {
        GameObject go = GameObject.FindWithTag("Player");
        return go != null ? go.transform : null;
    }
}
