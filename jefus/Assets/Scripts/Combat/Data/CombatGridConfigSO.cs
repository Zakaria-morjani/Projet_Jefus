using System;                       // Nécessaire pour [Serializable]
using System.Collections.Generic;   // Nécessaire pour List<>
using UnityEngine;                  // Nécessaire pour ScriptableObject, Vector2Int


// Ce qu'on stocke ici :
//   - Les cases de départ du héros et du monstre
//   - Les bonus ramassables sur cette zone
//
// Ce qu'on NE stocke PAS ici (calculé automatiquement) :
//   - La taille de la grille → calculée depuis la caméra
//   - L'origine de la grille → calculée depuis la caméra

// Cet attribut ajoute une entrée dans le menu
// clic droit → Create → Jefus → Combat Grid Config
[CreateAssetMenu(fileName = "CombatGridConfig", menuName = "Jefus/Combat Grid Config")]
public class CombatGridConfigSO : ScriptableObject
{
    [Header("Cases de départ")]


    [Tooltip("Position du héros dans la grille au début du combat. " +
             "(0,0) = case en bas à gauche de ce que la caméra voit.")]
    // Vector2Int = deux entiers x et y.  ex (2,3) 
    public Vector2Int heroStartCell = new Vector2Int(2, 2);

    [Tooltip("Position du monstre dans la grille au début du combat.")]
    public Vector2Int monsterStartCell = new Vector2Int(8, 8);

    [Header("Tuiles bonus")]

    // List<BonusTileDef> = un tableau dynamique de BonusTileDef.
    public List<BonusTileDef> bonusTiles = new List<BonusTileDef>();
}

public enum BonusTileType
{
    MovementPoints, // +PM : permet de se déplacer plus loin ce tour
    ActionPoints,   // +PA : permet de lancer plus de sorts ce tour
    SpellDamage     // +Dégâts : le prochain sort fait plus de dégâts
}

// BonusTileDef est une struct (structure).
//
// Une struct = un petit paquet de données groupées ensemble. Différence avec une classe :
//   - struct → copiée par valeur (comme un int)
//   - class  → copiée par référence (comme un objet)
// Pour de petits groupes de données simples → struct est parfait.
[Serializable]
public struct BonusTileDef
{
    [Tooltip("Coordonnées de la case bonus dans notre grille logique. " +
             "Exemple : (3,4) = colonne 3, ligne 4 en partant du bas-gauche.")]
    public Vector2Int cell;     // Position de la case dans la grille

    [Tooltip("Le type de bonus que cette case accorde au personnage qui marche dessus.")]
    public BonusTileType type;  // Quel bonus (PM, PA ou dégâts)

    [Tooltip("La quantité accordée. Exemple : 2 = +2 PM, 1 = +1 PA, 5 = +5 dégâts.")]
    public int value;           // Combien de bonus
}
