using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// CombatGrid est le cerveau de la grille de combat.
public class CombatGrid : MonoBehaviour
{
    [SerializeField]
    private CombatGridConfigSO config;

    [Header("Configuration des Couches")]
    [SerializeField]
    [Tooltip("La couche qui représente le sol marchable (ex: l'île). Toute absence de tuile ici sera un obstacle.")]
    private Tilemap groundTilemap;

    [SerializeField]
    [Tooltip("Tableau des tilemaps contenant des obstacles supplémentaires (arbres, murs, rochers).")]
    private Tilemap[] obstacleTilemaps;

    [SerializeField]
    [Tooltip("Le composant Grid Unity parent des Tilemaps.")]
    private Grid unityGrid;

    [SerializeField]
    private Camera combatCamera;

    [Header("Marges de grille (en cases)")]
    [SerializeField]
    [Tooltip("Cases à enlever en haut de la grille pour laisser une marge. 1 = 1 case libre en haut.")]
    private int topRowsToRemove = 1;

    [SerializeField]
    [Tooltip("Cases à enlever en bas de la grille pour laisser une marge. 1 = 1 case libre en bas.")]
    private int bottomRowsToRemove = 1;

    [SerializeField]
    [Range(0f, 0.5f)]
    [Tooltip("Fraction de la hauteur caméra occupée par le HUD en bas de l'écran (0 = pas de marge, 0.28 ≈ 28%). Exclut la zone HUD du calcul des bounds de la grille.")]
    private float hudBottomFraction = 0.28f;

    private CombatCell[,] cells;
    private Vector2Int gridOrigin;

    public int Width { get; private set; }
    public int Height { get; private set; }

    private void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        // 1. Calculer les limites en intersectant la vue caméra et le sol
        CalculateGridBoundsFromCamera();

        // 2. Initialiser le tableau
        cells = new CombatCell[Width, Height];

        // 3. Remplir avec des cases normales par défaut
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                cells[x, y] = new CombatCell(new Vector2Int(x, y), CellType.Normal);
            }
        }

        // 4. Détecter le vide (eau) et les obstacles (arbres/murs)
        DetectObstaclesFromTilemaps();

        // 5. Placer les bonus
        PlaceBonusTiles();

        Debug.Log($"Grille initialisée : {Width}x{Height} cases, origine tilemap : {gridOrigin}");
    }

    private void CalculateGridBoundsFromCamera()
    {
        // Calculer les limites de ce que la caméra voit
        float camHalfHeight = combatCamera.orthographicSize;
        float camHalfWidth = camHalfHeight * combatCamera.aspect;
        Vector3 camPos = combatCamera.transform.position;

        // Remonter la borne basse de la grille pour exclure la zone HUD
        float hudWorldHeight = 2f * camHalfHeight * hudBottomFraction;

        Vector3Int camBottomLeft = unityGrid.WorldToCell(new Vector3(camPos.x - camHalfWidth, camPos.y - camHalfHeight + hudWorldHeight, 0));
        Vector3Int camTopRight   = unityGrid.WorldToCell(new Vector3(camPos.x + camHalfWidth,  camPos.y + camHalfHeight, 0));

        // Obtenir les limites réelles du sol (l'île)
        groundTilemap.CompressBounds();
        BoundsInt groundBounds = groundTilemap.cellBounds;

        // Intersection : On contraint la grille de la caméra aux limites du sol
        int finalStartX = Mathf.Max(camBottomLeft.x, groundBounds.xMin);
        int finalStartY = Mathf.Max(camBottomLeft.y, groundBounds.yMin);
        int finalEndX = Mathf.Min(camTopRight.x, groundBounds.xMax);
        int finalEndY = Mathf.Min(camTopRight.y, groundBounds.yMax);

        // Dimensions brutes visibles (intersection caméra + tilemap)
        int rawWidth  = Mathf.Max(0, finalEndX - finalStartX + 1);
        int rawHeight = Mathf.Max(0, finalEndY - finalStartY + 1);

        // Largeur finale (22 cases max)
        Width = Mathf.Min(rawWidth, 22);

        // Hauteur finale = rawHeight moins les marges explicites en haut ET en bas.
        // Ex : topRowsToRemove=1, bottomRowsToRemove=1 → 1 case libre en haut + 1 en bas.
        Height = Mathf.Max(1, rawHeight - topRowsToRemove - bottomRowsToRemove);

        // Centrage horizontal si la largeur a été réduite à 22
        int offsetX = (rawWidth - Width) / 2;

        // Centrage vertical : (rawHeight - Height) / 2 positionne automatiquement
        // la grille avec les marges égales en haut et en bas selon les paramètres.
        int offsetY = (rawHeight - Height) / 2;

        gridOrigin = new Vector2Int(finalStartX + offsetX, finalStartY + offsetY);
    }

    private void DetectObstaclesFromTilemaps()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                Vector3Int tilemapCell = new Vector3Int(
                    gridOrigin.x + x,
                    gridOrigin.y + y,
                    0
                );

                // ÉTAPE 1 : Si le sol n'existe pas à cet endroit (vide/eau), c'est un obstacle
                if (!groundTilemap.HasTile(tilemapCell))
                {
                    cells[x, y] = new CombatCell(new Vector2Int(x, y), CellType.Obstacle);
                    continue;
                }

                // ÉTAPE 2 : Vérifier les tilemaps d'obstacles spécifiques
                foreach (Tilemap tilemap in obstacleTilemaps)
                {
                    if (tilemap != null && tilemap.HasTile(tilemapCell))
                    {
                        cells[x, y] = new CombatCell(new Vector2Int(x, y), CellType.Obstacle);
                        break;
                    }
                }
            }
        }
    }

    private void PlaceBonusTiles()
    {
        // ─── 1. Bonus définis manuellement dans le ScriptableObject ───
        foreach (BonusTileDef bonus in config.bonusTiles)
        {
            Vector2Int logicalCoords = new Vector2Int(
                bonus.tilemapCell.x - gridOrigin.x,
                bonus.tilemapCell.y - gridOrigin.y
            );

            if (!IsInBounds(logicalCoords)) continue;
            if (cells[logicalCoords.x, logicalCoords.y].Type == CellType.Obstacle) continue;

            cells[logicalCoords.x, logicalCoords.y] = new CombatCell(
                logicalCoords,
                CellType.Bonus,
                bonus.type,
                bonus.value
            );
        }

        // ─── 2. Compléter jusqu'à 3 bonus — on compte ceux RÉELLEMENT placés dans les cells ───
        int placed = 0;
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (cells[x, y] != null && cells[x, y].Type == CellType.Bonus)
                    placed++;

        int manque = 3 - placed;
        if (manque > 0)
            GenerateRandomBonuses(manque);
    }

    // Génère `count` bonus sur des cases normales aléatoires, bien espacées.
    // On part d'un pool global (pas des zones fixes) pour gérer les maps avec beaucoup d'obstacles.
    private void GenerateRandomBonuses(int count)
    {
        BonusTileType[] types  = { BonusTileType.MovementPoints, BonusTileType.ActionPoints, BonusTileType.SpellDamage };
        int[]           values = { 2, 1, 5 };

        // Toutes les cases normales sans exception
        List<Vector2Int> pool = new List<Vector2Int>();
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (cells[x, y] != null && cells[x, y].Type == CellType.Normal)
                    pool.Add(new Vector2Int(x, y));

        if (pool.Count == 0) { Debug.LogWarning("[CombatGrid] Aucune case normale pour les bonus !"); return; }

        // Shuffle
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            Vector2Int tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
        }

        int placed = Mathf.Min(count, pool.Count);
        for (int i = 0; i < placed; i++)
        {
            cells[pool[i].x, pool[i].y] = new CombatCell(pool[i], CellType.Bonus, types[i], values[i]);
            Debug.Log($"[CombatGrid] Bonus {types[i]} (+{values[i]}) sur {pool[i]}");
        }
    }

    public CombatCell GetCell(Vector2Int coords)
    {
        if (!IsInBounds(coords)) return null;
        return cells[coords.x, coords.y];
    }

    public bool IsInBounds(Vector2Int coords)
    {
        return coords.x >= 0 && coords.x < Width &&
               coords.y >= 0 && coords.y < Height;
    }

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

    public Vector3 CellToWorld(Vector2Int coords)
    {
        Vector3Int tilemapCell = new Vector3Int(
            gridOrigin.x + coords.x,
            gridOrigin.y + coords.y,
            0
        );
        return unityGrid.GetCellCenterWorld(tilemapCell);
    }

    public List<CombatCell> GetNeighbors(Vector2Int coords)
    {
        List<CombatCell> neighbors = new List<CombatCell>();
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        foreach (Vector2Int dir in directions)
        {
            Vector2Int neighborCoords = coords + dir;
            if (IsInBounds(neighborCoords))
                neighbors.Add(cells[neighborCoords.x, neighborCoords.y]);
        }
        return neighbors;
    }
}