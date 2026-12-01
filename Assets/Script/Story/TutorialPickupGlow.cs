using System.Collections.Generic;
using UnityEngine;

// 튜토리얼 동안 맵에 떨어진 아이템 뒤에 은은한 금색 빛을 붙여 "이걸 주우면 돼"를 알려 줌.
//   설계도 획득 퀘스트 : 설계도 (퀘스트에 특정 설계도를 지정했으면 그것만)
//   재료 획득 퀘스트   : 아직 덜 모은 재료. 지도/제작창에서 위치 표시를 켠 재료가 그중 하나면 그 재료만
//   다른 퀘스트        : 빛 없음
// 아이템·지도·미니맵 스크립트와 프리팹은 고치지 않고, 실행 중에만 빛 오브젝트를 붙였다 뗌.
// StoryManager가 자동으로 붙여 줌. StoryBook의 '튜토리얼 퀘스트' 체크를 끄면 함께 꺼짐.
[DisallowMultipleComponent]
public sealed class TutorialPickupGlow : MonoBehaviour
{
    private sealed class Glow { public SpriteRenderer glow, item; public float baseSize; }

    private readonly Dictionary<ItemPickup, Glow> glows = new Dictionary<ItemPickup, Glow>();
    private readonly HashSet<ItemPickup> wanted = new HashSet<ItemPickup>();
    private readonly List<ItemPickup> remove = new List<ItemPickup>();
    private readonly HashSet<ItemData> materials = new HashSet<ItemData>();
    private float nextScan;
    private static Sprite sprite;

    private static readonly Color Gold = new Color(1f, 0.78f, 0.35f, 1f);

    private void Update()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.25f;
            Rescan();
        }
        Animate();
    }

    // 지금 빛나야 할 아이템을 골라 빛을 붙이거나 뗌
    private void Rescan()
    {
        wanted.Clear();
        var book = StoryBook.Get();
        var quests = QuestManager.Instance;
        var quest = quests != null ? quests.CurrentQuest : null;
        // 아이템을 찾으라는 퀘스트(설계도 획득 / 재료 획득)가 진행 중일 때만
        bool active = book != null && book.tutorialEnabled && quest != null &&
                      (quest.type == QuestType.ObtainBlueprint || quest.type == QuestType.CollectMaterials);

        if (active)
        {
            bool blueprints = quest.type == QuestType.ObtainBlueprint;
            ItemData specificBlueprint = blueprints ? quest.towerBlueprint : null;
            materials.Clear();
            if (!blueprints)
            {
                List<ItemData> pending = quests.PendingMaterials();
                ItemData tracked = MaterialMapTracker.SelectedItem;
                if (tracked != null && pending.Contains(tracked)) materials.Add(tracked);
                else foreach (ItemData m in pending) materials.Add(m);
            }

            foreach (ItemPickup p in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
            {
                if (p == null || !p.isActiveAndEnabled || p.itemData == null || p.amount <= 0) continue;
                bool match = blueprints
                    ? p.itemData.itemType == ItemType.Tower && (specificBlueprint == null || p.itemData == specificBlueprint)
                    : materials.Contains(p.itemData);
                if (match) wanted.Add(p);
            }
        }

        remove.Clear();
        foreach (var pair in glows)
            if (pair.Key == null || pair.Value.glow == null || !wanted.Contains(pair.Key)) remove.Add(pair.Key);
        foreach (ItemPickup p in remove)
        {
            if (glows.TryGetValue(p, out Glow g) && g.glow != null) Destroy(g.glow.gameObject);
            glows.Remove(p);
        }

        foreach (ItemPickup p in wanted)
            if (!glows.ContainsKey(p)) glows[p] = Attach(p);
    }

    private static Glow Attach(ItemPickup pickup)
    {
        SpriteRenderer item = null;
        foreach (SpriteRenderer sr in pickup.GetComponentsInChildren<SpriteRenderer>())
            if (sr.sprite != null && sr.gameObject.name != "Tutorial Glow") { item = sr; break; }

        var go = new GameObject("Tutorial Glow");
        go.transform.SetParent(pickup.transform, false);
        go.transform.localPosition = item != null ? pickup.transform.InverseTransformPoint(item.bounds.center) : Vector3.zero;
        var glow = go.AddComponent<SpriteRenderer>();
        glow.sprite = GlowSprite();
        glow.color = new Color(Gold.r, Gold.g, Gold.b, 0f);
        float size = item != null ? Mathf.Max(item.bounds.size.x, item.bounds.size.y) : 1f;
        return new Glow { glow = glow, item = item, baseSize = Mathf.Max(0.6f, size) };
    }

    // 숨 쉬듯 커졌다 작아지며 밝아졌다 어두워짐 (일시정지 중에도)
    private void Animate()
    {
        float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
        foreach (var pair in glows)
        {
            Glow g = pair.Value;
            if (pair.Key == null || g.glow == null) continue;
            if (g.item != null)
            {
                g.glow.sortingLayerID = g.item.sortingLayerID;
                g.glow.sortingOrder = g.item.sortingOrder - 1;   // 아이템 바로 뒤
            }
            float world = g.baseSize * Mathf.Lerp(1.6f, 2.2f, beat);
            Vector3 parent = pair.Key.transform.lossyScale;
            g.glow.transform.localScale = new Vector3(
                world / Mathf.Max(0.0001f, Mathf.Abs(parent.x)),
                world / Mathf.Max(0.0001f, Mathf.Abs(parent.y)), 1f);
            g.glow.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Lerp(0.35f, 0.75f, beat));
        }
    }

    // 가운데가 밝고 가장자리로 갈수록 사라지는 원 (월드 크기 1칸)
    private static Sprite GlowSprite()
    {
        if (sprite != null) return sprite;
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        float r = s * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
            }
        tex.Apply();
        sprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return sprite;
    }

    private void OnDestroy()
    {
        foreach (var pair in glows)
            if (pair.Value.glow != null) Destroy(pair.Value.glow.gameObject);
        glows.Clear();
    }
}
