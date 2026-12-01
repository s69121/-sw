using System.Collections.Generic;
using UnityEngine;

// 아이템을 찾으라는 퀘스트 동안, 주워야 할 물건 뒤에 은은한 금색 빛을 붙여 "여기야"를 알려 줌.
//   설계도 획득 퀘스트 : 설계도 (퀘스트에 특정 설계도를 지정했으면 그것만)
//   재료 획득 퀘스트   : 아직 덜 모은 재료. 지도/제작창에서 위치 표시를 켠 재료가 그중 하나면 그 재료만
//   아이템 획득 퀘스트 : 그 아이템을 얻는 곳 (공장 열쇠 → 경찰서 책상의 열쇠, 연구소 키카드 → 공장 발전기)
//   다른 퀘스트        : 빛 없음
// 아이템·지도·CityAccessProgression 스크립트와 프리팹은 고치지 않고, 실행 중에만 빛 오브젝트를 붙였다 뗌.
// StoryManager가 자동으로 붙여 줌. StoryBook의 '튜토리얼 퀘스트' 체크를 끄면 함께 꺼짐.
[DisallowMultipleComponent]
public sealed class TutorialPickupGlow : MonoBehaviour
{
    private sealed class Glow { public SpriteRenderer glow, item; public float baseSize; }

    private readonly Dictionary<Transform, Glow> glows = new Dictionary<Transform, Glow>();
    private readonly Dictionary<Transform, SpriteRenderer> wanted = new Dictionary<Transform, SpriteRenderer>();
    private readonly List<Transform> remove = new List<Transform>();
    private readonly HashSet<ItemData> materials = new HashSet<ItemData>();
    private CityAccessProgression access;
    private float nextScan;
    private static Sprite sprite;

    private const string GlowName = "Tutorial Glow";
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

    // 지금 빛나야 할 물건을 골라 빛을 붙이거나 뗌
    private void Rescan()
    {
        wanted.Clear();
        var book = StoryBook.Get();
        var quests = QuestManager.Instance;
        var quest = quests != null ? quests.CurrentQuest : null;
        if (book != null && book.tutorialEnabled && quest != null)
        {
            switch (quest.type)
            {
                case QuestType.ObtainBlueprint:
                    foreach (ItemPickup p in Pickups())
                        if (p.itemData.itemType == ItemType.Tower && (quest.towerBlueprint == null || p.itemData == quest.towerBlueprint))
                            wanted[p.transform] = ItemRenderer(p.transform);
                    break;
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
                    AddAccessMarker(quest.item);
                    foreach (ItemPickup p in Pickups())
                        if (p.itemData == quest.item) wanted[p.transform] = ItemRenderer(p.transform);
                    break;
            }
        }

        remove.Clear();
        foreach (var pair in glows)
            if (pair.Key == null || pair.Value.glow == null || !wanted.ContainsKey(pair.Key)) remove.Add(pair.Key);
        foreach (Transform t in remove)
        {
            if (glows.TryGetValue(t, out Glow g) && g.glow != null) Destroy(g.glow.gameObject);
            glows.Remove(t);
        }

        foreach (var pair in wanted)
            if (!glows.ContainsKey(pair.Key)) glows[pair.Key] = Attach(pair.Key, pair.Value);
    }

    private static IEnumerable<ItemPickup> Pickups()
    {
        foreach (ItemPickup p in FindObjectsByType<ItemPickup>(FindObjectsSortMode.None))
            if (p != null && p.isActiveAndEnabled && p.itemData != null && p.amount > 0) yield return p;
    }

    // CityAccessProgression이 맵에 그려 둔 표시 중 이 아이템 아이콘을 쓰는 것
    //   공장 열쇠 아이콘 = 경찰서 책상 옆 열쇠 / 연구소 키카드 아이콘 = 공장 발전기 표시
    private void AddAccessMarker(ItemData item)
    {
        if (item == null || item.icon == null) return;
        if (access == null) access = FindAnyObjectByType<CityAccessProgression>();
        if (access == null) return;
        foreach (SpriteRenderer sr in access.GetComponentsInChildren<SpriteRenderer>())
            if (sr.enabled && sr.sprite == item.icon && sr.gameObject.name != GlowName)
                wanted[sr.transform] = sr;
    }

    private static SpriteRenderer ItemRenderer(Transform t)
    {
        foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>())
            if (sr.sprite != null && sr.gameObject.name != GlowName) return sr;
        return null;
    }

    private static Glow Attach(Transform owner, SpriteRenderer item)
    {
        var go = new GameObject(GlowName);
        go.transform.SetParent(owner, false);
        go.transform.localPosition = item != null ? owner.InverseTransformPoint(item.bounds.center) : Vector3.zero;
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
                g.glow.sortingOrder = g.item.sortingOrder - 1;   // 물건 바로 뒤
            }
            float world = g.baseSize * Mathf.Lerp(1.6f, 2.2f, beat);
            Vector3 parent = pair.Key.lossyScale;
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
