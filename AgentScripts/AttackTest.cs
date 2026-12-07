using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class AttackTest
{
    static PlayerAttack PA => Object.FindAnyObjectByType<PlayerAttack>();

    static string Reasons()
    {
        var sb = new StringBuilder();
        sb.Append($"paused={PauseManager.IsPaused} ts={Time.timeScale} prologue={StoryPrologue.IsPlaying} boss={BossEntranceSequence.IsPlaying} ");
        sb.Append($"dialogue={Object.FindAnyObjectByType<StoryDialogue>() != null} preview={Object.FindAnyObjectByType<TowerPreview>() != null} ");
        var es = UnityEngine.EventSystems.EventSystem.current;
        sb.Append($"overUI={(es != null && es.IsPointerOverGameObject())} ");
        return sb.ToString();
    }

    public static string State() => $"blocked={PA.IsBlocked()} | {Reasons()}";

    // 프롤로그로 멈춘 것만 풀어줌 (테스트용)
    public static string SkipPrologue()
    {
        var f = typeof(PauseManager).GetField("owners", BindingFlags.NonPublic | BindingFlags.Static);
        var set = (HashSet<object>)f.GetValue(null);
        string names = string.Join(",", set.Select(o => o.GetType().Name));
        foreach (var o in set.ToArray()) if (o is StoryPrologue p) { p.StopAllCoroutines(); set.Remove(o); }
        foreach (var d in Object.FindObjectsByType<StoryDialogue>()) Object.Destroy(d.transform.root.gameObject);
        typeof(StoryPrologue).GetProperty("IsPlaying").SetValue(null, false);
        Time.timeScale = 1f;
        var hp = Object.FindAnyObjectByType<PlayerHealth>();
        var mf = typeof(PlayerHealth).GetField("maxHealth", BindingFlags.NonPublic | BindingFlags.Instance);
        var cf = typeof(PlayerHealth).GetField("currentHealth", BindingFlags.NonPublic | BindingFlags.Instance);
        if (hp != null && mf != null && cf != null) { mf.SetValue(hp, 100000f); cf.SetValue(hp, 100000f); }
        return "owners were: " + names;
    }

    static List<Enemy> spawned = new List<Enemy>();

    // 플레이어 오른쪽 2.5칸에 적 하나 소환
    public static string Spawn(string prefab)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
        var player = PA.transform.position;
        var go = Object.Instantiate(p, player + new Vector3(2.5f, 0f, 0f), Quaternion.identity);
        var e = go.GetComponent<Enemy>();
        e.moveSpeed = 0f;   // 테스트용: 제자리에 둠
        spawned.Add(e);
        return $"{go.name} hp={e.health} at {go.transform.position}";
    }

    public static string Diag()
    {
        var pa = PA;
        var col = pa.GetComponent<Collider2D>();
        Vector2 o = col != null ? (Vector2)col.bounds.center : (Vector2)pa.transform.position;
        int mask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        var hit = Physics2D.Linecast(o, o + Vector2.right * 0.3f, mask);
        var f = typeof(PlayerAttack).GetField("shots", BindingFlags.NonPublic | BindingFlags.Instance);
        int before = ((System.Collections.ICollection)f.GetValue(pa)).Count;
        pa.Fire(o + Vector2.right * 3f);
        int after = ((System.Collections.ICollection)f.GetValue(pa)).Count;
        return $"player={pa.transform.position} origin={o} enabled={pa.enabled} active={pa.isActiveAndEnabled} wallHit={(hit.collider ? hit.collider.name + "@" + hit.point : "none")} shots {before}->{after} mask={mask}";
    }

    public static string Diag2()
    {
        var sb = new StringBuilder();
        var p = (Vector2)PA.transform.position;
        foreach (var e in Object.FindObjectsByType<Enemy>().Where(e => Vector2.Distance(e.transform.position, p) < 4f))
        {
            var c = e.GetComponent<Collider2D>();
            var cs = e.GetComponentsInChildren<Collider2D>(true);
            sb.Append($"{e.name} pos={e.transform.position} targetable={e.IsTargetable} cols={cs.Length} ");
            foreach (var x in cs) sb.Append($"[{x.GetType().Name} en={x.enabled} trig={x.isTrigger} layer={LayerMask.LayerToName(x.gameObject.layer)} b={x.bounds.center}/{x.bounds.size}] ");
            var hits = Physics2D.OverlapCircleAll(e.transform.position, 0.3f);
            sb.Append($"overlap={hits.Length}:{string.Join(",", hits.Select(h => h.name))}\n");
        }
        sb.Append($"queriesHitTriggers={Physics2D.queriesHitTriggers}");
        return sb.ToString();
    }

    public static string Diag3()
    {
        var pa = PA;
        var e = Object.FindObjectsByType<Enemy>().OrderBy(x => Vector2.Distance(x.transform.position, pa.transform.position)).First();
        var m = typeof(PlayerAttack).GetMethod("FindHit", BindingFlags.NonPublic | BindingFlags.Instance);
        var found = (Enemy)m.Invoke(pa, new object[] { (Vector2)e.transform.position });
        float before = e.health;
        e.TakeDamage(10f);
        var ce = typeof(Enemy).GetField("combatEnded", BindingFlags.NonPublic | BindingFlags.Instance);
        return $"nearest={e.name} found={(found ? found.name : "null")} hp {before}->{e.health} combatEnded={ce?.GetValue(e)} bossSeq={BossEntranceSequence.IsPlaying} dt={Time.deltaTime} ts={Time.timeScale} frame={Time.frameCount}";
    }

    public static async System.Threading.Tasks.Task<string> Trace()
    {
        var pa = PA;
        var e = Object.FindObjectsByType<Enemy>().First(x => x.name.StartsWith("Skeleton"));
        Vector2 aim = e.GetComponent<Collider2D>().bounds.center;
        var sb = new StringBuilder($"{State()}\ntarget {e.name} hp={e.health} aim={aim} enemyPos={e.transform.position} playerSpriteCenter={pa.GetComponentInChildren<SpriteRenderer>().bounds.center}\n");
        pa.Fire(aim);
        var f = typeof(PlayerAttack).GetField("shots", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int i = 0; i < 12; i++)
        {
            var list = (System.Collections.IList)f.GetValue(pa);
            sb.Append($"t{i} frame={Time.frameCount} shots={list.Count} ");
            foreach (var s in list) { var tr = (Transform)s.GetType().GetField("tr").GetValue(s); sb.Append(tr ? tr.position.ToString() : "null"); }
            sb.Append($" hp={(e ? e.health : -1)}\n");
            await System.Threading.Tasks.Task.Yield();
        }
        return sb.ToString();
    }

    public static async System.Threading.Tasks.Task<string> Volley()
    {
        var pa = PA;
        string Snap() => string.Join(" ", Object.FindObjectsByType<Enemy>().Where(x => x.health > 0 && Vector2.Distance(x.transform.position, pa.transform.position) < 6f)
            .OrderBy(x => x.transform.position.x).Select(x => $"{x.name.Replace("(Clone)", "")}@{x.transform.position.x:F1}:{x.health}"));
        var sb = new StringBuilder("before: " + Snap() + "\n");
        for (int i = 0; i < 4; i++)
        {
            var e = Object.FindObjectsByType<Enemy>().Where(x => x.health > 0)
                .OrderBy(x => Vector2.Distance(x.transform.position, pa.transform.position)).First();
            string en = e.name; pa.Fire(e.GetComponent<Collider2D>().bounds.center);
            await System.Threading.Tasks.Task.Delay(300);
            sb.Append($"shot{i} at {en}: " + Snap() + "\n");
        }
        return sb.ToString();
    }

    public static string Diag4()
    {
        var pa = PA;
        var sb = new StringBuilder();
        Vector2 o = pa.GetComponentInChildren<SpriteRenderer>().bounds.center;
        int mask = LayerMask.GetMask(CityMap.BuildingWallLayer, CityMap.MapBoundsLayer);
        var m = typeof(PlayerAttack).GetMethod("FindHit", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var e in Object.FindObjectsByType<Enemy>().Where(x => x.name.StartsWith("Skeleton") || x.name.StartsWith("Giant")))
        {
            Vector2 aim = e.GetComponent<Collider2D>().bounds.center;
            var w = Physics2D.Linecast(o, aim, mask);
            var found = (Enemy)m.Invoke(pa, new object[] { aim });
            var inv = typeof(Enemy).GetField("isInvisible", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(e);
            sb.Append($"{e.name} hp={e.health} targetable={e.IsTargetable} invisible={inv} aim={aim} wall={(w.collider ? w.collider.name + "@" + w.point : "none")} found={(found ? found.name : "null")}\n");
        }
        return sb.ToString();
    }

    public static string BlockCheck()
    {
        var pa = PA;
        var sb = new StringBuilder($"normal={pa.IsBlocked()} ");
        var inv = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        inv.inventoryPanel.SetActive(true);
        sb.Append($"inventory(open={inv.IsInventoryOpen})={pa.IsBlocked()} ");
        inv.inventoryPanel.SetActive(false);
        var craft = Object.FindAnyObjectByType<TowerCraftUI>(FindObjectsInactive.Include);
        craft.craftPanel.SetActive(true);
        sb.Append($"craft={pa.IsBlocked()} ");
        craft.craftPanel.SetActive(false);
        var m = Object.FindAnyObjectByType<MapUIManager>(FindObjectsInactive.Include);
        var f = typeof(MapUIManager).GetField("isMapOpen", BindingFlags.NonPublic | BindingFlags.Instance);
        f.SetValue(m, true);
        sb.Append($"map={pa.IsBlocked()} ");
        f.SetValue(m, false);
        var go = new GameObject("FakePreview"); go.AddComponent<TowerPreview>().enabled = false;
        sb.Append($"towerHeld={pa.IsBlocked()} ");
        Object.DestroyImmediate(go);
        sb.Append($"after={pa.IsBlocked()}");
        return sb.ToString();
    }

    public static string SpawnSlime() => Spawn("Assets/pref/Slime.prefab");
    public static string SpawnSkeleton() => Spawn("Assets/pref/Skeleton.prefab");
    public static string SpawnGiant() => Spawn("Assets/pref/Giant.prefab");
    // 가장 가까운 적의 몸통(충돌체 가운데)을 조준해서 1발 (실제로 마우스로 적을 클릭하는 것과 같음)
    public static string Fire1()
    {
        var pa = PA;
        var e = Object.FindObjectsByType<Enemy>().Where(x => x.health > 0)
            .OrderBy(x => Vector2.Distance(x.transform.position, pa.transform.position)).FirstOrDefault();
        if (e == null) return "no enemy";
        Vector2 aim = e.GetComponent<Collider2D>().bounds.center;
        pa.Fire(aim);
        return $"fired at {e.name} {aim}";
    }

    public static string FireRight(int count)
    {
        var pa = PA;
        var target = pa.transform.position + new Vector3(3f, 0f, 0f);
        var col = pa.GetComponent<Collider2D>();
        if (col != null) target = col.bounds.center + new Vector3(3f, 0f, 0f);
        for (int i = 0; i < count; i++) pa.Fire(target);
        return $"fired {count}";
    }

    public static string Health()
    {
        var p = PA.transform.position;
        return "near: " + string.Join(", ", Object.FindObjectsByType<Enemy>().Where(e => Vector2.Distance(e.transform.position, p) < 6f)
            .Select(e => $"{e.name} hp={e.health}/{e.maxHealth}")) + $" | shots={Object.FindObjectsByType<SpriteRenderer>().Count(s => s.name == "PlayerShot")}";
    }
}




