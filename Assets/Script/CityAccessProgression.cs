using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(CityMap))]
public sealed class CityAccessProgression : MonoBehaviour
{
    private const string PoliceZone = "경찰서";
    private const string FactoryZone = "공장";
    private const string LabZone = "연구소";
    private const float InteractionRange = 1.65f;

    private sealed class LockedEntrance
    {
        public Vector3Int cell;
        public BoxCollider2D blocker;
    }

    private readonly List<LockedEntrance> factoryDoors = new List<LockedEntrance>();
    private readonly List<LockedEntrance> labDoors = new List<LockedEntrance>();
    private Tilemap walls;
    private ItemData factoryKey;
    private ItemData labKeycard;
    private SpriteRenderer keyMarker;
    private SpriteRenderer generatorMarker;
    private Vector2 keyPosition;
    private Vector2 generatorPosition;
    private PlayerMovement player;
    private TMP_Text prompt;
    private string notification;
    private float notificationUntil;
    private bool keyCollected;
    private bool generatorPowered;
    private bool factoryUnlocked;
    private bool labUnlocked;

    public bool KeyCollected => keyCollected;
    public bool FactoryUnlocked => factoryUnlocked;
    public bool GeneratorPowered => generatorPowered;
    public bool LabUnlocked => labUnlocked;

    public bool TryGetGuideTarget(Vector2 playerPosition, out Vector2 target)
    {
        target = default;
        if (!isActiveAndEnabled || prompt == null || labUnlocked) return false;

        if (!keyCollected)
        {
            target = keyPosition;
            return true;
        }
        if (factoryUnlocked && !generatorPowered)
        {
            target = generatorPosition;
            return true;
        }

        List<LockedEntrance> doors = factoryUnlocked ? labDoors : factoryDoors;
        float closest = float.PositiveInfinity;
        foreach (LockedEntrance door in doors)
        {
            Vector2 position = door.blocker.transform.position;
            float distance = (position - playerPosition).sqrMagnitude;
            if (distance >= closest) continue;
            closest = distance;
            target = position;
        }
        return doors.Count > 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (CityMap map in root.GetComponentsInChildren<CityMap>())
            {
                if (map.zones.Exists(zone => zone.name == PoliceZone) &&
                    map.zones.Exists(zone => zone.name == FactoryZone) &&
                    map.zones.Exists(zone => zone.name == LabZone) &&
                    map.GetComponent<CityAccessProgression>() == null)
                    map.gameObject.AddComponent<CityAccessProgression>();
            }
        }
    }

    private void Start()
    {
        Tilemap decor = null;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            foreach (Tilemap tilemap in root.GetComponentsInChildren<Tilemap>())
            {
                if (tilemap.name == "BuildingWalls") walls = tilemap;
                else if (tilemap.name == "Decor") decor = tilemap;
            }
        }

        factoryKey = Resources.Load<ItemData>("CityAccess/FactoryKey");
        labKeycard = Resources.Load<ItemData>("CityAccess/LabKeycard");
        if (walls == null || decor == null || factoryKey == null || labKeycard == null ||
            !TryFindStation(decor, PoliceZone, "police_desk", out keyPosition) ||
            !TryFindStation(decor, FactoryZone, "machine", out generatorPosition))
        {
            Debug.LogError("City access progression requires its item assets and reachable police and factory stations.", this);
            enabled = false;
            return;
        }

        CityMap map = GetComponent<CityMap>();
        LockDoors(map.zones.Find(zone => zone.name == FactoryZone).rect, factoryDoors, "door_shutter", "door_steel");
        LockDoors(map.zones.Find(zone => zone.name == LabZone).rect, labDoors, "door_lab");
        keyMarker = CreateMarker("Factory key", keyPosition, factoryKey.icon, 0.56f);
        generatorMarker = CreateMarker("Generator indicator", generatorPosition + Vector2.up * 0.33f, labKeycard.icon, 0.42f);
        BuildPrompt();
    }

    private static bool TryFindStation(Tilemap decor, string zone, string prop, out Vector2 position)
    {
        position = default;
        BuildingLayout.Building building = BuildingLayout.Get(zone);
        if (building == null) return false;

        // Prefer a clear, reachable floor cell next to the existing prop.
        foreach (Vector2Int cell in building.cellsByDepth)
        {
            Vector2 center = BuildingLayout.CenterOf(cell);
            Vector3Int tile = decor.WorldToCell(center);
            if (decor.HasTile(tile)) continue;

            if (decor.GetTile(tile + Vector3Int.up)?.name == prop ||
                decor.GetTile(tile + Vector3Int.down)?.name == prop ||
                decor.GetTile(tile + Vector3Int.left)?.name == prop ||
                decor.GetTile(tile + Vector3Int.right)?.name == prop)
            {
                position = center;
                return true;
            }
        }
        return false;
    }

    private void LockDoors(Rect zone, List<LockedEntrance> doors, params string[] tileNames)
    {
        Vector3Int min = walls.WorldToCell(zone.min + Vector2.one * 0.01f);
        Vector3Int max = walls.WorldToCell(zone.max - Vector2.one * 0.01f);
        for (int y = min.y; y <= max.y; y++)
        for (int x = min.x; x <= max.x; x++)
        {
            if (x != min.x && x != max.x && y != min.y && y != max.y) continue;
            var cell = new Vector3Int(x, y, min.z);
            TileBase tile = walls.GetTile(cell);
            if (tile == null || System.Array.IndexOf(tileNames, tile.name) < 0) continue;

            var door = new GameObject("Locked " + tile.name);
            door.layer = walls.gameObject.layer;
            door.transform.SetParent(transform, false);
            door.transform.position = walls.GetCellCenterWorld(cell);
            BoxCollider2D blocker = door.AddComponent<BoxCollider2D>();
            blocker.size = walls.layoutGrid.cellSize;
            doors.Add(new LockedEntrance { cell = cell, blocker = blocker });
        }
    }

    private void Update()
    {
        if (PauseManager.IsPaused || Time.timeScale <= 0f || BossEntranceSequence.IsPlaying)
        {
            ShowPrompt(null);
            return;
        }

        if (player == null) player = FindAnyObjectByType<PlayerMovement>();
        if (player == null || player.gameObject.scene != gameObject.scene)
        {
            ShowPrompt(null);
            return;
        }

        Vector2 position = player.transform.position;
        bool interact = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        string hint = null;
        if (!keyCollected && IsNear(position, keyPosition))
        {
            hint = "[F] 공장 열쇠 줍기";
            if (interact && TryCollect(factoryKey, "공장 열쇠를 얻었습니다."))
            {
                keyCollected = true;
                keyMarker.enabled = false;
            }
        }
        else if (!factoryUnlocked && IsNearDoor(position, factoryDoors))
        {
            hint = "[F] 공장 출입문 열기";
            if (interact) factoryUnlocked = TryUnlock(factoryDoors, factoryKey, "공장 문을 열었습니다.");
        }
        else if (factoryUnlocked && !generatorPowered && IsNear(position, generatorPosition))
        {
            hint = "[F] 발전기 가동";
            if (interact && TryCollect(labKeycard, "발전기가 가동됐습니다. 연구소 키카드를 얻었습니다."))
            {
                generatorPowered = true;
                generatorMarker.color = new Color(0.4f, 1f, 0.55f);
            }
        }
        else if (!labUnlocked && IsNearDoor(position, labDoors))
        {
            hint = "[F] 연구소 출입문 열기";
            if (interact) labUnlocked = TryUnlock(labDoors, labKeycard, "연구소 문을 열었습니다.");
        }

        ShowPrompt(Time.unscaledTime < notificationUntil ? notification : hint);
    }

    private bool TryCollect(ItemData item, string success)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null) return false;
        if (inventory.GetItemCount(item) == 0 && inventory.AddItem(item, 1) == 0)
        {
            Notify("인벤토리가 가득 찼습니다.");
            return false;
        }
        Notify(success);
        return true;
    }

    private bool TryUnlock(List<LockedEntrance> doors, ItemData credential, string success)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || inventory.GetItemCount(credential) == 0)
        {
            Notify(credential.itemName + "가 필요합니다.");
            return false;
        }

        foreach (LockedEntrance door in doors)
        {
            door.blocker.enabled = false;
            // Keep the door tile in the layout data while hiding its closed sprite.
            walls.RemoveTileFlags(door.cell, TileFlags.LockColor);
            walls.SetColor(door.cell, Color.clear);
        }
        Notify(success);
        return true;
    }

    private static bool IsNear(Vector2 playerPosition, Vector2 targetPosition)
    {
        return (playerPosition - targetPosition).sqrMagnitude <= InteractionRange * InteractionRange;
    }

    private static bool IsNearDoor(Vector2 position, List<LockedEntrance> doors)
    {
        foreach (LockedEntrance door in doors)
            if (IsNear(position, door.blocker.ClosestPoint(position))) return true;
        return false;
    }

    private SpriteRenderer CreateMarker(string label, Vector2 position, Sprite sprite, float size)
    {
        var marker = new GameObject(label, typeof(SpriteRenderer));
        marker.transform.SetParent(transform, false);
        marker.transform.position = position;
        marker.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);
        SpriteRenderer renderer = marker.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 5;
        return renderer;
    }

    private void Notify(string message)
    {
        notification = message;
        notificationUntil = Time.unscaledTime + 2.75f;
    }

    private void ShowPrompt(string message)
    {
        prompt.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(message));
        if (prompt.text != message) prompt.text = message;
    }

    private void BuildPrompt()
    {
        var root = new GameObject("City access prompt", typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 402;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var panel = new GameObject("Prompt background", typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(root.transform, false);
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0.14f);
        panel.rectTransform.sizeDelta = new Vector2(680f, 52f);
        panel.color = new Color(0.03f, 0.07f, 0.12f, 0.92f);
        panel.raycastTarget = false;

        prompt = new GameObject("Interaction text", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        prompt.transform.SetParent(panel.transform, false);
        prompt.rectTransform.anchorMin = Vector2.zero;
        prompt.rectTransform.anchorMax = Vector2.one;
        prompt.rectTransform.offsetMin = new Vector2(12f, 0f);
        prompt.rectTransform.offsetMax = new Vector2(-12f, 0f);
        prompt.font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");
        if (prompt.font == null) KoreanUIFont.Apply(prompt);
        prompt.fontSize = 24f;
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.raycastTarget = false;
        ShowPrompt(null);
    }
}
