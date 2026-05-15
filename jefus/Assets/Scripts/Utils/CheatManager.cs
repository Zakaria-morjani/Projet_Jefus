using UnityEngine;
using UnityEngine.InputSystem;

public class CheatManager : MonoBehaviour
{
    private InputAction healAction;
    private InputAction boostAction;
    private InputAction killAction;
    private InputAction teleportAction;

    void Awake()
    {
        healAction     = new InputAction(binding: "<Keyboard>/f1");
        boostAction    = new InputAction(binding: "<Keyboard>/f2");
        killAction     = new InputAction(binding: "<Keyboard>/f3");
        teleportAction = new InputAction(binding: "<Keyboard>/f4");

        healAction.performed     += _ => CheatHeal();
        boostAction.performed    += _ => CheatBoostResources();
        killAction.performed     += _ => CheatKillEnemy();
        teleportAction.performed += _ => CheatTeleportToPortal();

        healAction.Enable();
        boostAction.Enable();
        killAction.Enable();
        teleportAction.Enable();
    }

    void OnDestroy()
    {
        healAction.Dispose();
        boostAction.Dispose();
        killAction.Dispose();
        teleportAction.Dispose();
    }

    // ── F1 : Vie du héros à max ──────────────────────────────────────────────
    void CheatHeal()
    {
        HeroVisual hero = Object.FindFirstObjectByType<HeroVisual>();
        if (hero == null) { Debug.LogWarning("[CHEAT F1] HeroVisual introuvable."); return; }

        hero.health = hero.maxHealth;
        CombatHUDManager.Instance?.UpdateHealthBars();
        Debug.Log("[CHEAT F1] Vie du héros remise à max.");
    }

    // ── F2 : PA et PM mis à 100 en combat ────────────────────────────────────
    void CheatBoostResources()
    {
        if (!GridCombatManager.IsInCombat)
        {
            Debug.LogWarning("[CHEAT F2] Fonctionne uniquement pendant le combat.");
            return;
        }

        CombatHUDManager.Instance?.CheatSetPA(100);

        MovementSystem ms = Object.FindFirstObjectByType<MovementSystem>();
        if (ms != null)
        {
            ms.CheatSetPM(100);
            CombatHUDManager.Instance?.OnPlayerMoved(0);
        }

        Debug.Log("[CHEAT F2] PA et PM mis à 100.");
    }

    // ── F3 : Tue l'ennemi actif (victoire instantanée) ───────────────────────
    void CheatKillEnemy()
    {
        if (!GridCombatManager.IsInCombat)
        {
            Debug.LogWarning("[CHEAT F3] Fonctionne uniquement pendant le combat.");
            return;
        }

        if (!CombatManager.PlayerCanAct)
        {
            Debug.LogWarning("[CHEAT F3] Impossible : ce n'est pas le tour du joueur.");
            return;
        }

        MovementSystem ms = Object.FindFirstObjectByType<MovementSystem>();
        if (ms != null && ms.IsHeroMoving)
        {
            Debug.LogWarning("[CHEAT F3] Impossible : le héros est en déplacement.");
            return;
        }

        GameObject opp = GridCombatManager.Instance?.CurrentOppObject;
        if (opp == null) { Debug.LogWarning("[CHEAT F3] Aucun ennemi actif trouvé."); return; }

        OppVisual oppVisual = opp.GetComponentInChildren<OppVisual>();
        if (oppVisual == null) { Debug.LogWarning("[CHEAT F3] OppVisual introuvable."); return; }

        oppVisual.TakeDamage(9999);
        Debug.Log("[CHEAT F3] Ennemi tué instantanément.");
    }

    // ── F4 : Téléporte 1 case à droite et 1 case au-dessus du portail ────────
    void CheatTeleportToPortal()
    {
        if (GridCombatManager.IsInCombat)
        {
            Debug.LogWarning("[CHEAT F4] Impossible de téléporter pendant le combat.");
            return;
        }

        PortalTrigger portal = Object.FindFirstObjectByType<PortalTrigger>();
        if (portal == null) { Debug.LogWarning("[CHEAT F4] Aucun portail trouvé dans la scène."); return; }

        HeroVisual hero = Object.FindFirstObjectByType<HeroVisual>();
        if (hero == null) { Debug.LogWarning("[CHEAT F4] HeroVisual introuvable."); return; }

        Vector3 destination = portal.transform.position + new Vector3(1f, 1f, 0f);

        Rigidbody2D rb = hero.GetComponentInParent<Rigidbody2D>();
        if (rb != null)
            rb.position = destination;
        else
            hero.transform.position = destination;

        Debug.Log($"[CHEAT F4] Héros téléporté à {destination}.");
    }
}
