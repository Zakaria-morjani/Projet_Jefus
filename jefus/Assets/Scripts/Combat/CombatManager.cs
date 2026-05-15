using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Responsabilité unique : coordonner l'alternance des tours joueur / ennemi.
// Il ne gère ni l'UI, ni les stats, ni les animations — les autres systèmes
// réagissent via leurs propres méthodes (CombatHUDManager.OnPlayerTurn, OppAI.StartTurn, etc.).
public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }
    public static bool PlayerCanAct { get; private set; }

    private HeroVisual heroVisual;
    private MovementSystem movementSystem;

    private const float bannerDuration = 2f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        heroVisual     = FindFirstObjectByType<HeroVisual>();
        movementSystem = FindFirstObjectByType<MovementSystem>();
    }

    void Update()
    {
        if (!PlayerCanAct) return;
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            EndPlayerTurn();
    }

    public void StartPlayerTurn()
    {
        StartCoroutine(PlayerTurnRoutine());
    }

    private IEnumerator PlayerTurnRoutine()
    {
        PlayerCanAct = false;
        CombatHUDManager.Instance?.ShowPlayerTurn();
        yield return new WaitForSeconds(bannerDuration);
        // OnPlayerTurn après la bannière — réinitialise PA/PM une seule fois,
        // une fois que le joueur peut agir.
        CombatHUDManager.Instance?.OnPlayerTurn();
        PlayerCanAct = true;
        movementSystem?.ResumeMovementPhase();
        // Synchronise l'affichage PM avec la valeur réelle après que les overrides cheat ont été appliqués
        CombatHUDManager.Instance?.OnPlayerMoved(0);
    }

    private void StartEnemyTurn()
    {
        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        PlayerCanAct = false;
        movementSystem?.StopMovementPhase();
        CombatHUDManager.Instance?.OnEnemyTurn();
        CombatHUDManager.Instance?.ShowEnemyTurn();
        yield return new WaitForSeconds(bannerDuration);
        // Chercher l'OppAI actif à CE moment — le seul monstre visible
        // (l'autre est caché par GridCombatManager pendant le combat).
        FindFirstObjectByType<OppAI>()?.StartTurn();
    }

    public void EndPlayerTurn() => StartEnemyTurn();
    public void EndEnemyTurn()  => StartPlayerTurn();
}
