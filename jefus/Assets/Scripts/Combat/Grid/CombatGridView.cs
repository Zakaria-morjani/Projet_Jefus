using UnityEngine;
using System.Collections.Generic;

// ============================================================
// CombatGridView s'occupe de l'affichage visuel de la grille.
//
// Pour les cases normales : affiche seulement le contour
// (transparent à l'intérieur, bordure visible) — style Dofus.
// Pour les cases bonus : contour doré.
// Pour les cases obstacles : légèrement assombries.
// Pour le highlighting (déplacement/sort) : remplissage coloré.
// ============================================================
public class CombatGridView : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Référence au script CombatGrid")]
    private CombatGrid combatGrid;

    // On génère les sprites directement en code —
    // plus besoin d'assigner un sprite dans l'Inspector.

    [Header("Couleurs des contours")]

    [Tooltip("Couleur du contour des cases normales")]
    public Color normalBorderColor = new Color(1f, 1f, 1f, 0.4f);

    [Tooltip("Couleur du contour des cases obstacles")]
    public Color obstacleBorderColor = new Color(0.3f, 0.3f, 0.3f, 0.6f);

    [Tooltip("Couleur du contour des cases bonus")]
    public Color bonusBorderColor = new Color(1f, 0.85f, 0f, 0.8f);

    [Header("Highlighting (déplacement / sort)")]

    [Tooltip("Couleur de remplissage pour les cases de déplacement")]
    public Color moveHighlightColor = new Color(0.2f, 0.5f, 1f, 0.22f); // alpha réduit → plus transparent

    [Tooltip("Couleur de remplissage pour les cases de portée de sort")]
    public Color spellHighlightColor = new Color(1f, 0.2f, 0.2f, 0.4f);

    [Header("Affichage")]

    [Tooltip("Ordre d'affichage — doit être au-dessus des tilemaps (recommandé : 10)")]
    public int sortingOrder = 10;

    // --------------------------------------------------------
    // filledSprite  = carré plein blanc → utilisé pour les highlights
    // outlineSprite = contour seul transparent → cases normales
    // Ces deux sprites sont générés en code dans Start()
    // --------------------------------------------------------
    private Sprite filledSprite;
    private Sprite outlineSprite;

    // Parent qui contient tous les GameObjects des cases
    private GameObject cellsParent;

    // Dictionary<Vector2Int, SpriteRenderer> permet de retrouver
    // instantanément le SpriteRenderer d'une case par ses coordonnées.
    // Beaucoup plus rapide que parcourir tous les enfants à chaque fois.
    private Dictionary<Vector2Int, SpriteRenderer> cellRenderers
        = new Dictionary<Vector2Int, SpriteRenderer>();

    private void Start()
    {
        // Générer les deux sprites en code avant de construire la vue
        filledSprite  = CreateFilledSprite();
        outlineSprite = CreateOutlineSprite();

        BuildView();
    }

    // --------------------------------------------------------
    // CreateOutlineSprite() génère un sprite avec seulement
    // un contour visible et un centre transparent.
    //
    // On crée une texture 32x32 pixel par pixel :
    //   - Pixels sur le bord → blanc opaque
    //   - Pixels intérieurs  → transparent
    //
    // Texture2D   = image créée en mémoire (pas depuis un fichier)
    // SetPixel()  = colorie un pixel précis
    // tex.Apply() = envoie les modifications au GPU
    // Sprite.Create() = transforme la texture en sprite Unity
    // --------------------------------------------------------
    private Sprite CreateOutlineSprite()
    {
        int size   = 32; // taille de la texture en pixels
        int border = 1;  // épaisseur de la bordure en pixels

        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Point; // pas de flou sur les pixels

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                // Un pixel est sur la bordure s'il est dans les
                // premiers ou derniers pixels de chaque côté
                bool isBorder = x < border || x >= size - border ||
                                y < border || y >= size - border;

                tex.SetPixel(x, y, isBorder
                    ? Color.white                  // bordure → blanc opaque
                    : new Color(0, 0, 0, 0));      // intérieur → transparent
            }
        }

        tex.Apply();

        // PPU (Pixels Per Unit) = 32 → une texture 32x32 = 1 unité Unity
        return Sprite.Create(tex, new Rect(0, 0, size, size),
                             new Vector2(0.5f, 0.5f), 32f);
    }

    // --------------------------------------------------------
    // CreateFilledSprite() génère un carré plein blanc.
    // Utilisé pour les highlights de déplacement et de sort.
    // On multiplie sa couleur par moveHighlightColor ou spellHighlightColor.
    // --------------------------------------------------------
    private Sprite CreateFilledSprite()
    {
        int size = 32;
        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Point;

        // Tous les pixels sont blancs opaques
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
                tex.SetPixel(x, y, Color.white);

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size),
                             new Vector2(0.5f, 0.5f), 32f);
    }

    // --------------------------------------------------------
    // RebuildView() détruit l'ancienne grille visuelle et en
    // crée une nouvelle à partir de la grille recalculée.
    // Appelé par GridCombatManager à chaque entrée en combat,
    // après que CombatGrid.Initialize() a recalculé la position.
    // --------------------------------------------------------
    public void RebuildView()
    {
        // Détruire l'ancien parent immédiatement (pas en fin de frame)
        // pour qu'il n'y ait jamais deux "CombatGrid_Cells" en même temps.
        if (cellsParent != null)
        {
            DestroyImmediate(cellsParent);
            cellsParent = null;
        }

        cellRenderers.Clear();

        // Reconstruire depuis zéro
        BuildView();
    }

    // --------------------------------------------------------
    // SetVisible() affiche ou cache la grille directement via
    // la référence interne — sans passer par transform.Find().
    // Utilisé par GridCombatManager à la place de Find().
    // --------------------------------------------------------
    public void SetVisible(bool visible)
    {
        if (cellsParent != null)
            cellsParent.SetActive(visible);
    }

    // --------------------------------------------------------
    // BuildView() crée un GameObject par case de la grille.
    // --------------------------------------------------------
    public void BuildView()
    {
        cellsParent = new GameObject("CombatGrid_Cells");
        cellsParent.transform.SetParent(transform);

        // Caché par défaut — CombatManager l'affiche au démarrage du combat
        cellsParent.SetActive(false);

        cellRenderers.Clear();

        for (int x = 0; x < combatGrid.Width; x++)
        {
            for (int y = 0; y < combatGrid.Height; y++)
            {
                CombatCell cell = combatGrid.GetCell(new Vector2Int(x, y));
                CreateCellObject(cell);
            }
        }

        Debug.Log($"CombatGridView : {combatGrid.Width * combatGrid.Height} cases créées.");
    }

    // --------------------------------------------------------
    // CreateCellObject() crée le GameObject visuel d'une case.
    //
    // Les cases obstacles (eau, murs...) ne sont PAS affichées :
    // elles sont déjà visibles sur la map via les tilemaps,
    // et on ne veut pas montrer de grille sur de l'eau ou des murs.
    // Elles restent dans la grille logique (bloquent le mouvement),
    // mais sont invisibles dans la vue.
    // --------------------------------------------------------
    private void CreateCellObject(CombatCell cell)
    {
        // On ne fait PLUS de "return" pour les obstacles !

        GameObject cellObject = new GameObject($"Cell_{cell.Coords.x}_{cell.Coords.y}");
        cellObject.transform.SetParent(cellsParent.transform);
        cellObject.transform.position = combatGrid.CellToWorld(cell.Coords);

        SpriteRenderer sr = cellObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;

        if (cell.Type == CellType.Obstacle)
        {
            // Les obstacles : carré plein, couleur grise transparente
            sr.sprite = filledSprite;
            sr.color = obstacleBorderColor;
        }
        else if (cell.Type == CellType.Bonus)
        {
            // Les bonus : carré plein doré
            sr.sprite = filledSprite;
            sr.color = bonusBorderColor;
        }
        else
        {
            // Cases normales : contour seulement
            sr.sprite = outlineSprite;
            sr.color = normalBorderColor;
        }

        // Stocker dans le dictionnaire pour accès rapide
        cellRenderers[cell.Coords] = sr;
    }

    // --------------------------------------------------------
    // HighlightCells() colorie une liste de cases en remplissage.
    // Appelé par MovementSystem (bleu) et AttackSystem (rouge).
    // --------------------------------------------------------
    public void HighlightCells(List<Vector2Int> coords, Color color)
    {
        foreach (Vector2Int coord in coords)
        {
            if (cellRenderers.TryGetValue(coord, out SpriteRenderer sr))
            {
                CombatCell cell = combatGrid.GetCell(coord);

                // Les cases bonus non ramassées gardent leur couleur dorée
                // même quand elles sont dans la zone de déplacement/sort.
                // → le joueur voit qu'il y a un bonus à ramasser en passant.
                if (cell != null && cell.Type == CellType.Bonus && !cell.BonusCollected)
                {
                    sr.sprite = filledSprite;
                    sr.color  = bonusBorderColor; // rester doré
                }
                else
                {
                    sr.sprite = filledSprite;
                    sr.color  = color; // bleu (déplacement) ou rouge (sort)
                }
            }
        }
    }

    // --------------------------------------------------------
    // ClearHighlights() remet toutes les cases à leur apparence
    // d'origine (contour) après un highlighting.
    // --------------------------------------------------------
    public void ClearHighlights()
    {
        for (int x = 0; x < combatGrid.Width; x++)
        {
            for (int y = 0; y < combatGrid.Height; y++)
            {
                Vector2Int coords = new Vector2Int(x, y);

                if (!cellRenderers.TryGetValue(coords, out SpriteRenderer sr))
                    continue;

                CombatCell cell = combatGrid.GetCell(coords);
                if (cell == null) continue;

                // Remettre le bon sprite et la bonne couleur selon le type
                if (cell.Type == CellType.Obstacle)
                {
                    sr.sprite = filledSprite;
                    sr.color  = obstacleBorderColor;
                }
                else if (cell.Type == CellType.Bonus)
                {
                    if (!cell.BonusCollected)
                    {
                        // Bonus encore disponible → doré
                        sr.sprite = filledSprite;
                        sr.color  = bonusBorderColor;
                    }
                    else
                    {
                        // Bonus déjà ramassé → case normale
                        sr.sprite = outlineSprite;
                        sr.color  = normalBorderColor;
                    }
                }
                else
                {
                    sr.sprite = outlineSprite;
                    sr.color  = normalBorderColor;
                }
            }
        }
    }

    // --------------------------------------------------------
    // RefreshCellVisual() met à jour l'apparence d'UNE case
    // immédiatement après qu'un bonus a été ramassé.
    // Appelé par MovementSystem juste après CollectBonus().
    // --------------------------------------------------------
    public void RefreshCellVisual(Vector2Int coords)
    {
        if (!cellRenderers.TryGetValue(coords, out SpriteRenderer sr)) return;
        CombatCell cell = combatGrid.GetCell(coords);
        if (cell == null) return;

        // Si le bonus est ramassé, on passe à l'apparence normale
        if (cell.Type == CellType.Bonus && cell.BonusCollected)
        {
            sr.sprite = outlineSprite;
            sr.color  = normalBorderColor;
        }
    }
}
