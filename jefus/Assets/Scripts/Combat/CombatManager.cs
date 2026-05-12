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
    private OppAI oppAI;

    private const float bannerDuration = 2f;

    void Awake()
    {
        // Instance peut pointer vers un objet détruit (changement de scène) → on réinitialise
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        heroVisual = FindFirstObjectByType<HeroVisual>();
        // oppAI n'est PAS mis en cache ici — avec plusieurs monstres,
        // on risque de trouver le mauvais. On cherche au moment du tour ennemi.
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
        CombatHUDManager.Instance?.OnPlayerTurn();
        CombatHUDManager.Instance?.ShowPlayerTurn();
        yield return new WaitForSeconds(bannerDuration);
        PlayerCanAct = true;
        FindFirstObjectByType<MovementSystem>()?.ResumeMovementPhase();
        CombatHUDManager.Instance?.OnPlayerTurn();
    }

    private void StartEnemyTurn()
    {
        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        PlayerCanAct = false;
        FindFirstObjectByType<MovementSystem>()?.StopMovementPhase();
        CombatHUDManager.Instance?.OnEnemyTurn();
        CombatHUDManager.Instance?.ShowEnemyTurn();
        yield return new WaitForSeconds(bannerDuration);
        // Chercher l'OppAI actif à CE moment — le seul monstre visible
        // (l'autre est caché par GridCombatManager pendant le combat).
        oppAI = FindFirstObjectByType<OppAI>();
        oppAI?.StartTurn();
    }

    public void EndPlayerTurn()
    {
        StartEnemyTurn();
    }

    public void EndEnemyTurn()
    {
        StartPlayerTurn();
    }
}
