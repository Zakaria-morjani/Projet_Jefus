using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PortalTrigger : MonoBehaviour
{
    [SerializeField] private string targetScene = "Map 2";
    [SerializeField] private int requiredLevel = 3;

    private bool isUnlocked;
    private Coroutine teleportCoroutine;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        // [nettoyage] log Awake retiré — bruit inutile en production
    }

    private void Start()
    {
        PlayerStatsManager.OnLevelUp += OnPlayerLevelUp;

        if (PlayerStatsManager.Instance == null)
            Debug.LogWarning("[PortalTrigger] PlayerStatsManager.Instance est NULL au Start — le script est-il présent dans la scène ?");
        // [nettoyage] log succès PlayerStatsManager retiré

        var col = GetComponent<Collider2D>();
        if (col == null)
            Debug.LogError("[PortalTrigger] Aucun Collider2D trouvé sur ce GameObject !");
        // [nettoyage] log succès Collider2D retiré

        UpdateLockState();
    }

    private void OnDestroy()
    {
        PlayerStatsManager.OnLevelUp -= OnPlayerLevelUp;
    }

    private void OnPlayerLevelUp(int newLevel) => UpdateLockState();

    private void UpdateLockState()
    {
        isUnlocked = PlayerStatsManager.Instance != null
            && PlayerStatsManager.Instance.Level >= requiredLevel;

        Debug.Log($"[PortalTrigger] UpdateLockState — Niveau : {PlayerStatsManager.Instance?.Level ?? -1} / Requis : {requiredLevel} → {(isUnlocked ? "DÉVERROUILLÉ" : "VERROUILLÉ")}");

        if (spriteRenderer != null)
            spriteRenderer.color = isUnlocked ? Color.white : new Color(0.4f, 0.4f, 0.4f, 1f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // [nettoyage] logs informatifs OnTriggerEnter retirés — trop verbeux en production
        if (!other.CompareTag("Player")) return;

        if (!isUnlocked)
        {
            FloatingMessageUI.Show($"Atteins le niveau {requiredLevel} pour passer !");
            return;
        }

        teleportCoroutine = StartCoroutine(TeleportAfterDelay());
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // [nettoyage] log exit retiré
        if (teleportCoroutine != null)
        {
            StopCoroutine(teleportCoroutine);
            teleportCoroutine = null;
        }
    }

    private IEnumerator TeleportAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        SceneManager.LoadScene(targetScene);
    }
}
