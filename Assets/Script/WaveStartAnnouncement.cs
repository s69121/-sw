using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
// 한 웨이브의 타이틀 이미지를 보관함.
public class WaveStartAnnouncement
{
    [Tooltip("해당 웨이브 시작 때 표시할 이미지")]
    [InspectorName("타이틀 이미지")]
    public Sprite artwork;
}

[Serializable]
// 모든 웨이브 시작 알림에 공통으로 적용할 설정을 보관함.
public class WaveAnnouncementSettings
{
    [InspectorName("알림 표시")] public bool enabled = true;
    [InspectorName("표시 크기")] public Vector2 displaySize = new Vector2(1120f, 400f);
    [InspectorName("등장 시간(초)"), Min(0.01f)] public float appearDuration = 0.9f;
    [InspectorName("유지 시간(초)"), Min(0f)] public float holdDuration = 1.2f;
    [InspectorName("사라지는 시간(초)"), Min(0.01f)] public float disappearDuration = 0.8f;
    [Tooltip("값이 작을수록 도트가 커짐.")]
    [InspectorName("도트 열 수"), Min(8)] public int pixelColumns = 200;

    // 공통 연출 설정으로 지정된 웨이브 타이틀을 표시함.
    public IEnumerator Show(Sprite artwork, int waveNumber)
    {
        if (!enabled) yield break;
        Sprite sprite = artwork != null ? artwork : Resources.Load<Sprite>("UI/Wave" + waveNumber + "Title");
        Shader shader = Resources.Load<Shader>("UI/WavePixelDissolve");
        if (sprite == null || shader == null)
        {
            Debug.LogWarning("Wave " + waveNumber + " title or dissolve shader is missing.");
            yield break;
        }

        // 화면 위에 타이틀 캔버스를 생성함.
        GameObject overlay = new GameObject("Wave " + waveNumber + " Announcement", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        // 이미지와 픽셀 분해 재질을 설정함.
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
            yield return new WaitForSecondsRealtime(holdDuration);
            material.SetFloat("_Seed", UnityEngine.Random.Range(1f, 1000f));
            yield return Animate(material, 1f, 0f, disappearDuration);
        }
        finally
        {
            UnityEngine.Object.Destroy(overlay);
            UnityEngine.Object.Destroy(material);
        }
    }

    // 재질 공개 값을 바꿔 타이틀을 나타내거나 숨김.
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
