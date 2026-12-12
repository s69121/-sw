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
            remaining -= Time.deltaTime;
            if (remaining > 0) return;
            living.RemoveAll(e => !e || e.CombatEnded || e.health <= 0);
            if (living.Count >= limit || !waves.CanSpawnRegular) return;
            remaining = interval;
            for (int i = 0; i < count && living.Count < limit && waves.CanSpawnRegular; i++)
            {
                Enemy prefab = null;
                int valid = 0;
                foreach (Enemy candidate in enemies)
                {
                    if (!candidate || candidate.gameObject.scene.IsValid() ||
                        candidate.IsMidBoss || candidate.IsFinalBoss) continue;
                    if (Random.Range(0, ++valid) == 0) prefab = candidate;
                }
                if (!prefab) return;
                Vector3 offset = Random.insideUnitCircle * 0.6f;
                Enemy unit = Object.Instantiate(prefab, anchor.position + offset, Quaternion.identity);
                unit.QuestSourcePrefab = prefab.gameObject;
                unit.SetChaseTarget(waves.playerTarget);
                waves.RegisterEnemy(unit);
                living.Add(unit);
            }
        }
    }

    [InspectorName("경찰서")] public Portal police = new Portal();
    [InspectorName("공장")] public Portal factory = new Portal();
    [InspectorName("연구소")] public Portal lab = new Portal();
    private WaveSystem waves;

    private void Awake()
    {
        waves = FindFirstObjectByType<WaveSystem>(FindObjectsInactive.Include);
        police.Initialize();
        factory.Initialize();
        lab.Initialize();
    }

    private void Update()
    {
        if (!waves || !waves.IsWaveActive || !waves.playerTarget ||
            BossEntranceSequence.IsPlaying || Time.deltaTime <= 0) return;
        police.Tick(waves);
        factory.Tick(waves);
        lab.Tick(waves);
    }
}
