using System.Collections;
using UnityEngine;

public class GridCombatManager : MonoBehaviour
{
    public static GridCombatManager Instance { get; private set; }
    public static bool IsInCombat => Instance != null && Instance.isInCombat;

    // Expose le monstre actif pour que CombatHUDManager sache toujours
    // contre quel monstre le joueur est en train de se battre.
    public GameObject CurrentOppObject => oppObject;

    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private GameObject heroObject;
    // Tableau des monstres disponibles — le jeu en choisit un aléatoirement à chaque combat.
    // Glisse le Zombie ET le Goblin ici dans l'Inspector.
    [SerializeField] private GameObject[] oppVariants;
    private GameObject oppObject; // le monstre actif pour ce combat (choisi dans oppVariants)
    [SerializeField] private CombatGridConfigSO config;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private MovementSystem movementSystem;

    [Header("UI")]
    [SerializeField] private GameObject combatHUD;
    [SerializeField] private CombatEndScreen combatEndScreen;
    [SerializeField] private GameObject combatVignette;

    [Header("Objets à cacher pendant le combat (PNJ, décorations, etc.)")]
    [SerializeField] private GameObject[] objectsToHideDuringCombat;


    [Header("Proximité")]
    [SerializeField] private float combatTriggerDistance = 3f;

    [Header("Caméra de Combat")]
    [SerializeField] private float combatZoomSize = 7f;
    [SerializeField] private float cameraYOffset = 1.75f;
    [SerializeField] private float animationDuration = 0.5f;
    private float originalZoomSize;

    private bool isInCombat = false;
    private Vector3 preCombatHeroPosition;
    private Vector3 preCombatOppPosition;
    private bool[] oppVariantsInitialActive;
    Camera mainCam;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        SetGridVisible(false);
        if (combatHUD != null)
            combatHUD.SetActive(false);

        // Mémorise quels monstres étaient actifs au démarrage pour ne pas
        // réactiver ceux qui démarrent cachés (ex : ZombieKing).
        if (oppVariants != null)
        {
            oppVariantsInitialActive = new bool[oppVariants.Length];
            for (int i = 0; i < oppVariants.Length; i++)
                oppVariantsInitialActive[i] = oppVariants[i] != null && oppVariants[i].activeSelf;
        }

        // Le héros peut arriver par téléportation (DontDestroyOnLoad) et ne pas
        // être assigné dans l'Inspector de Map 2 — on le trouve via son tag.
        if (heroObject == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) heroObject = found;
            else Debug.LogWarning("[GridCombatManager] Hero introuvable ! Vérifie le tag 'Player'.");
        }
    }

    // Retourne le monstre le plus proche du héros s'il est à portée,
    // null sinon. Parcourt tous les monstres de oppVariants.
    private GameObject GetNearbyOpp()
    {
        if (oppVariants == null) return null;
        foreach (GameObject opp in oppVariants)
        {
            if (opp == null || !opp.activeSelf) continue;
            if (Vector2.Distance(heroObject.transform.position, opp.transform.position) <= combatTriggerDistance)
                return opp;
        }
        return null;
    }

    public void EnterCombat()
    {
        if (isInCombat) return;
        isInCombat = true;

        // Cacher tous les monstres sauf celui qu'on combat
        if (oppVariants != null)
            foreach (GameObject opp in oppVariants)
                if (opp != null && opp != oppObject)
                    opp.SetActive(false);

        preCombatHeroPosition = heroObject.transform.position;
        if (oppObject != null)
            preCombatOppPosition = oppObject.transform.position;

        // S'assure que l'IA du monstre connaît le héros (cas Map 2 : héros arrivé par téléportation)
        OppAI ai = oppObject?.GetComponent<OppAI>();
        ai?.InitHero(heroObject);

        if (combatVignette != null) combatVignette.SetActive(true);

        // Cacher les PNJ et autres objets pendant le combat
        if (objectsToHideDuringCombat != null)
            foreach (GameObject obj in objectsToHideDuringCombat)
                if (obj != null) obj.SetActive(false);

        // Désactiver les contrôleurs immédiatement (avant l'animation)
        DisableHeroForCombat();
        DisableOppForCombat();

        // Figer la caméra de suivi et récupérer la caméra principale
        if (cameraFollow != null)
        {
            cameraFollow.SnapToTarget();
            cameraFollow.enabled = false;
        }
        mainCam = Camera.main;

        // Lancer l'animation — la grille et le HUD apparaissent à la fin
        StartCoroutine(EnterCombatAnimation());
    }

    private IEnumerator EnterCombatAnimation()
    {
        // Sauvegarder l'état original de la caméra
        originalZoomSize = mainCam.orthographicSize;
        Vector3 startPos  = mainCam.transform.position;
        Vector3 targetPos = startPos + new Vector3(0, cameraYOffset, 0);

        // ── Initialiser la grille AVANT l'animation ────────────────────────────
        // Calculée avec la caméra à sa position originale (avant le cameraYOffset).
        // Une fois la caméra décalée vers le bas, la grille apparaît dans la partie
        // haute de l'écran, bien au-dessus du HUD — comportement identique à l'ancien code.
        combatGrid.Initialize();
        combatGridView.RebuildView();
        SetGridVisible(false);   // cachée pendant l'animation

        // Toujours remettre les PV du monstre à leur max au début d'un nouveau combat.
        // Nécessaire si le joueur a quitté le combat précédent sans tuer le monstre
        // (ExitCombat via "Quitter" ne remet pas les stats à zéro).
        if (oppObject != null)
        {
            OppVisual oppViz = oppObject.GetComponentInChildren<OppVisual>();
            if (oppViz != null) oppViz.ResetStats();
            OppAI oppAI = oppObject.GetComponent<OppAI>();
            if (oppAI != null) oppAI.ResetForCombat();
        }

        // ── Animation smoothstep caméra → vue combat ──────────────────────────
        float elapsed = 0f;
        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t      = Mathf.Clamp01(elapsed / animationDuration);
            float smooth = t * t * (3f - 2f * t);

            mainCam.orthographicSize   = Mathf.Lerp(originalZoomSize, combatZoomSize, smooth);
            mainCam.transform.position = Vector3.Lerp(startPos, targetPos, smooth);
            yield return null;
        }

        // Assurer la position finale exacte
        mainCam.orthographicSize   = combatZoomSize;
        mainCam.transform.position = targetPos;

        // ── Initialiser la grille APRÈS le zoom — bounds calculés sur la vue combat ──
        combatGrid.Initialize();
        combatGridView.RebuildView();
        SetGridVisible(true);

        PlaceHeroOnGrid();
        PlaceOppOnGrid();

        // Petite pause pour laisser la grille apparaître avant le HUD
        yield return new WaitForSeconds(0.15f);

        // ── Activer le HUD ─────────────────────────────────────────────────────
        if (combatHUD != null)
            combatHUD.SetActive(true);

        // Forcer l'activation du panel même s'il était inactif dans l'Inspector
        CombatHUDManager hudManager = FindFirstObjectByType<CombatHUDManager>(FindObjectsInactive.Include);
        if (hudManager != null) hudManager.gameObject.SetActive(true);

        // ── Initialiser l'état du combat ───────────────────────────────────────
        CombatHUDManager.Instance?.ResetCombatBonuses();
        if (QuestManager.Instance != null && QuestManager.Instance.PermanentBonusPA > 0)
            CombatHUDManager.Instance?.AddActionPoints(QuestManager.Instance.PermanentBonusPA);
        if (QuestManager.Instance != null && QuestManager.Instance.PermanentBonusDamage > 0)
            CombatHUDManager.Instance?.AddBonusDamage(QuestManager.Instance.PermanentBonusDamage);
        movementSystem?.ResetBonusPM();

        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        OppVisual  oppVisual  = oppObject != null ? oppObject.GetComponentInChildren<OppVisual>() : null;

        // Brancher le facing : chaque perso regarde l'autre
        if (heroVisual != null && oppVisual != null)
        {
            heroVisual.SetFaceTarget(oppVisual.transform);
            oppVisual.SetFaceTarget(heroVisual.transform);
        }

        CombatHUDManager.Instance?.ForceRefreshHUD();

        if (movementSystem != null)
            movementSystem.StartMovementPhase(heroVisual);

        if (CombatManager.Instance != null)
            CombatManager.Instance.StartPlayerTurn();

        Debug.Log("Mode combat activé !");
    }

    public void ExitCombat()
    {
        if (!isInCombat) return;
        isInCombat = false;

        // Remettre visibles uniquement les monstres qui étaient actifs au démarrage
        // (évite de réafficher des boss comme ZombieKing qui démarrent cachés).
        if (oppVariants != null)
            for (int i = 0; i < oppVariants.Length; i++)
            {
                GameObject opp = oppVariants[i];
                bool wasInitiallyActive = oppVariantsInitialActive != null && oppVariantsInitialActive[i];
                if (opp != null && opp != oppObject && wasInitiallyActive)
                    opp.SetActive(true);
            }

        SetGridVisible(false);

        if (movementSystem != null)
            movementSystem.StopMovementPhase();

        // Masquer immédiatement la bannière de tour si elle était encore affichée
        CombatHUDManager.Instance?.HideBannerImmediate();

        // Arrêter les coroutines de CombatManager : EnemyTurnRoutine peut encore être
        // en attente (pendant la bannière) et appellerait StartTurn() après la sortie.
        CombatManager.Instance?.StopAllCoroutines();

        if (combatEndScreen != null)
            combatEndScreen.Hide();
        Time.timeScale = 1f;

        if (combatHUD != null)
            combatHUD.SetActive(false);

        if (combatVignette != null) combatVignette.SetActive(false);

        // Réafficher les PNJ et autres objets après le combat
        if (objectsToHideDuringCombat != null)
            foreach (GameObject obj in objectsToHideDuringCombat)
                if (obj != null) obj.SetActive(true);

        EnableHeroAfterCombat();
        EnableOppAfterCombat();

        if (cameraFollow != null)
        {
            cameraFollow.enabled = true;
            mainCam = Camera.main;
            if (mainCam != null)
                mainCam.orthographicSize = originalZoomSize;
        }

        Debug.Log("Mode combat terminé !");
    }

    private void PlaceHeroOnGrid()
    {
        // Cherche la première case libre depuis le coin bas-gauche de la grille.
        // Même logique que PlaceOppOnGrid() qui cherche depuis le coin haut-droit.
        Vector2Int heroCell = Vector2Int.zero;
        CombatCell cell = null;

        for (int dx = 0; dx <= combatGrid.Width - 1 && cell == null; dx++)
        {
            for (int dy = 0; dy <= combatGrid.Height - 1 && cell == null; dy++)
            {
                Vector2Int candidate = new Vector2Int(dx, dy);
                CombatCell c = combatGrid.GetCell(candidate);
                if (c != null && c.IsWalkable()) { cell = c; heroCell = candidate; }
            }
        }

        if (cell == null)
        {
            Debug.LogWarning("Aucune case libre trouvée pour le héros !");
            return;
        }

        PlaceCharacterOnCell(heroObject, combatGrid.CellToWorld(heroCell));

        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        if (heroVisual != null)
            heroVisual.SetCurrentCell(heroCell);

        cell.SetOccupied(true);
        Debug.Log($"Héros placé sur la case {heroCell}");
    }

    private void PlaceOppOnGrid()
    {
        if (oppObject == null) return;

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

        // Position directe sans décalage de pivot — cohérent avec StepToCell
        OppVisual oppVisual = oppObject.GetComponentInChildren<OppVisual>();
        if (oppVisual != null)
        {
            oppVisual.transform.position = combatGrid.CellToWorld(oppCell);
            oppVisual.SetCurrentCell(oppCell);
        }
        else
        {
            oppObject.transform.position = combatGrid.CellToWorld(oppCell);
        }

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

    public void TriggerVictory()
    {
        PlayerStatsManager.Instance?.RegisterKill();

        if (movementSystem != null)
            movementSystem.StopMovementPhase();

        StartCoroutine(VictorySequence());
        Debug.Log("[GridCombatManager] Victoire !");
    }

    private IEnumerator VictorySequence()
    {
        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        heroVisual?.PlayWin();
        SoundManager.Instance?.PlayVictory();
        yield return new WaitForSeconds(1.0f);

        // Cacher la bannière et le HUD avant de figer le temps :
        // - la bannière figée (Time.deltaTime=0) bloque les raycasts si elle reste active
        // - le canvas du HUD bloque lui aussi les clics sur l'écran de fin
        CombatHUDManager.Instance?.HideBannerImmediate();
        if (combatHUD != null) combatHUD.SetActive(false);
        if (combatVignette != null) combatVignette.SetActive(false);

        if (combatEndScreen != null)
            combatEndScreen.ShowVictory();
    }

    public void TriggerDefeat()
    {
        PlayerStatsManager.Instance?.RegisterDeath();

        if (movementSystem != null)
            movementSystem.StopMovementPhase();

        // Cacher la bannière, le HUD et la vignette avant de figer le temps
        CombatHUDManager.Instance?.HideBannerImmediate();
        if (combatHUD != null) combatHUD.SetActive(false);
        if (combatVignette != null) combatVignette.SetActive(false);

        if (combatEndScreen != null)
            combatEndScreen.ShowDefeat();

        Debug.Log("[GridCombatManager] Défaite !");
    }

    public void RestartCombat()
    {
        // Réactiver le HUD (il a été caché avant ShowDefeat pour débloquer les clics)
        if (combatHUD != null) combatHUD.SetActive(true);

        HeroVisual heroVisual = heroObject.GetComponentInChildren<HeroVisual>();
        OppVisual  oppVisual  = oppObject != null ? oppObject.GetComponentInChildren<OppVisual>() : null;

        // Libérer les cases occupées en fin de combat avant de replacer les personnages
        if (heroVisual != null)
        {
            CombatCell oldHeroCell = combatGrid.GetCell(heroVisual.currentCell);
            if (oldHeroCell != null) oldHeroCell.SetOccupied(false);
        }
        if (oppVisual != null)
        {
            CombatCell oldOppCell = combatGrid.GetCell(oppVisual.currentCell);
            if (oldOppCell != null) oldOppCell.SetOccupied(false);
        }

        if (heroVisual != null) heroVisual.ResetStats();
        if (oppVisual  != null) oppVisual.ResetStats();

        if (oppObject != null)
        {
            OppAI oppAI = oppObject.GetComponent<OppAI>();
            if (oppAI != null) oppAI.ResetForCombat();
        }

        PlaceHeroOnGrid();
        PlaceOppOnGrid();

        // Rebrancher le facing pour la nouvelle partie
        if (heroVisual != null && oppVisual != null)
        {
            heroVisual.SetFaceTarget(oppVisual.transform);
            oppVisual.SetFaceTarget(heroVisual.transform);
        }

        // Remet à jour tous les indicateurs immédiatement (PA, PM, vies)
        CombatHUDManager.Instance?.ForceRefreshHUD();
        // Réinitialiser les bonus accumulés lors du combat précédent
        CombatHUDManager.Instance?.ResetCombatBonuses();
        movementSystem?.ResetBonusPM();

        CombatHUDManager.Instance?.UpdateHealthBars();

        if (heroVisual != null && movementSystem != null)
            movementSystem.StartMovementPhase(heroVisual);

        CombatManager.Instance?.StartPlayerTurn();
    }

    // Appelé par NPCInteract pour lancer un combat depuis un dialogue (sans proximité)
    public void StartCombatWithMonster(GameObject monster)
    {
        if (isInCombat || monster == null) return;
        monster.SetActive(true);
        oppObject = monster;
        EnterCombat();
    }

    private void OnGUI()
    {
        if (!isInCombat && !DebugGridPreview.IsPreviewActive)
        {
            GameObject nearby = GetNearbyOpp();
            if (nearby != null)
            {
                if (GUI.Button(new Rect(10, 10, 150, 40), "Lancer le combat"))
                {
                    // On mémorise le monstre contre lequel on se bat
                    oppObject = nearby;
                    EnterCombat();
                }
            }
        }
    }

    public void ExitCombatVictory()
    {
        // Réactiver le HUD avant ExitCombat (il a été caché avant ShowVictory)
        if (combatHUD != null) combatHUD.SetActive(true);

        // Notifier le système de quête avec le tag du monstre vaincu
        if (oppObject != null)
        {
            QuestManager.Instance?.OnMonsterKilled(oppObject.tag);
            // Sécurité : si le tag Unity ne correspond pas exactement, on force la complétion
            if (oppObject.CompareTag("ZombieKing"))
                QuestManager.Instance?.ForceCompleteQuest3();
        }
        ExitCombat();

        bool neverRespawn = oppObject != null &&
                            (oppObject.CompareTag("BossOpp") || oppObject.CompareTag("ZombieKing"));
        if (neverRespawn)
        {
            oppObject.SetActive(false);
            if (oppObject.CompareTag("BossOpp"))
                CreditsScreen.Show();
        }
        else
            StartCoroutine(RespawnOppCoroutine());
    }

    private IEnumerator RespawnOppCoroutine()
    {
        if (oppObject == null) yield break;

        oppObject.SetActive(false);
        yield return new WaitForSeconds(5f);

        // Si un nouveau combat a été lancé entre-temps, ne pas écraser la position combat
        if (isInCombat) yield break;

        oppObject.transform.position = preCombatOppPosition;
        oppObject.GetComponentInChildren<OppVisual>()?.ResetStats();
        oppObject.SetActive(true);
        Debug.Log("[GridCombatManager] OPP réapparu à sa position de départ.");
    }

    // ─── Helpers : activation / désactivation des personnages ────────────────

    private void DisableHeroForCombat()
    {
        HeroController ctrl = heroObject.GetComponent<HeroController>();
        if (ctrl == null) return;
        ctrl.enabled = false;
        Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.constraints = RigidbodyConstraints2D.FreezeAll; }
    }

    private void DisableOppForCombat()
    {
        if (oppObject == null) return;
        OppController ctrl = oppObject.GetComponent<OppController>();
        if (ctrl != null) { ctrl.StopRoaming(); ctrl.enabled = false; }
        Rigidbody2D rb = oppObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.constraints = RigidbodyConstraints2D.FreezeAll; }
    }

    private void EnableHeroAfterCombat()
    {
        HeroVisual visual = heroObject.GetComponentInChildren<HeroVisual>();
        visual?.SetFaceTarget(null);
        visual?.ResetStats();
        HeroController ctrl = heroObject.GetComponent<HeroController>();
        if (ctrl != null) ctrl.enabled = true;
        heroObject.transform.position = preCombatHeroPosition;
        Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.constraints = RigidbodyConstraints2D.FreezeRotation; rb.linearVelocity = Vector2.zero; }
    }

    private void EnableOppAfterCombat()
    {
        if (oppObject == null) return;
        // Arrêter le tour de l'OPP s'il était en cours (sinon la coroutine continue
        // de déplacer le monstre même après la fin du combat).
        oppObject.GetComponent<OppAI>()?.ResetForCombat();
        // Relancer la patrouille du boss (ResetForCombat tue toutes les coroutines)
        oppObject.GetComponent<BossOppAI>()?.RestartPatrol();
        OppVisual visual = oppObject.GetComponentInChildren<OppVisual>();
        visual?.SetFaceTarget(null);
        OppController ctrl = oppObject.GetComponent<OppController>();
        if (ctrl != null) ctrl.enabled = true;
        oppObject.transform.position = preCombatOppPosition;
        Rigidbody2D rb = oppObject.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.constraints = RigidbodyConstraints2D.FreezeRotation; rb.linearVelocity = Vector2.zero; }
        // Forcer l'animation idle APRÈS la réactivation du contrôleur,
        // sinon OppController relance Walk immédiatement.
        oppObject.GetComponentInChildren<OppVisual>()?.PlayPause();
    }
}