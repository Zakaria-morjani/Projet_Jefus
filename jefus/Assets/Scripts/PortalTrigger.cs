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
    }

    private void Start()
    {
        PlayerStatsManager.OnLevelUp += OnPlayerLevelUp;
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

        if (spriteRenderer != null)
            spriteRenderer.color = isUnlocked ? Color.white : new Color(0.4f, 0.4f, 0.4f, 1f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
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
