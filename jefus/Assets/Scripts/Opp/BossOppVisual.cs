using UnityEngine;

/// <summary>
/// Version Boss de OppVisual — hérite de tous ses comportements.
/// Attacher sur le GameObject enfant "VisualBossOpp".
///
/// Valeurs recommandées dans l'Inspector :
///   Health        = 60    MaxHealth    = 60
///   MovePoints    = 4     ActionPoints = 2
///   MeleeDamage   = 15    MeleePACost  = 3
///   RangedDamage  = 10    RangedPACost = 2    RangedRange = 5
/// </summary>
public class BossOppVisual : OppVisual
{
    // Toute la logique (animations, stats, TakeDamage, DieAndTriggerVictory)
    // est héritée de OppVisual — rien à réécrire.
    //
    // Pour ajouter un comportement spécifique au boss (ex : écran shake à la mort,
    // son spécial, etc.) ajoute tes méthodes ici.
}
