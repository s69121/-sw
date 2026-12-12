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
    private PlayerMovement player;
    private TMP_Text prompt;
    private string notification;
    private float notificationUntil;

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
        BuildPrompt();
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var walls in root.GetComponentsInChildren<Tilemap>())
        {
            if (walls.name != "BuildingWalls") continue;
            // Preserve the door tiles for building layout detection. They have no colliders.
            foreach (var zone in GetComponent<CityMap>().zones)
            {
                if (zone.name != FactoryZone && zone.name != LabZone) continue;
                var min = walls.WorldToCell(zone.rect.min + Vector2.one * 0.01f);
                var max = walls.WorldToCell(zone.rect.max - Vector2.one * 0.01f);
                for (int y = min.y; y <= max.y; y++)
                for (int x = min.x; x <= max.x; x++)
                {
                    if (x != min.x && x != max.x && y != min.y && y != max.y) continue;
                    var cell = new Vector3Int(x, y, min.z);
                    string tile = walls.GetTile(cell)?.name;
                    if (tile != "door_shutter" && tile != "door_steel" && tile != "door_lab") continue;
                    walls.RemoveTileFlags(cell, TileFlags.LockColor);
                    walls.SetColor(cell, Color.clear);
                }
            }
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
        var siege = PortalSiegeManager.Instance;
        if (siege && siege.TryGetBoundary(position, out var zone))
        {
            // 마왕이 나온 뒤에는 문구만 바뀜 (진입 막기는 아직 없음: F를 누르면 그대로 들어감)
            ShowPrompt(FinalBossOut()
                ? "<color=#ff6a6a>[진입 불가]</color> 마왕 출현으로 " + zone + " 균열이 닫혔습니다"
                : "[F] " + zone + " 진입 · 포탈을 제거하고 안정화할 때까지 나갈 수 없음" + NextEffectLine());
            if (interact)
            {
                if (siege.Enter(player)) Notify(zone + " 진입 · 포탈을 파괴하세요" + NextEffectLine());
                else Notify("다른 위치에서 진입하세요");
            }
            return;
        }
        ShowPrompt(Time.unscaledTime < notificationUntil ? notification : siege?.Status);
    }

    // 이번에 안정화하면 마왕에게 생기는 약화 (QuestManager '안정화 효과' 순서)
    private static string NextEffectLine()
    {
        string effect = QuestManager.Instance != null ? QuestManager.Instance.NextStabilizeEffect : null;
        return effect == null ? "" : "\n<color=#7fdcff>안정화하면 마왕 약화: " + effect + "</color>";
    }

    private void Notify(string message)
    {
        notification = message;
        notificationUntil = Time.unscaledTime + 2.75f;
    }

    private WaveSystem waves;
    private bool FinalBossOut()
    {
        if (waves == null) waves = FindAnyObjectByType<WaveSystem>(FindObjectsInactive.Include);
        return waves != null && waves.FinalBossSpawned;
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
        panel.rectTransform.sizeDelta = new Vector2(760f, 84f);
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
