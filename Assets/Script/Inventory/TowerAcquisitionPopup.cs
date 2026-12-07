using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Created on demand in the current scene; it outlives the collected world item.
public sealed class TowerAcquisitionPopup : MonoBehaviour
{
    private struct Reward { public ItemData item; public int amount; }
    private static TowerAcquisitionPopup instance;
    private readonly Queue<Reward> pending = new Queue<Reward>();
    private Coroutine routine;
    private GameObject overlay;
    private readonly Color accent = new Color(1f, 0.77f, 0.3f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    public static void Show(ItemData item, int amount)
    {
        if (item == null || amount <= 0) return;
        if (instance == null)
            instance = new GameObject("Tower Acquisition").AddComponent<TowerAcquisitionPopup>();
        instance.pending.Enqueue(new Reward { item = item, amount = amount });
        if (instance.routine == null)
        {
            PauseManager.Request(instance);
            instance.routine = instance.StartCoroutine(instance.Present());
        }
    }

    private IEnumerator Present()
    {
        try
        {
            while (pending.Count > 0)
            {
                Reward reward = pending.Dequeue();
                overlay = new GameObject("Tower Unlocked", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
                Canvas canvas = overlay.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32010;
                CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280f, 720f);
                scaler.matchWidthOrHeight = 0.5f;
                Image shade = Picture("Shade", overlay.transform, Vector2.zero, Vector2.zero,
                    new Color(0.015f, 0.025f, 0.055f, 0.9f));
                shade.raycastTarget = true;
                shade.rectTransform.anchorMin = Vector2.zero;
                shade.rectTransform.anchorMax = Vector2.one;
                shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
                RectTransform safeArea = BossPresentationSafeArea.Create(overlay.transform);
                Image card = Picture("Reward Card", safeArea, new Vector2(760, 580), Vector2.zero,
                    new Color(0.035f, 0.06f, 0.11f, 0.98f));
                Picture("Top Rule", card.transform, new Vector2(760, 4), new Vector2(0, 288), accent);
                Picture("Bottom Rule", card.transform, new Vector2(760, 4), new Vector2(0, -288), accent);
                Label("타워 청사진 획득!", card.transform, new Vector2(680, 56), new Vector2(0, 226), 36, accent);
                Image portrait = Picture("Tower Portrait", card.transform, new Vector2(230, 230), new Vector2(0, 65), Color.white);
                portrait.sprite = reward.item.icon;
                if (portrait.sprite == null && reward.item.towerPrefab != null)
                {
                    SpriteRenderer source = reward.item.towerPrefab.GetComponentInChildren<SpriteRenderer>();
                    if (source != null) portrait.sprite = source.sprite;
                }
                portrait.preserveAspect = true;
                portrait.enabled = portrait.sprite != null;
                string title = string.IsNullOrWhiteSpace(reward.item.itemName) ? reward.item.name : reward.item.itemName;
                Label(title + (reward.amount > 1 ? $" ×{reward.amount}" : ""), card.transform,
                    new Vector2(680, 62), new Vector2(0, -90), 40, Color.white);
                Label("인벤토리에 추가되었습니다", card.transform, new Vector2(680, 36), new Vector2(0, -145), 22, accent);
                if (QuestManager.Instance != null && QuestManager.Instance.GivesBlueprintMaterials(reward.item))
                    Label("+ 1개 제작 재료 지급: " + QuestManager.MaterialListText(reward.item), card.transform,
                        new Vector2(700, 34), new Vector2(0, -182), 21, Color.white);
                Label("클릭 또는 Space로 계속 · 잠시 후 자동으로 닫힙니다", card.transform,
                    new Vector2(700, 44), new Vector2(0, -228), 19, new Color(0.7f, 0.78f, 0.88f));
                CanvasGroup group = overlay.GetComponent<CanvasGroup>();
                float elapsed = 0f;
                while (elapsed < 4.5f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.35f));
                    group.alpha = t;
                    float fit = Mathf.Min(1f, Mathf.Max(0.1f, (safeArea.rect.width - 32f) / 760f),
                        Mathf.Max(0.1f, (safeArea.rect.height - 32f) / 580f));
                    card.rectTransform.localScale = Vector3.one * (fit * Mathf.Lerp(0.9f, 1f, t));
                    portrait.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 2f) * 3f);
                    if (elapsed > 0.6f && ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                        (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame ||
                        Keyboard.current.enterKey.wasPressedThisFrame)))) break;
                    yield return null;
                }
                Destroy(overlay);
                overlay = null;
                // Consume the dismissal frame while gameplay is still paused.
                yield return null;
            }
        }
        finally { Cleanup(); }
    }

    private static Image Picture(string name, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Label(string text, Transform parent, Vector2 size, Vector2 position, float fontSize, Color color)
    {
        RectTransform rect = new GameObject(text, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        KoreanUIFont.Apply(label);
        label.text = text;
        label.fontSize = fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14;
        label.fontSizeMax = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
    }

    private void Cleanup()
    {
        if (overlay != null) Destroy(overlay);
        overlay = null;
        pending.Clear();
        routine = null;
        PauseManager.Release(this);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        Cleanup();
    }

    private void OnDestroy()
    {
        Cleanup();
        if (instance == this) instance = null;
    }
}
