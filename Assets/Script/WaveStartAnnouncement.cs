using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class WaveStartAnnouncement
{
    public bool enabled = true;
    [Tooltip("비워두면 해당 웨이브 번호의 기본 이미지를 사용합니다.")]
    public Sprite artwork;
    public Vector2 displaySize = new Vector2(1120f, 400f);
    [Min(0.01f)] public float appearDuration = 0.9f;
    [Min(0f)] public float holdDuration = 1.2f;
    [Min(0.01f)] public float disappearDuration = 0.8f;
    [Tooltip("도트 열 수. 낮을수록 큰 도트로 나타납니다.")]
    [Min(8)] public int pixelColumns = 200;

    public IEnumerator Show(int waveNumber = 1)
    {
        if (!enabled) yield break;
        Sprite sprite = artwork != null ? artwork : Resources.Load<Sprite>("UI/Wave" + waveNumber + "Title");
        Shader shader = Resources.Load<Shader>("UI/WavePixelDissolve");
        if (sprite == null || shader == null)
        {
            // 이미지가 없는 웨이브(예: 4, 5)는 글자로 대신 표시
            yield return ShowText(waveNumber);
            yield break;
        }

        GameObject overlay = new GameObject("Wave " + waveNumber + " Announcement", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject title = new GameObject("WAVE " + waveNumber, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        title.transform.SetParent(overlay.transform, false);
        Image image = title.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        image.rectTransform.sizeDelta = displaySize;
        Material material = new Material(shader);
        image.material = material;
        float aspect = sprite.rect.width / sprite.rect.height;
        material.SetVector("_Grid", new Vector4(pixelColumns, Mathf.Max(1f, pixelColumns / aspect), 0f, 0f));
        material.SetFloat("_Seed", UnityEngine.Random.Range(1f, 1000f));
        material.SetFloat("_Reveal", 0f);

        try
        {
            yield return Animate(material, 0f, 1f, appearDuration);
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, holdDuration));
            // A new order makes disappearing dots differ from the appearing dots.
            material.SetFloat("_Seed", UnityEngine.Random.Range(1f, 1000f));
            yield return Animate(material, 1f, 0f, disappearDuration);
        }
        finally
        {
            UnityEngine.Object.Destroy(overlay);
            UnityEngine.Object.Destroy(material);
        }
    }

    private IEnumerator ShowText(int waveNumber)
    {
        GameObject overlay = new GameObject("Wave " + waveNumber + " Announcement", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject title = new GameObject("WAVE " + waveNumber, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
        title.transform.SetParent(overlay.transform, false);
        Text text = title.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = "WAVE " + waveNumber;
        text.fontSize = 140;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        Outline outline = title.GetComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(6f, -6f);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        text.rectTransform.sizeDelta = displaySize;

        try
        {
            yield return Fade(text, 0f, 1f, appearDuration);
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, holdDuration));
            yield return Fade(text, 1f, 0f, disappearDuration);
        }
        finally
        {
            UnityEngine.Object.Destroy(overlay);
        }
    }

    private static IEnumerator Fade(Text text, float from, float to, float duration)
    {
        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);
        Color c = new Color(0.86f, 0.88f, 0.92f, from);
        while (elapsed < duration)
        {
            c.a = Mathf.Lerp(from, to, elapsed / duration);
            text.color = c;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        c.a = to;
        text.color = c;
    }

    private static IEnumerator Animate(Material material, float from, float to, float duration)
    {
        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);
        while (elapsed < duration)
        {
            material.SetFloat("_Reveal", Mathf.Lerp(from, to, elapsed / duration));
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        material.SetFloat("_Reveal", to);
    }
}
