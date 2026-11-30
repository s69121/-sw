
using System.Collections;
using TMPro;
using UnityEngine;

public class MapTrackingToast : MonoBehaviour
{
    [Header("UI 연결")]
    public CanvasGroup toastGroup;
    public TMP_Text messageText;

    [Header("표시 시간")]
    public float showDuration = 1.8f;
    public float fadeDuration = 0.2f;

    private Coroutine toastRoutine;

    private void Awake()
    {
        if (toastGroup != null)
        {
            toastGroup.alpha = 0f;
            toastGroup.interactable = false;
            toastGroup.blocksRaycasts = false;
        }
    }

    public void ShowMessage(string message)
    {
        if (toastGroup == null || messageText == null)
            return;

        // 기존 알림이 재생 중이면 중단
        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
        }

        messageText.text = message;

        toastRoutine = StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        // 서서히 나타나기
        yield return Fade(toastGroup.alpha, 1f);

        // 일정 시간 유지
        yield return new WaitForSecondsRealtime(
            showDuration);

        // 서서히 사라지기
        yield return Fade(1f, 0f);

        toastRoutine = null;
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            toastGroup.alpha = Mathf.Lerp(
                from,
                to,
                Mathf.Clamp01(elapsed / duration));

            yield return null;
        }

        toastGroup.alpha = to;
    }
}
