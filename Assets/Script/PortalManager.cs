using System.Collections.Generic;
using UnityEngine;

public class PortalManager : MonoBehaviour
{
    [System.Serializable]
    public class Portal
    {
        [InspectorName("포탈 위치")] public Transform anchor;
        [InspectorName("최대 체력"), Min(1)] public float health = 500;
        [InspectorName("출현할 적 (무작위 선택)")] public Enemy[] enemies;
        [InspectorName("파괴 전 적 출현 반경"), Min(0f)]
        [Tooltip("포탈 중심에서 적이 생성될 수 있는 최대 거리(월드 단위). 0이면 중심에서만 출현합니다.")]
        public float spawnRadius = 0.6f;
        [InspectorName("첫 출현 대기 (초)"), Min(0)] public float delay = 5;
        [InspectorName("출현 간격 (초)"), Min(0.1f)] public float interval = 15;
        [InspectorName("한 번에 출현할 수"), Min(1)] public int count = 1;
        [InspectorName("동시 생존 상한"), Min(1)] public int limit = 5;

        private Enemy target;
        public Enemy Target => target;
        private float remaining;
        private readonly List<Enemy> living = new List<Enemy>();

        public void Initialize()
        {
            if (!anchor || !anchor.gameObject.activeSelf) return;
            // Configure the target before Enemy.Awake creates its health bar.
            anchor.gameObject.SetActive(false);
            target = anchor.gameObject.AddComponent<Enemy>();
            target.IsPortal = true;
            target.health = target.maxHealth = health;
            target.moveSpeed = target.attackDamage = 0;
            target.healthBar = new GameObject("HealthBar").transform;
            target.healthBar.SetParent(anchor, false);
            target.healthBar.localPosition = Vector3.up * (1.3f / anchor.lossyScale.y);
            anchor.gameObject.SetActive(true);
            remaining = delay;
        }

        public void Tick(WaveSystem waves)
        {
            if (!target || !target.gameObject.activeInHierarchy || target.health <= 0 || target.CombatEnded ||
                enemies == null || enemies.Length == 0) return;
            // An entered portal runs independently of the regular wave and its cleanup.
            var siege = PortalSiegeManager.Instance;
            bool inSiege = siege && siege.IsDefending(target);
            if (!inSiege && !waves.IsWaveActive) return;
            remaining -= Time.deltaTime;
            if (remaining > 0) return;
            living.RemoveAll(e => !e || e.CombatEnded || e.health <= 0);
            if (living.Count >= limit) return;
            remaining = interval;
            for (int i = 0; i < count && living.Count < limit; i++)
            {
                if (!inSiege && !waves.CanSpawnRegular) break;
                Enemy prefab = null;
                int valid = 0;
                foreach (Enemy candidate in enemies)
                {
                    if (!candidate || candidate.gameObject.scene.IsValid() ||
                        candidate.IsMidBoss || candidate.IsFinalBoss) continue;
                    if (Random.Range(0, ++valid) == 0) prefab = candidate;
                }
                if (!prefab) return;
                Vector3 offset = Random.insideUnitCircle * Mathf.Max(0f, spawnRadius);
                Enemy unit = Object.Instantiate(prefab, anchor.position + offset, Quaternion.identity);
                unit.QuestSourcePrefab = prefab.gameObject;
                unit.SetChaseTarget(waves.playerTarget);
                if (!inSiege) waves.RegisterEnemy(unit);
                living.Add(unit);
            }
        }
    }

    [InspectorName("경찰서")] public Portal police = new Portal();
    [InspectorName("공장")] public Portal factory = new Portal();
    [InspectorName("연구소")] public Portal lab = new Portal();
    private WaveSystem waves;

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        using (new UnityEditor.Handles.DrawingScope(Color.cyan))
        {
            DrawSpawnRadius(police);
            DrawSpawnRadius(factory);
            DrawSpawnRadius(lab);
        }
    }

    private static void DrawSpawnRadius(Portal portal)
    {
        if (portal == null || !portal.anchor || portal.spawnRadius <= 0f) return;
        UnityEditor.Handles.DrawWireDisc(portal.anchor.position, Vector3.forward, portal.spawnRadius);
    }
#endif

    private void Awake()
    {
        waves = FindFirstObjectByType<WaveSystem>(FindObjectsInactive.Include);
        police.Initialize();
        factory.Initialize();
        lab.Initialize();
    }

    private void Update()
    {
        if (!waves || waves.IsGameOver || waves.IsCleared || !waves.playerTarget ||
            BossEntranceSequence.IsPlaying || Time.deltaTime <= 0) return;
        police.Tick(waves);
        factory.Tick(waves);
        lab.Tick(waves);
    }
}
