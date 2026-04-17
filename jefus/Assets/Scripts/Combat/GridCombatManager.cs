using UnityEngine;

// CombatManager gère le démarrage et l'arrêt du mode combat.
public class GridCombatManager : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;

    [SerializeField] private CombatGridView combatGridView;

    [SerializeField] private GameObject heroObject;

    [SerializeField] private CombatGridConfigSO config;

    [Header("UI")] // <-- Nouvelle section
    [SerializeField] private GameObject combatHUD;

    // Référence à la caméra qui suit le joueur —
    // on la snappe sur le joueur avant de recalculer la grille
    [SerializeField] private CameraFollow cameraFollow;

    // Est-ce qu'on est actuellement en mode combat ?
    private bool isInCombat = false;

    // Position du héros au moment où le combat a commencé.
    // Utilisée pour le téléporter ici quand le combat se termine (comme Dofus).
    private Vector3 preCombatHeroPosition;

    private void Start()
    {
        // Au démarrage → cacher la grille complètement
        // On la montre seulement quand le combat commence
        SetGridVisible(false);

        // Cacher le HUD au démarrage
        if (combatHUD != null)
        {
            combatHUD.SetActive(false);
        }

    }

    // EnterCombat() démarre le mode combat.

    public void EnterCombat()
    {
        if (isInCombat) return;
        isInCombat = true;

        // Étape 1 : sauvegarder la position actuelle du héros.
        // On la restaurera à la fin du combat (comportement Dofus).
        preCombatHeroPosition = heroObject.transform.position;

        // Étape 2 : désactiver le mouvement clavier pendant le combat.
        // En combat, le héros se déplace avec des clics sur les cases.
        HeroController heroController = heroObject.GetComponent<HeroController>();
        if (heroController != null)
        {
            heroController.enabled = false;

            // Arrêter le rigidbody pour éviter que l'inertie continue
            Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        // Étape 3 : snapper la caméra instantanément sur le joueur,
        // puis la figer — en combat la caméra ne suit plus le héros.
        if (cameraFollow != null)
        {
            cameraFollow.SnapToTarget();
            cameraFollow.enabled = false; // fige la caméra pour tout le combat
            // NOUVEAU : Décaler la caméra vers le haut pour faire de la place au HUD
            // (Ajuste le "2f" selon tes préférences pour monter plus ou moins haut)
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position += new Vector3(0, 2f, 0);
            }
        }

        // Étape 4 : recalculer la grille depuis la nouvelle position caméra.
        // C'est ce qui centre la grille sur le joueur, pas sur le centre de la map.
        combatGrid.Initialize();

        // Étape 3 : reconstruire les GameObjects visuels des cases.
        // Nécessaire car les positions ont changé après le recalcul.
        combatGridView.RebuildView();

        // Étape 4 : afficher la grille
        SetGridVisible(true);

        // Étape 5 : placer le héros sur sa case de départ
        PlaceHeroOnGrid();

        // Étape 6 : Afficher l'interface de combat (HUD)
        if (combatHUD != null)
        {
            combatHUD.SetActive(true);
        }

        Debug.Log("Mode combat activé !");
    }

    // --------------------------------------------------------
    // ExitCombat() quitte le mode combat.
    // Pour l'instant non utilisé, préparé pour plus tard.
    // --------------------------------------------------------
    public void ExitCombat()
    {
        if (!isInCombat) return;
        isInCombat = false;

        SetGridVisible(false);

        // Cacher l'interface de combat
        if (combatHUD != null)
        {
            combatHUD.SetActive(false);
        }

        // Réactiver le mouvement clavier
        HeroController heroController = heroObject.GetComponent<HeroController>();
        if (heroController != null)
            heroController.enabled = true;

        // Retéléporter le héros à sa position d'avant le combat (comme Dofus)
        heroObject.transform.position = preCombatHeroPosition;

        // Remettre la vélocité à zéro pour éviter un départ en trombe
        Rigidbody2D rb = heroObject.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        // Réactiver le suivi caméra quand on quitte le combat
        if (cameraFollow != null)
            cameraFollow.enabled = true;

        Debug.Log("Mode combat terminé !");
    }

    // PlaceHeroOnGrid() positionne le héros sur la case
    // de départ définie dans le ScriptableObject
    private void PlaceHeroOnGrid()
    {
        // Récupérer la case de départ depuis la config
        Vector2Int startCell = config.heroStartCell;

        // Vérifier que la case est valide et accessible
        CombatCell cell = combatGrid.GetCell(startCell);
        if (cell == null || !cell.IsWalkable())
        {
            Debug.LogWarning($"Case de départ ({startCell}) invalide ! Vérifier la config.");
            return;
        }

        // Convertir les coordonnées logiques en position monde (centre de la case)
        Vector3 worldPos = combatGrid.CellToWorld(startCell);

        // Centrer le sprite sur la case.
        // Le pivot d'un sprite personnage est souvent en bas de l'image,
        // pas au centre — on calcule l'offset pour corriger ça automatiquement.
        heroObject.transform.position = worldPos;
        SpriteRenderer sr = heroObject.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            Sprite sprite = sr.sprite;

            // Pivot normalisé : 0 = bas, 0.5 = centre, 1 = haut
            float normalizedPivotX = sprite.pivot.x / sprite.rect.width;
            float normalizedPivotY = sprite.pivot.y / sprite.rect.height;

            // Taille du sprite en unités Unity (prend en compte le PPU et le scale)
            Vector2 spriteSize = sr.bounds.size;

            // Décalage à appliquer pour que le centre visuel du sprite
            // soit exactement sur le centre de la case
            float offsetX = (0.5f - normalizedPivotX) * spriteSize.x;
            float offsetY = (0.5f - normalizedPivotY) * spriteSize.y;

            heroObject.transform.position = worldPos - new Vector3(offsetX, offsetY, 0);
        }

        // Mettre à jour la case logique dans HeroVisual
        // On utilise SetCurrentCell() et non PlaceOnCell() car
        // PlaceOnCell() recalculerait la position avec cellSize
        // ce qui déplacerait le héros au mauvais endroit
        HeroVisual heroVisual = heroObject.GetComponent<HeroVisual>();
        if (heroVisual != null)
            heroVisual.SetCurrentCell(startCell);

        // Marquer la case comme occupée dans la grille
        cell.SetOccupied(true);

        Debug.Log($"Héros placé sur la case {startCell} → position monde {worldPos}");
    }

    // SetGridVisible() affiche ou cache la grille de combat.
    // On passe par SetVisible() de CombatGridView qui utilise
    // sa référence interne directe — plus fiable que Find().
    private void SetGridVisible(bool visible)
    {
        combatGridView.SetVisible(visible);
    }

    // OnGUI() affiche un bouton à l'écran 
    private void OnGUI()
    {
        if (!isInCombat)
        {
            // Bouton "Lancer le combat" en haut à gauche
            if (GUI.Button(new Rect(10, 10, 150, 40), "Lancer le combat"))
                EnterCombat();
        }
        else
        {
            // Bouton "Quitter le combat" pour revenir en exploration
            if (GUI.Button(new Rect(10, 10, 150, 40), "Quitter le combat"))
                ExitCombat();
        }
    }
}
