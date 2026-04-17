using UnityEngine;

// CombatCell représente UNE case de la grille de combat.C'est une simple classe C# qui stocke des données.
// CombatGrid va créer un tableau de CombatCell pour représente toute la grille 


// ENUM CellType — les trois types de cases possibles.
// Normal   = case libre, on peut marcher dessus
// Obstacle = case bloquée (arbre, mur...), infranchissable
// Bonus    = case avec un bonus ramassable
public enum CellType
{
    Normal,
    Obstacle,
    Bonus
}
public class CombatCell
{
   
    // C'est la position de la case dans NOTRE grille (pas Unity).
    public Vector2Int Coords { get; private set; }

    // TYPE DE LA CASE Définit la nature de la case : normale, obstacle ou bonus.
    public CellType Type { get; private set; }


    // Ces champs n'ont de sens que si Type == CellType.Bonus.Si la case est Normal ou Obstacle, on les ignore.
    public BonusTileType BonusType { get; private set; }  // Quel type de bonus
    public int BonusValue { get; private set; }            // Combien ça donne
    public bool BonusCollected { get; private set; }       // A-t-il déjà été ramassé ?

    
    // Est-ce qu'un personnage (héros ou monstre) est sur cette case
    public bool IsOccupied { get; private set; }

    // appelé quand on crée une nouvelle CombatCell. CombatGrid va appeler : new CombatCell(coords, CellType.Normal)
    public CombatCell(Vector2Int coords, CellType type)
    {
        Coords = coords;
        Type = type;
        IsOccupied = false;
        BonusCollected = false;
    }

    // Deuxième constructeur pour les cases bonus.
    // On utilise "this(coords, type)" pour appeler le premier, constructeur et ne pas répéter le code commun.
    public CombatCell(Vector2Int coords, CellType type, BonusTileType bonusType, int bonusValue)
        : this(coords, type)
    {
        BonusType = bonusType;
        BonusValue = bonusValue;
    }


    // Une case est accessible SI :elle n'est pas un obstacle - elle n'est pas occupée par un autre personnage
    public bool IsWalkable()
    {
        return Type != CellType.Obstacle && !IsOccupied;
    }

    // Appelé quand un personnage arrive sur la case ou la quitte.
    public void SetOccupied(bool occupied)
    {
        IsOccupied = occupied;
    }

    // Met BonusCollected à true pour ne pas le ramasser deux fois.
    public void CollectBonus()
    {
        BonusCollected = true;
    }
}
