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
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        heroVisual = FindFirstObjectByType<HeroVisual>();
        oppAI = FindFirstObjectByType<OppAI>();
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
        PlayerCanAct = true;
        // ResumeMovementPhase AVANT OnPlayerTurn : elle remet remainingPM à sa valeur de base,
        // comme ça OnPlayerTurn → UpdatePMText() lit la bonne valeur (5 et non 0).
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
        if (oppAI == null) oppAI = FindFirstObjectByType<OppAI>();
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
