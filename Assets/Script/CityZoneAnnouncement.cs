using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Reads the same zone order and spawn rules as gameplay; no separate region setup required.
[DisallowMultipleComponent]
[RequireComponent(typeof(CityMap))]
public sealed class CityZoneAnnouncement : MonoBehaviour
{
    public Transform player;
    [Min(0.5f)] public float displayDuration = 3.5f;
    [Min(0.05f)] public float fadeDuration = 0.3f;
    public float topMargin = 174f;

    private CityMap map;
    private CityMap.Zone currentZone;
    private CanvasGroup group;
    private RectTransform panel;
    private TMP_Text title;
    private TMP_Text materials;
    private float elapsed;
    private float nextPlayerSearch;
    private bool showing;

    private void Start()
    {
        map = GetComponent<CityMap>();
        BuildUI();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || PauseManager.IsPaused) return;
        if (player == null && Time.unscaledTime >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.unscaledTime + 1f;
            var movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) player = movement.transform;
            else
            {
                var tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null) player = tagged.transform;
            }
        }
        if (player == null) return;

        CityMap.Zone zone = map.GetZone(player.position);
        if (zone != currentZone)
        {
            currentZone = zone;
            if (zone != null)
            {
                title.text = zone.name;
                materials.text = GetMaterialSummary(map, zone, MaterialSpawner.Instance);
                elapsed = 0f;
                showing = true;
            }
        }

        if (!showing) return;
        elapsed += Time.deltaTime;
        float fade = Mathf.Max(0.05f, fadeDuration);
        float hold = Mathf.Max(0.5f, displayDuration);
        group.alpha = Mathf.Min(Mathf.Clamp01(elapsed / fade),
            Mathf.Clamp01((hold + fade * 2f - elapsed) / fade));
        panel.anchoredPosition = new Vector2(0f, -topMargin - (1f - group.alpha) * 8f);
        if (elapsed >= hold + fade * 2f)
        {
            showing = false;
            group.alpha = 0f;
        }
    }

    public static string GetMaterialSummary(CityMap city, CityMap.Zone zone, MaterialSpawner spawner)
    {
        if (zone == null || spawner == null || !spawner.isActiveAndEnabled)
            return "스폰 재료 없음";
        if (spawner.excludedZones != null)
            foreach (string excluded in spawner.excludedZones)
                if (excluded == zone.name) return "스폰 재료 없음";

        var names = new List<string>();
        foreach (var rule in spawner.rules)
        {
            if (rule == null || rule.prefab == null || spawner.GetCount(rule) <= 0) continue;
            // Named areas can overlap (e.g. a room inside a building).
            bool applies = string.IsNullOrEmpty(rule.zoneName);
            if (!applies && city != null)
            {
                CityMap.Zone source = city.zones.Find(z => z.name == rule.zoneName);
                applies = source == null || source.rect.Overlaps(zone.rect);
            }
            if (!applies) continue;
            var pickup = rule.prefab.GetComponentInChildren<ItemPickup>(true);
            string name = pickup != null && pickup.itemData != null ? pickup.itemData.itemName : null;
            if (string.IsNullOrWhiteSpace(name)) name = rule.label;
            if (string.IsNullOrWhiteSpace(name)) name = rule.prefab.name;
            if (!names.Contains(name)) names.Add(name);
        }
        return names.Count == 0 ? "스폰 재료 없음" : "스폰 재료  ·  " + string.Join(" · ", names);
    }

    private void OnDisable()
    {
        showing = false;
        currentZone = null;
        if (group != null) group.alpha = 0f;
    }

    private void BuildUI()
    {
        var root = new GameObject("ZoneAnnouncementCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 401;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        panel = new GameObject("LocationPanel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        panel.SetParent(root.transform, false);
        panel.anchorMin = new Vector2(0.5f, 1f);
        panel.anchorMax = panel.anchorMin;
        panel.pivot = new Vector2(0.5f, 1f);
        panel.sizeDelta = new Vector2(720f, 118f);
        panel.anchoredPosition = new Vector2(0f, -topMargin);
        var background = panel.GetComponent<Image>();
        background.color = new Color(0.02f, 0.06f, 0.14f, 0.92f);
        background.raycastTarget = false;

        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        accent.SetParent(panel, false);
        accent.anchorMin = Vector2.up;
        accent.anchorMax = Vector2.one;
        accent.pivot = new Vector2(0.5f, 1f);
        accent.sizeDelta = new Vector2(0f, 2f);
        accent.GetComponent<Image>().color = new Color(0.3f, 0.9f, 1f);
        accent.GetComponent<Image>().raycastTarget = false;

        title = CreateLabel("LocationName", 30f, new Color(0.86f, 0.96f, 1f), -12f, 40f);
        title.fontStyle = FontStyles.Bold;
        materials = CreateLabel("SpawnMaterials", 21f, new Color(0.53f, 0.8f, 0.9f), -57f, 48f);
        materials.enableAutoSizing = true;
        materials.fontSizeMin = 14f;
        materials.fontSizeMax = 21f;
    }

    private TMP_Text CreateLabel(string name, float size, Color color, float y, float height)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(panel, false);
        label.rectTransform.anchorMin = new Vector2(0f, 1f);
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.pivot = new Vector2(0.5f, 1f);
        label.rectTransform.sizeDelta = new Vector2(-40f, height);
        label.rectTransform.anchoredPosition = new Vector2(0f, y);
        label.font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansKR-SemiBold SDF");
        if (label.font == null) KoreanUIFont.Apply(label);
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }
}
