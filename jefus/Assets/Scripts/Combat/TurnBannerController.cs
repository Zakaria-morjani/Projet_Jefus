using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TurnBannerController : MonoBehaviour
{
    public static TurnBannerController Instance { get; private set; }
    public static bool IsBannerShowing { get; private set; }

    private static readonly Color playerBgColor  = new Color(0.10f, 0.35f, 0.10f, 0.85f);
    private static readonly Color playerTextColor = new Color(0.60f, 1.00f, 0.60f, 1f);
    private static readonly Color enemyBgColor   = new Color(0.40f, 0.05f, 0.05f, 0.85f);
    private static readonly Color enemyTextColor  = new Color(1.00f, 0.40f, 0.40f, 1f);

    private Image bannerBg;
    private TextMeshProUGUI bannerText;
    private MonoBehaviour bannerRunner;

    void Awake()
    {
        Instance = this;
        BuildBannerCanvas();
    }

    public void ShowPlayerTurn() => ShowBanner("C'est ton tour !", playerBgColor, playerTextColor);
    public void ShowEnemyTurn()  => ShowBanner("Tour du monstre !", enemyBgColor, enemyTextColor);

    public void HideBannerImmediate()
    {
        bannerRunner?.StopAllCoroutines();
        StopAllCoroutines();
        if (bannerBg != null) bannerBg.gameObject.SetActive(false);
        IsBannerShowing = false;
    }

    private void ShowBanner(string message, Color bgColor, Color textColor)
    {
        if (bannerBg == null) BuildBannerCanvas();
        bannerRunner.StopAllCoroutines();
        bannerRunner.StartCoroutine(BannerRoutine(message, bgColor, textColor));
    }

    private void BuildBannerCanvas()
    {
        if (bannerBg != null) return;
        GameObject canvasGo = new GameObject("TurnBannerCanvas");
        DontDestroyOnLoad(canvasGo);
        Canvas c = canvasGo.AddComponent<Canvas>();
        c.renderMode   = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 999;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();
        bannerRunner = canvasGo.AddComponent<BannerRunner>();
        CreateBannerBackground(canvasGo);
    }

    private void CreateBannerBackground(GameObject canvasGo)
    {
        GameObject bgObj = new GameObject("TurnBanner");
        bgObj.transform.SetParent(canvasGo.transform, false);
        bannerBg       = bgObj.AddComponent<Image>();
        bannerBg.color = playerBgColor;

        RectTransform rt = bgObj.GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 1f);
        rt.anchorMax        = new Vector2(0.5f, 1f);
        rt.pivot            = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -40f);
        rt.sizeDelta        = new Vector2(520f, 70f);

        CreateBannerText(bgObj);
        bgObj.SetActive(false);
    }

    private void CreateBannerText(GameObject parent)
    {
        GameObject textObj = new GameObject("TurnText");
        textObj.transform.SetParent(parent.transform, false);
        bannerText           = textObj.AddComponent<TextMeshProUGUI>();
        bannerText.fontSize  = 38;
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.alignment = TextAlignmentOptions.Center;
        bannerText.color     = playerTextColor;

        RectTransform rt = textObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(12f,  6f);
        rt.offsetMax = new Vector2(-12f, -6f);
    }

    private IEnumerator BannerRoutine(string message, Color bgColor, Color textColor)
    {
        IsBannerShowing = true;
        bannerText.text = message;
        bannerBg.gameObject.SetActive(true);
        yield return Fade(0f, 1f, 0.2f, bgColor, textColor);
        yield return new WaitForSecondsRealtime(1.4f);
        yield return Fade(1f, 0f, 0.4f, bgColor, textColor);
        bannerBg.gameObject.SetActive(false);
        IsBannerShowing = false;
    }

    private IEnumerator Fade(float from, float to, float duration, Color bgColor, Color txtColor)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float a = Mathf.Lerp(from, to, elapsed / duration);
            bannerBg.color   = new Color(bgColor.r, bgColor.g, bgColor.b, bgColor.a * a);
            bannerText.color = new Color(txtColor.r, txtColor.g, txtColor.b, txtColor.a * a);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        bannerBg.color   = new Color(bgColor.r, bgColor.g, bgColor.b, bgColor.a * to);
        bannerText.color = new Color(txtColor.r, txtColor.g, txtColor.b, txtColor.a * to);
    }
}

public class BannerRunner : MonoBehaviour { }
