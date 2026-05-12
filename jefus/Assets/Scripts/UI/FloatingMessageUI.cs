using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FloatingMessageUI : MonoBehaviour
{
    private static FloatingMessageUI instance;

    private CanvasGroup canvasGroup;
    private TextMeshProUGUI messageText;
    private Coroutine currentCoroutine;

    public static void Show(string message, float duration = 3f)
    {
        EnsureInstance();
        instance.Display(message, duration);
    }

    private static void EnsureInstance()
    {
        if (instance != null) return;

        var root = new GameObject("[FloatingMessageUI]");
        DontDestroyOnLoad(root);

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var container = new GameObject("Container");
        container.transform.SetParent(root.transform, false);

        var rect = container.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(800f, 90f);
        rect.anchoredPosition = new Vector2(0f, 80f);

        var bg = container.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.7f);

        var group = container.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(container.transform, false);

        var textRect = textGo.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24f, 0f);
        textRect.offsetMax = new Vector2(-24f, 0f);

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 30f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.15f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);

        var ui = root.AddComponent<FloatingMessageUI>();
        ui.canvasGroup = group;
        ui.messageText = tmp;
        instance = ui;
    }

    private void Display(string message, float duration)
    {
        messageText.text = message;
        if (currentCoroutine != null) StopCoroutine(currentCoroutine);
        currentCoroutine = StartCoroutine(FadeRoutine(duration));
    }

    private IEnumerator FadeRoutine(float duration)
    {
        const float fadeDuration = 0.35f;

        yield return Fade(0f, 1f, fadeDuration);
        yield return new WaitForSeconds(Mathf.Max(0f, duration - fadeDuration * 2f));
        yield return Fade(1f, 0f, fadeDuration);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}
