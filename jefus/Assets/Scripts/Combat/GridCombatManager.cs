using UnityEngine;

public class GridCombatManager : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private GameObject heroObject;
    [SerializeField] private GameObject oppObject;
    [SerializeField] private CombatGridConfigSO config;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private MovementSystem movementSystem;

    [Header("UI")]
    [SerializeField] private GameObject combatHUD;
    [SerializeField] private CombatEndScreen combatEndScreen;

    [Header("Proximité")]
    [SerializeField] private float combatTriggerDistance = 3f;

    private bool isInCombat = false;
    private Vector3 preCombatHeroPosition;
    private Vector3 preCombatOppPosition;

    private void Start()
    {
        SetGridVisible(false);
        if (combatHUD != null)
            combatHUD.SetActive(false);
    }

    private bool IsHeroNearOpp()
    {
        if (oppObject == null) return false;
        return Vector2.Distance(heroObject.transform.position, oppObject.transform.position) <= combatTriggerDistance;
    }

    public void EnterCombat()
    {
        if (isInCombat) return;
        isInCombat = true;

        preCombatHeroPosition = heroObject.transform.position;
        if (oppObject != null)
            preCombatOppPosition = oppObject.transform.position;

        // Désactiver le mouvement du héros
        HeroController heroController = heroObject.GetComponent<HeroController>();
        if (heroController != null)
        {
            heroController.enabled = false;
            Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        // Désactiver le mouvement de l'opp
        if (oppObject != null)
        {
            OppController oppController = oppObject.GetComponent<OppController>();
            if (oppController != null) oppController.enabled = false;
            Rigidbody2D oppRb = oppObject.GetComponent<Rigidbody2D>();
            if (oppRb != null) oppRb.linearVelocity = Vector2.zero;
        }

        // Snapper et figer la caméra, puis la décaler vers le haut pour le HUD
        if (cameraFollow != null)
        {
            cameraFollow.SnapToTarget();
            cameraFollow.enabled = false;
            Camera mainCam = Camera.main;
            if (mainCam != null)
                mainCam.transform.position += new Vector3(0, 2f, 0);
        }

        // Reconstruire la grille et l'afficher
        combatGrid.Initialize();
        combatGridView.RebuildView();
        SetGridVisible(true);

        // Placer les personnages sur la grille
        PlaceHeroOnGrid();
        PlaceOppOnGrid();

        // Afficher le HUD de combat
        if (combatHUD != null)
            combatHUD.SetActive(true);

        // Étape 6 : démarrer la phase de déplacement
        // Le héros peut cliquer sur les cases bleues pour se déplacer
        // GetComponentInChildren cherche sur l'objet ET ses enfants
        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        if (heroVisual == null)
        {
            Debug.LogError("[GridCombatManager] HeroVisual introuvable sur Hero ni ses enfants !");
            return;
        }
        if (movementSystem != null)
            movementSystem.StartMovementPhase(heroVisual);

        Debug.Log("Mode combat activé !");
    }

    public void ExitCombat()
    {
        if (!isInCombat) return;
        isInCombat = false;

        SetGridVisible(false);

        // Arrêter le système de déplacement (efface les cases bleues)
        if (movementSystem != null)
            movementSystem.StopMovementPhase();

        // Cacher l'écran de fin et s'assurer que le jeu n'est pas en pause
        if (combatEndScreen != null)
            combatEndScreen.Hide();
        Time.timeScale = 1f;

        if (combatHUD != null)
            combatHUD.SetActive(false);

        // Réactiver et repositionner le héros
        HeroController heroController = heroObject.GetComponent<HeroController>();
        if (heroController != null)
            heroController.enabled = true;

        heroObject.transform.position = preCombatHeroPosition;
        Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        // Réactiver et repositionner l'opp
        if (oppObject != null)
        {
            OppController oppController = oppObject.GetComponent<OppController>();
            if (oppController != null) oppController.enabled = true;
            oppObject.transform.position = preCombatOppPosition;
            Rigidbody2D oppRb = oppObject.GetComponent<Rigidbody2D>();
            if (oppRb != null) oppRb.linearVelocity = Vector2.zero;
        }

        if (cameraFollow != null)
            cameraFollow.enabled = true;

        Debug.Log("Mode combat terminé !");
    }

    private void PlaceHeroOnGrid()
    {
        Vector2Int startCell = config.heroStartCell;
        CombatCell cell = combatGrid.GetCell(startCell);
        if (cell == null || !cell.IsWalkable())
        {
            Debug.LogWarning($"Case héros ({startCell}) invalide !");
            return;
        }

        PlaceCharacterOnCell(heroObject, combatGrid.CellToWorld(startCell));

        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        if (heroVisual != null)
            heroVisual.SetCurrentCell(startCell);

        cell.SetOccupied(true);
        Debug.Log($"Héros placé sur la case {startCell}");
    }

    private void PlaceOppOnGrid()
    {
        if (oppObject == null) return;

        // Cherche une case libre en haut à droite de la grille
        Vector2Int oppCell = Vector2Int.zero;
        CombatCell cell = null;
        for (int dx = 0; dx <= 4 && cell == null; dx++)
        {
            for (int dy = 0; dy <= 4 && cell == null; dy++)
            {
                Vector2Int candidate = new Vector2Int(combatGrid.Width - 3 - dx, combatGrid.Height - 3 - dy);
                CombatCell c = combatGrid.GetCell(candidate);
                if (c != null && c.IsWalkable()) { cell = c; oppCell = candidate; }
            }
        }
        if (cell == null)
        {
            Debug.LogWarning("Aucune case libre trouvée pour l'opp !");
            return;
        }

        PlaceCharacterOnCell(oppObject, combatGrid.CellToWorld(oppCell));

        OppVisual oppVisual = oppObject.GetComponent<OppVisual>();
        if (oppVisual != null)
            oppVisual.SetCurrentCell(oppCell);

        cell.SetOccupied(true);
        Debug.Log($"Opp placé sur la case {oppCell}");
    }

    private void PlaceCharacterOnCell(GameObject character, Vector3 worldPos)
    {
        character.transform.position = worldPos;
        SpriteRenderer sr = character.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            float normalizedPivotX = sr.sprite.pivot.x / sr.sprite.rect.width;
            float normalizedPivotY = sr.sprite.pivot.y / sr.sprite.rect.height;
            Vector2 spriteSize = sr.bounds.size;
            float offsetX = (0.5f - normalizedPivotX) * spriteSize.x;
            float offsetY = (0.5f - normalizedPivotY) * spriteSize.y;
            character.transform.position = worldPos - new Vector3(offsetX, offsetY, 0);
        }
    }

    private void SetGridVisible(bool visible)
    {
        combatGridView.SetVisible(visible);
    }

    // ─────────────────────────────────────────────────────────────
    // FIN DE COMBAT — VICTOIRE / DÉFAITE
    // ─────────────────────────────────────────────────────────────

    // Appelé par le système de combat quand le monstre est vaincu.
    public void TriggerVictory()
    {
        // Bloquer toute action de combat
        if (movementSystem != null)
            movementSystem.StopMovementPhase();

        // Afficher l'écran de victoire (met le jeu en pause)
        if (combatEndScreen != null)
            combatEndScreen.ShowVictory();

        Debug.Log("[GridCombatManager] Victoire !");
    }

    // Appelé par le système de combat quand le héros est vaincu.
    public void TriggerDefeat()
    {
        // Bloquer toute action de combat
        if (movementSystem != null)
            movementSystem.StopMovementPhase();

        // Afficher l'écran de défaite avec le bouton Rejouer (met le jeu en pause)
        if (combatEndScreen != null)
            combatEndScreen.ShowDefeat();

        Debug.Log("[GridCombatManager] Défaite !");
    }

    // Appelé par CombatEndScreen quand le joueur clique "Rejouer".
    // Relance le combat immédiatement avec le même monstre.
    public void RestartCombat()
    {
        // Re-placer les personnages sur leurs cases de départ
        PlaceHeroOnGrid();
        PlaceOppOnGrid();

        // Redémarrer la phase de déplacement
        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        if (heroVisual != null && movementSystem != null)
            movementSystem.StartMovementPhase(heroVisual);

        Debug.Log("[GridCombatManager] Combat relancé !");
    }

    private void OnGUI()
    {
        if (!isInCombat)
        {
            if (IsHeroNearOpp())
            {
                if (GUI.Button(new Rect(10, 10, 150, 40), "Lancer le combat"))
                    EnterCombat();
            }
        }
        else
        {
            if (GUI.Button(new Rect(10, 10, 150, 40), "Quitter le combat"))
                ExitCombat();

            // ── BOUTONS DE TEST TEMPORAIRES — à supprimer après validation ──
            if (GUI.Button(new Rect(10, 60, 150, 40), "TEST Victoire"))
                TriggerVictory();
            if (GUI.Button(new Rect(10, 110, 150, 40), "TEST Défaite"))
                TriggerDefeat();
        }
    }
}
