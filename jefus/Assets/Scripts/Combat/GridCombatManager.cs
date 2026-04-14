using UnityEngine;

// CombatManager gère le démarrage et l'arrêt du mode combat.
public class GridCombatManager : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;

    [SerializeField] private CombatGridView combatGridView;

    [SerializeField] private GameObject heroObject;

    [SerializeField] private CombatGridConfigSO config;

    // Est-ce qu'on est actuellement en mode combat ?
    private bool isInCombat = false;

    private void Start()
    {
        // Au démarrage → cacher la grille complètement
        // On la montre seulement quand le combat commence
        SetGridVisible(false);
    }

    // EnterCombat() démarre le mode combat.

    public void EnterCombat()
    {
        if (isInCombat) return;
        isInCombat = true;

        // Afficher la grille
        SetGridVisible(true);

        // Placer le héros sur sa case de départ
        PlaceHeroOnGrid();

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

        // Convertir les coordonnées logiques en position monde
        Vector3 worldPos = combatGrid.CellToWorld(startCell);

        // Positionner visuellement le héros au centre de la case
        heroObject.transform.position = worldPos;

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

    // SetGridVisible() affiche ou cache tous les GameObjects
    // de la grille en activant/désactivant leur SpriteRenderer.
    private void SetGridVisible(bool visible)
    {
        // On active/désactive le GameObject parent de la grille
        // CombatGridView crée un enfant "CombatGrid_Cells" qui
        // contient tous les GameObjects des cases
        Transform cellsParent = combatGridView.transform.Find("CombatGrid_Cells");
        if (cellsParent != null)
            cellsParent.gameObject.SetActive(visible);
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
