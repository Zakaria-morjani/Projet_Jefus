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
        Debug.Log($"[PortalTrigger] Awake sur '{gameObject.name}' dans la scène '{gameObject.scene.name}'");
    }

    private void Start()
    {
        PlayerStatsManager.OnLevelUp += OnPlayerLevelUp;

        if (PlayerStatsManager.Instance == null)
            Debug.LogWarning("[PortalTrigger] PlayerStatsManager.Instance est NULL au Start — le script est-il présent dans la scène ?");
        else
            Debug.Log($"[PortalTrigger] PlayerStatsManager trouvé — Niveau actuel : {PlayerStatsManager.Instance.Level}");

        var col = GetComponent<Collider2D>();
        if (col == null)
            Debug.LogError("[PortalTrigger] Aucun Collider2D trouvé sur ce GameObject !");
        else
            Debug.Log($"[PortalTrigger] Collider2D : {col.GetType().Name} | isTrigger = {col.isTrigger}");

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
        Debug.Log($"[PortalTrigger] OnTriggerEnter2D — objet touché : '{other.gameObject.name}' | tag : '{other.tag}'");

        if (!other.CompareTag("Player"))
        {
            Debug.Log("[PortalTrigger] Ignoré : l'objet n'a pas le tag 'Player'");
            return;
        }

        if (!isUnlocked)
        {
            Debug.Log($"[PortalTrigger] Portail verrouillé → affichage du message");
            FloatingMessageUI.Show($"Atteins le niveau {requiredLevel} pour passer !");
            return;
        }

        Debug.Log($"[PortalTrigger] Portail déverrouillé → téléportation vers '{targetScene}'");
        teleportCoroutine = StartCoroutine(TeleportAfterDelay());
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        Debug.Log("[PortalTrigger] Joueur sorti du portail — téléportation annulée");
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
