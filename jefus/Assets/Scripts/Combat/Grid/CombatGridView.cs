using UnityEngine;
// CombatGridView s'occupe UNIQUEMENT de l'affichage visuel
// de la grille. Il ne contient aucune logique de jeu.
//
// Principe de séparation des responsabilités :
//   - CombatGrid  → les données (tableau de cases, obstacles...)
//   - CombatGridView → l'affichage (GameObjects, couleurs, sprites)

// Pour chaque case, CombatGridView crée un GameObject avecun SpriteRenderer. La couleur dépend du type de case :
//   - Normal   → couleur claire et transparente
//   - Obstacle → couleur foncée
//   - Bonus    → couleur dorée

// Plus tard, ce script servira aussi à colorier les cases
// en bleu (déplacement possible) ou rouge (portée de sort).
public class CombatGridView : MonoBehaviour
{
    [SerializeField]
    private CombatGrid combatGrid;

    [SerializeField]
    private Sprite cellSprite;

    // Couleurs des cases selon leur type.
    // On les expose dans l'Inspector pour pouvoir les ajuster
    // facilement sans toucher au code.
  
    [Header("Couleurs des cases")]

    [Tooltip("Couleur des cases normales (libres). " +
             "Conseil : blanc très transparent pour juste voir la grille.")]
    public Color normalColor = new Color(1f, 1f, 1f, 0.15f);
    // new Color(r, g, b, a) : valeurs entre 0 et 1
    // (1,1,1,0.15) = blanc à 15% d'opacité

    [Tooltip("Couleur des cases obstacles (arbres, murs...). " +
             "Conseil : rouge ou gris foncé semi-transparent.")]
    public Color obstacleColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);
    // (0.3,0.3,0.3,0.5) = gris foncé à 50% d'opacité

    [Tooltip("Couleur des cases bonus. " +
             "Conseil : jaune/doré pour être bien visible.")]
    public Color bonusColor = new Color(1f, 0.85f, 0f, 0.6f);
    // (1, 0.85, 0, 0.6) = doré à 60% d'opacité

    // Sorting Order = l'ordre d'affichage des sprites en 2D.Plus la valeur est grande, plus le sprite est affiché par-dessus les autres.
    // Nos tilemaps ont des ordres entre 0 et 6.
    // On met 10 pour être au-dessus de tous les tilemaps,
    // mais en-dessous des personnages (qui seront à 20+).
    [Header("Affichage")]

    [Tooltip("Ordre d'affichage de la grille. Doit être supérieur " +
             "au Sorting Order de tous tes tilemaps (généralement entre 0 et 6). " +
             "Valeur recommandée : 10.")]
    public int sortingOrder = 10;

    // Référence au GameObject parent qui contiendra toutes
    // les cases. On regroupe tous les GameObjects de cases
    // sous un seul parent pour garder la Hierarchy propre.
    // Créé automatiquement dans BuildView().
    private GameObject cellsParent;

    // ATTENTION : l'ordre d'exécution entre Awake() de différents scripts n'est pas garanti par défaut dans Unity.

    private void Start()
    {
        BuildView();
    }

    // BuildView() crée un GameObject par case de la grille.
    // Chaque GameObject a un SpriteRenderer avec la couleur
    // correspondant au type de la case.
    public void BuildView()
    {
        // Créer un GameObject parent pour regrouper toutes les cases
        // Ça évite d'avoir 200 GameObjects à la racine de la Hierarchy
        cellsParent = new GameObject("CombatGrid_Cells");

        // Placer le parent sous notre propre GameObject dans la Hierarchy
        cellsParent.transform.SetParent(transform);

        // Parcourir toutes les cases de la grille
        for (int x = 0; x < combatGrid.Width; x++)
        {
            for (int y = 0; y < combatGrid.Height; y++)
            {
                // Récupérer les données de cette case
                CombatCell cell = combatGrid.GetCell(new Vector2Int(x, y));

                // Créer le GameObject visuel pour cette case
                CreateCellObject(cell);
            }
        }

        Debug.Log($"CombatGridView : {combatGrid.Width * combatGrid.Height} cases créées.");
    }

    // CreateCellObject() crée le GameObject visuel d'une case.
    // Chaque case = 1 GameObject avec 1 SpriteRenderer.
    private void CreateCellObject(CombatCell cell)
    {
        // Créer un nouveau GameObject vide
        // Le nom inclut les coordonnées pour s'y retrouver dans la Hierarchy
        GameObject cellObject = new GameObject($"Cell_{cell.Coords.x}_{cell.Coords.y}");

        // Placer ce GameObject sous le parent commun
        cellObject.transform.SetParent(cellsParent.transform);

        // Positionner le GameObject au centre de la case dans le monde
        // CellToWorld() calcule la position monde depuis les coordonnées logiques
        cellObject.transform.position = combatGrid.CellToWorld(cell.Coords);

        // Ajouter un SpriteRenderer au GameObject.
        // SpriteRenderer = le composant Unity qui affiche un sprite 2D.
        // AddComponent<T>() ajoute un composant et retourne sa référence.
        SpriteRenderer sr = cellObject.AddComponent<SpriteRenderer>();

        // Assigner le sprite (le carré qu'on a mis dans l'Inspector)
        sr.sprite = cellSprite;

        // Définir l'ordre d'affichage (au-dessus des tilemaps)
        sr.sortingOrder = sortingOrder;

        // Choisir la couleur selon le type de la case
        sr.color = GetColorForCell(cell);
    }

    // GetColorForCell() retourne la couleur correspondant au type d'une case.
    

    private Color GetColorForCell(CombatCell cell)
    {
        switch (cell.Type)
        {
            case CellType.Obstacle:
                return obstacleColor;

            case CellType.Bonus:
                return bonusColor;

            case CellType.Normal:
            default:
                // "default" = tous les cas non couverts ci-dessus
                return normalColor;
        }
    }

    // HighlightCells() colorie une liste de cases dans une couleur.
    // Sera utilisé plus tard pour :
    //   - Cases de déplacement → bleu
    //   - Cases de portée de sort → rouge
    
    // On ne l'utilise pas encore dans la Story 3, mais on la
    // prépare maintenant pour ne pas refaire BuildView() plus tard.
    public void HighlightCells(System.Collections.Generic.List<Vector2Int> coords, Color color)
    {
        // Pour chaque coordonnée demandée, trouver le SpriteRenderer
        // et changer sa couleur
        foreach (Transform child in cellsParent.transform)
        {
            // Le nom du GameObject est "Cell_X_Y" — on parse les coordonnées
            // depuis le nom pour retrouver le bon objet
            foreach (Vector2Int coord in coords)
            {
                if (child.name == $"Cell_{coord.x}_{coord.y}")
                {
                    SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                    if (sr != null)
                        sr.color = color;
                }
            }
        }
    }

    // ClearHighlights() remet toutes les cases à leur couleur
    // d'origine selon leur type.
    // Appelé quand on annule une sélection ou qu'on change de mode.
    public void ClearHighlights()
    {
        foreach (Transform child in cellsParent.transform)
        {
            SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
            if (sr == null) continue;

            // Retrouver les coordonnées depuis le nom "Cell_X_Y"
            string[] parts = child.name.Split('_');
            if (parts.Length < 3) continue;

            // int.Parse() convertit une string ("3") en entier (3)
            int x = int.Parse(parts[1]);
            int y = int.Parse(parts[2]);

            CombatCell cell = combatGrid.GetCell(new Vector2Int(x, y));
            if (cell != null)
                sr.color = GetColorForCell(cell);
        }
    }
}
