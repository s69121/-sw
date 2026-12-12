using System.Collections.Generic;
using UnityEngine;

// 주워야 할 물건 뒤에 은은한 금색 빛을 붙여 "여기야"를 알려 줌.
//   설계도             : 항상 (퀘스트·튜토리얼 설정과 상관없이 맵의 모든 설계도)
//   재료 획득 퀘스트   : 아직 덜 모은 재료. 지도/제작창에서 위치 표시를 켠 재료가 그중 하나면 그 재료만
//   아이템 획득 퀘스트 : 해당 아이템
//   연구 일지 : 읽기 전까지 강조
[DisallowMultipleComponent]
public sealed class TutorialPickupGlow : MonoBehaviour
{
    private sealed class Glow
    {
        public SpriteRenderer glow, item, arrow;
        public float baseSize;
        public bool strong;           // 연구 일지: 더 크고 밝은 빛 + 위에서 통통 튀는 화살표
        public Vector3 itemScale;     // 강조 물건이 커졌다 작아질 때 기준 크기
    }

    private readonly Dictionary<Transform, Glow> glows = new Dictionary<Transform, Glow>();
    private readonly Dictionary<Transform, SpriteRenderer> wanted = new Dictionary<Transform, SpriteRenderer>();
    private readonly List<Transform> remove = new List<Transform>();
    private readonly HashSet<ItemData> materials = new HashSet<ItemData>();
    private readonly HashSet<Transform> strong = new HashSet<Transform>();
    private float nextScan;
    private static Sprite sprite;
    private static Sprite arrowSprite;

    private const string GlowName = "Tutorial Glow";
    private const string ArrowName = "Tutorial Arrow";
    private static readonly Color Gold = new Color(1f, 0.78f, 0.35f, 1f);
    private static readonly Color JournalGlow = new Color(1f, 0.92f, 0.45f, 1f);

    private void Update()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.25f;
            Rescan();
        }
        Animate();
    }

    // 지금 빛나야 할 물건을 골라 빛을 붙이거나 뗌
    private void Rescan()
    {
        wanted.Clear();
        strong.Clear();

        ResearchJournal journal = ResearchJournal.Instance;
        if (journal != null && journal.isActiveAndEnabled && !journal.Read)
            AddStrong(journal.GetComponent<SpriteRenderer>());

        // 설계도는 퀘스트·튜토리얼 설정과 상관없이 항상 빛나게 함
        foreach (ItemPickup p in Pickups())
            if (p.itemData.itemType == ItemType.Tower)
                wanted[p.transform] = ItemRenderer(p.transform);

        var book = StoryBook.Get();
        var quests = QuestManager.Instance;
        var quest = quests != null ? quests.CurrentQuest : null;
        if (book != null && book.tutorialEnabled && quest != null)
        {
            switch (quest.type)
            {
                case QuestType.CollectMaterials:
                    materials.Clear();
                    List<ItemData> pending = quests.PendingMaterials();
                    ItemData tracked = MaterialMapTracker.SelectedItem;
                    if (tracked != null && pending.Contains(tracked)) materials.Add(tracked);
                    else foreach (ItemData m in pending) materials.Add(m);
                    foreach (ItemPickup p in Pickups())
                        if (materials.Contains(p.itemData)) wanted[p.transform] = ItemRenderer(p.transform);
                    break;
                case QuestType.ObtainItem:
                    foreach (ItemPickup p in Pickups())
                        if (p.itemData == quest.item) wanted[p.transform] = ItemRenderer(p.transform);
                    break;
            }
        }

        remove.Clear();
        foreach (var pair in glows)
            if (pair.Key == null || pair.Value.glow == null || !wanted.ContainsKey(pair.Key) ||
                pair.Value.strong != strong.Contains(pair.Key))   // 약한 빛 ↔ 강한 빛이 바뀌면 다시 붙임
                remove.Add(pair.Key);
        foreach (Transform t in remove)
        {
            if (glows.TryGetValue(t, out Glow g)) Detach(t, g);
            glows.Remove(t);
        }

        foreach (var pair in wanted)
            if (!glows.ContainsKey(pair.Key)) glows[pair.Key] = Attach(pair.Key, pair.Value, strong.Contains(pair.Key));
    }

    private static void Detach(Transform owner, Glow g)
    {
        if (g.glow != null) Destroy(g.glow.gameObject);
        if (g.arrow != null) Destroy(g.arrow.gameObject);
        if (g.strong && owner != null) owner.localScale = g.itemScale;   // 커졌던 일지 크기 되돌림
    }

    private static IEnumerable<ItemPickup> Pickups()
    {
        foreach (ItemPickup p in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
            if (p != null && p.isActiveAndEnabled && p.itemData != null && p.amount > 0) yield return p;
    }

    private void AddStrong(SpriteRenderer sr)
    {
        if (sr == null || !sr.enabled) return;
        wanted[sr.transform] = sr;
        strong.Add(sr.transform);
    }

    private static SpriteRenderer ItemRenderer(Transform t)
    {
        foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>())
            if (sr.sprite != null && sr.gameObject.name != GlowName && sr.gameObject.name != ArrowName) return sr;
        return null;
    }

    private static Glow Attach(Transform owner, SpriteRenderer item, bool isStrong)
    {
        var go = new GameObject(GlowName);
        go.transform.SetParent(owner, false);
        go.transform.localPosition = item != null ? owner.InverseTransformPoint(item.bounds.center) : Vector3.zero;
        var glow = go.AddComponent<SpriteRenderer>();
        glow.sprite = GlowSprite();
        glow.color = new Color(Gold.r, Gold.g, Gold.b, 0f);
        float size = item != null ? Mathf.Max(item.bounds.size.x, item.bounds.size.y) : 1f;
        var g = new Glow { glow = glow, item = item, baseSize = Mathf.Max(0.6f, size), strong = isStrong, itemScale = owner.localScale };

        if (isStrong)
        {
            // 일지 위에 떠서 위아래로 통통 튀는 노란 화살표 (부모 크기 영향 안 받게 월드 기준)
            var a = new GameObject(ArrowName);
            a.transform.SetParent(owner, false);
            g.arrow = a.AddComponent<SpriteRenderer>();
            g.arrow.sprite = ArrowSprite();
            g.arrow.color = JournalGlow;
        }
        return g;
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
                g.glow.sortingOrder = g.item.sortingOrder - 1;   // 물건 바로 뒤
            }

            if (g.strong)
            {
                // 일지 자체도 살짝 커졌다 작아짐 (빛·화살표는 아래에서 부모 크기를 상쇄하므로 영향 없음)
                pair.Key.localScale = g.itemScale * Mathf.Lerp(1f, 1.18f, beat);
            }

            Vector3 parent = pair.Key.lossyScale;
            float sx = 1f / Mathf.Max(0.0001f, Mathf.Abs(parent.x));
            float sy = 1f / Mathf.Max(0.0001f, Mathf.Abs(parent.y));

            float world = g.baseSize * (g.strong ? Mathf.Lerp(2.6f, 3.6f, beat) : Mathf.Lerp(1.6f, 2.2f, beat));
            g.glow.transform.localScale = new Vector3(world * sx, world * sy, 1f);
            Color c = g.strong ? JournalGlow : Gold;
            g.glow.color = new Color(c.r, c.g, c.b, g.strong ? Mathf.Lerp(0.6f, 1f, beat) : Mathf.Lerp(0.35f, 0.75f, beat));

            if (g.arrow != null)
            {
                g.arrow.sortingLayerID = g.glow.sortingLayerID;
                g.arrow.sortingOrder = g.glow.sortingOrder + 2;
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 0.25f;   // 통통 튀기
                float arrowSize = 0.45f;
                g.arrow.transform.localScale = new Vector3(arrowSize * sx, arrowSize * sy, 1f);
                Vector3 top = g.item != null ? g.item.bounds.center : pair.Key.position;
                float half = g.item != null ? g.item.bounds.extents.y : 0.3f;
                g.arrow.transform.position = top + Vector3.up * (half + 0.45f + bob);
            }
        }
    }

    // 아래를 가리키는 삼각형 화살표 (월드 크기 1칸, 테두리 진하게)
    private static Sprite ArrowSprite()
    {
        if (arrowSprite != null) return arrowSprite;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                // 위쪽이 넓고 아래로 갈수록 좁아지는 삼각형
                float t = (y + 0.5f) / s;                 // 0 = 아래 끝, 1 = 위
                float halfW = t * s * 0.5f;
                float dx = Mathf.Abs(x + 0.5f - s * 0.5f);
                bool inside = dx <= halfW && y < s - 2;
                bool edge = inside && (dx > halfW - 2.5f || y > s - 5 || y < 3);
                tex.SetPixel(x, y, !inside ? Color.clear : edge ? new Color(0.35f, 0.2f, 0f, 1f) : Color.white);
            }
        tex.Apply();
        arrowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return arrowSprite;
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
            Detach(pair.Key, pair.Value);
        glows.Clear();
    }
}
