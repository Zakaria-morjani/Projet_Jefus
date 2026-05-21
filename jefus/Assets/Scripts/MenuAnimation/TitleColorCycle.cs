using UnityEngine;

// Attache ce script directement sur l'objet Tittle.
// Il fait apparaitre le titre avec un effet de zoom + fondu
// sans utiliser l'Animator (Time.timeScale = 0 au menu).
public class TitleColorCycle : MonoBehaviour
{
    [SerializeField] private float duration = 1.5f;
    [SerializeField] private float startScale = 0.3f;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Vector3 targetScale;
    private float timer = 0f;
    private bool animating = true;

    void Start()
    {
        canvasGroup  = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();

        // Memorise la taille finale definie dans l'inspecteur
        targetScale = rectTransform.localScale;

        // Demarre petit et invisible
        rectTransform.localScale = targetScale * startScale;
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    void Update()
    {
        if (!animating) return;

        // unscaledDeltaTime ignore le Time.timeScale = 0 du menu
        timer += Time.unscaledDeltaTime;
        float t      = Mathf.Clamp01(timer / duration);
        float smooth = Mathf.SmoothStep(0f, 1f, t);

        rectTransform.localScale = Vector3.Lerp(targetScale * startScale, targetScale, smooth);

        if (canvasGroup != null)
            canvasGroup.alpha = smooth;

        if (t >= 1f)
            animating = false;
    }
}
