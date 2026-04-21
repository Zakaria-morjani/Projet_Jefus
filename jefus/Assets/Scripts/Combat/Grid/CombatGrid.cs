using System.Collections.Generic; // Nécessaire pour List<>
using UnityEngine;                 // Nécessaire pour MonoBehaviour, Vector2Int, etc.
using UnityEngine.Tilemaps;        // Nécessaire pour Tilemap, le système de tuiles Unity

// CombatGrid est le cerveau de la grille de combat.

// Responsabilités :
//   1. Calculer la taille et la position de la grille depuis
//      ce que la caméra voit 
//   2. Créer le tableau 2D de CombatCell
//   3. Détecter automatiquement les obstacles depuis les tilemaps
//   4. Placer les cases bonus définies dans le SO
//   5. Répondre aux questions des autres scripts :
//      "quelle case est à (x,y) ?", "est-ce dans la grille ?"
//      "quelle est la position monde de cette case ?"
public class CombatGrid : MonoBehaviour
{

    [SerializeField]
    private CombatGridConfigSO config;

    [SerializeField]
    private Tilemap[] obstacleTilemaps;
    // Tilemap[] = un tableau de tilemaps. On peut en mettre plusieurs et le script vérifiera chacun d'eux pour détecter les obstacles.

    [SerializeField]
    [Tooltip("Le composant Grid Unity déjà présent dans ta scène (objet 'Grid' dans la Hierarchy). " +
             "Sert à convertir des coordonnées logiques (3,5) en position monde (x:3.0, y:5.0).")]
    private Grid unityGrid;
    // Grid (avec un G majuscule) = le composant Unity sur l'objet Grid de la scène.
    // À ne pas confondre avec notre CombatGrid (le script qu'on est en train d'écrire).

    [SerializeField]
    private Camera combatCamera;

    // Le tableau 2D de cases.
    // "private" → seul CombatGrid peut modifier ce tableau.
    // Les autres scripts passent par GetCell() pour lire une case.
    private CombatCell[,] cells;

    // gridOrigin = coordonnée tilemap Unity de la case qui correspond à notre case logique (0,0).Calculée automatiquement depuis la position de la caméra.

    private Vector2Int gridOrigin;


    // "public" → les autres scripts peuvent lire Width/Height.
    // "private set" → seul CombatGrid peut les modifier.
    public int Width { get; private set; }
    public int Height { get; private set; }

    
    // C'est ici qu'on initialise la grille car les autres
    private void Awake()
    {
        Initialize();
    }

    // Initialize() construit toute la grille en 4 étapes.
    public void Initialize()
    {
        //  calculer la taille et la position depuis la caméra
        CalculateGridBoundsFromCamera();

        // créer le tableau et remplir avec des cases normales
        cells = new CombatCell[Width, Height];

        // On parcourt toutes les colonnes (x) et toutes les lignes (y)
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                // new Vector2Int(x,y) = les coordonnées logiques de cette case
                // CellType.Normal = case libre par défaut
                cells[x, y] = new CombatCell(new Vector2Int(x, y), CellType.Normal);
            }
        }

        //  remplacer les cases par des obstacles là où les tilemaps ont des tuiles bloquantes
        DetectObstaclesFromTilemaps();

        // remplacer certaines cases normales par des cases bonus selon ce qui est défini dans le ScriptableObject
        PlaceBonusTiles();

        Debug.Log($"Grille initialisée : {Width}x{Height} cases, origine tilemap : {gridOrigin}");
    }

    // CalculateGridBoundsFromCamera() détermine automatiquement quelle zone de la tilemap est visible à l'écran.
    //
    // La caméra Unity 2D est "orthographique" (pas de perspective).
    //   - orthographicSize = la moitié de la hauteur visible
    //     en unités monde. Ex : 5.0 = on voit 10 unités de haut.
    //   - aspect = largeur ÷ hauteur de l'écran (ex : 1.78 pour 16:9)
    //   - transform.position = le centre de ce que la caméra voit
    // On calcule les coins de la vue, on les convertit en coordonnées tilemap, et on en déduit taille + origine.
    private void CalculateGridBoundsFromCamera()
    {
        // Demi-hauteur visible en unités monde
        float camHalfHeight = combatCamera.orthographicSize;

        // Demi-largeur visible = demi-hauteur × ratio largeur/hauteur
        float camHalfWidth = camHalfHeight * combatCamera.aspect;

        // Position centrale de la caméra dans le monde
        Vector3 camPos = combatCamera.transform.position;

        // Coin bas-gauche de ce que la caméra voit (en unités monde)
        Vector3 bottomLeft = new Vector3(
            camPos.x - camHalfWidth,   // bord gauche
            camPos.y - camHalfHeight,  // bord bas
            0                          // z=0 en 2D
        );

        // Coin haut-droit de ce que la caméra voit (en unités monde)
        Vector3 topRight = new Vector3(
            camPos.x + camHalfWidth,   // bord droit
            camPos.y + camHalfHeight,  // bord haut
            0
        );

        // WorldToCell() convertit une position monde (float)en coordonnée de cellule tilemap (int).
        // C'est le composant Grid Unity qui fait ce calcul.
        Vector3Int cellBottomLeft = unityGrid.WorldToCell(bottomLeft);
        Vector3Int cellTopRight = unityGrid.WorldToCell(topRight);

        // L'origine de notre grille = case en bas-à-gauche de la vue
        gridOrigin = new Vector2Int(cellBottomLeft.x, cellBottomLeft.y);

        // La taille = différence entre le coin haut-droit et bas-gauche.
        // +1 pour inclure la case partiellement visible sur le bord droit/haut :
        // WorldToCell retourne la case qui contient le point, mais si le bord
        // de la caméra est au milieu d'une case, cette case est visible sans être comptée.
        Width  = cellTopRight.x - cellBottomLeft.x + 1;
        Height = cellTopRight.y - cellBottomLeft.y + 1;

        Debug.Log($"Caméra → grille de {Width}x{Height} cases, origine : {gridOrigin}");
    }

    // DetectObstaclesFromTilemaps() parcourt chaque case de la grille et vérifie si un des tilemaps obstacles a une tuile à cet endroit. Si oui → la case devient un Obstacle.
    private void DetectObstaclesFromTilemaps()
    {
        if (obstacleTilemaps == null || obstacleTilemaps.Length == 0)
            return;

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                // Convertir les coordonnées logiques (x,y) de notre grille
                // en coordonnées tilemap Unity (en ajoutant gridOrigin).
                Vector3Int tilemapCell = new Vector3Int(
                    gridOrigin.x + x,
                    gridOrigin.y + y,
                    0
                );

                // Vérifier chaque tilemap obstacle un par un
                foreach (Tilemap tilemap in obstacleTilemaps)
                {
                    // Sécurité : ignorer les slots vides dans le tableau Inspector
                    if (tilemap == null) continue;

                    // HasTile() retourne true s'il y a une tuile à cette position
                    if (tilemap.HasTile(tilemapCell))
                    {
                        // Il y a un obstacle ici → on recrée la case en Obstacle
                        cells[x, y] = new CombatCell(
                            new Vector2Int(x, y),
                            CellType.Obstacle
                        );
                        break;
                    }
                }
            }
        }
    }

    // PlaceBonusTiles() lit la liste de bonus dans le SO et transforme les cases correspondantes en cases Bonus.
    //
    // Les bonus sont stockés en coordonnées TILEMAP (position fixe sur la map).
    // On les convertit en coordonnées logiques (relatives à la grille) en soustrayant gridOrigin.
    // Ainsi le bonus reste toujours au même endroit sur la map, peu importe où est le joueur.
    private void PlaceBonusTiles()
    {
        // On parcourt chaque bonus défini dans le ScriptableObject
        foreach (BonusTileDef bonus in config.bonusTiles)
        {
            // Convertir les coordonnées tilemap fixes en coordonnées logiques de la grille.
            // gridOrigin = coin bas-gauche de la grille dans la tilemap.
            // Exemple : bonus à tilemap (10,5), gridOrigin (8,3) → logique (2,2)
            Vector2Int logicalCoords = new Vector2Int(
                bonus.tilemapCell.x - gridOrigin.x,
                bonus.tilemapCell.y - gridOrigin.y
            );

            // Vérifier que cette case est visible dans la grille actuelle.
            // Si le joueur est loin du bonus, il sera hors de la grille → on l'ignore.
            if (!IsInBounds(logicalCoords))
            {
                // Pas d'erreur — c'est normal si le joueur est loin du bonus
                Debug.Log($"Bonus en ({bonus.tilemapCell.x},{bonus.tilemapCell.y}) hors de la grille actuelle, ignoré.");
                continue;
            }

            // Remplacer la case normale par une case bonus
            cells[logicalCoords.x, logicalCoords.y] = new CombatCell(
                logicalCoords,
                CellType.Bonus,
                bonus.type,
                bonus.value
            );
        }
    }

    // GetCell() retourne la case à la coordonnée demandée.
    // Retourne null si la coordonnée est hors limites.
    
    // C'est la méthode principale utilisée par tous les autres systèmes (déplacement, attaque, IA du monstre...).
    public CombatCell GetCell(Vector2Int coords)
    {
        // On vérifie toujours les limites avant d'accéder au tableau pour éviter un IndexOutOfRangeException (crash)
        if (!IsInBounds(coords))
            return null; // null = "aucune case ici"

        return cells[coords.x, coords.y];
    }

    // IsInBounds() vérifie qu'une coordonnée est dans la grille.Retourne true si valide, false sinon.
    public bool IsInBounds(Vector2Int coords)
    {
        // coords.x doit être entre 0 et Width-1
        // coords.y doit être entre 0 et Height-1
        return coords.x >= 0 && coords.x < Width &&
               coords.y >= 0 && coords.y < Height;
    }

    // WorldToCell() convertit un clic souris (position monde) en coordonnées logiques de la grille.
    // Retourne null si la position est hors de la grille.
    // Utilisé par MovementSystem pour identifier la case cliquée.
    public Vector2Int? WorldToCell(Vector3 worldPos)
    {
        Vector3Int tilemapCell = unityGrid.WorldToCell(worldPos);
        Vector2Int logicalCell = new Vector2Int(
            tilemapCell.x - gridOrigin.x,
            tilemapCell.y - gridOrigin.y
        );
        if (!IsInBounds(logicalCell)) return null;
        return logicalCell;
    }

    // CellToWorld() convertit des coordonnées logiques (x,y)en position dans le monde Unity (Vector3).
    //
    // GetCellCenterWorld() retourne le CENTRE de la case (pas le coin bas-gauche), ce qu'on veut pour centrer les sprites des personnages sur leur case.
    public Vector3 CellToWorld(Vector2Int coords)
    {
        // D'abord convertir les coords logiques en coords tilemap Unity
        // en ajoutant l'origine
        Vector3Int tilemapCell = new Vector3Int(
            gridOrigin.x + coords.x,
            gridOrigin.y + coords.y,
            0
        );

        // Puis demander au Grid Unity la position monde du centre de cette case
        return unityGrid.GetCellCenterWorld(tilemapCell);
    }

    // --------------------------------------------------------
    // GetNeighbors() retourne les cases adjacentes d'une case.On regarde les 4 directions : haut, bas, gauche, droite.    
    // Utilisé par le pathfinding pour explorer les cases voisines lors du calcul des déplacements possibles.
    public List<CombatCell> GetNeighbors(Vector2Int coords)
    {
        // List<CombatCell> = liste dynamique, taille variable (entre 2 et 4)
        List<CombatCell> neighbors = new List<CombatCell>();

        // Les 4 directions cardinales
        // Vector2Int.up    = (0, +1) = case au-dessus
        // Vector2Int.down  = (0, -1) = case en-dessous
        // Vector2Int.left  = (-1, 0) = case à gauche
        // Vector2Int.right = (+1, 0) = case à droite
        Vector2Int[] directions = {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (Vector2Int dir in directions)
        {
            // coords + dir = coordonnées de la case voisine dans cette direction
            Vector2Int neighborCoords = coords + dir;

            // On n'ajoute le voisin que s'il est dans la grille
            // (les cases sur les bords n'ont que 2 ou 3 voisins)
            if (IsInBounds(neighborCoords))
                neighbors.Add(cells[neighborCoords.x, neighborCoords.y]);
        }

        return neighbors;
    }
}
