using System.Collections;
using System.Collections.Generic;
using UnityEngine;


// Responsabilités :
//   1. Calculer les cases accessibles (BFS depuis la position du héros, limité par les PM)
//   2. Surligner ces cases en bleu
//   3. Détecter le clic du joueur sur une case accessible
//   4. Déplacer le héros vers cette case et déduire les PM
public class MovementSystem : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private CombatGridView combatGridView;
    [SerializeField] private Camera combatCamera;
    [SerializeField] private Grid unityGrid;

    // Référence au héros — assignée au début du combat par GridCombatManager
    private HeroVisual heroVisual;

    // PM restants pour ce tour
    private int remainingPM;
    // Valeur cheat à appliquer après ResumeMovementPhase (0 = aucun)
    private int cheatPMOverride = 0;

    // Bonus PM accumulés via les cases dorées — persisté d'un tour à l'autre.
    // Remis à zéro uniquement au début ou redémarrage du combat.
    private int bonusPM = 0;

    private Dictionary<Vector2Int, int>       reachableWithCost   = new Dictionary<Vector2Int, int>();
    private Dictionary<Vector2Int, Vector2Int> reachableParent     = new Dictionary<Vector2Int, Vector2Int>();

    // Est-ce qu'on est en phase de déplacement (en attente d'un clic) ?
    private bool isActive = false;

    public int  RemainingPM  => remainingPM;
    public int  BonusPM      => bonusPM;
    // True pendant que le héros se déplace — bloque les sorts
    public bool IsHeroMoving { get; private set; } = false;

    // DÉMARRAGE / ARRÊT

    // Appelé par GridCombatManager quand le combat commence
    // ou quand c'est de nouveau le tour du joueur.
    public void StartMovementPhase(HeroVisual hero)
    {
        heroVisual  = hero;
        remainingPM = hero.movePoints + bonusPM;   // base + bonus persistants

        CalculateAndHighlight();
        isActive = true;

        Debug.Log($"[MovementSystem] Phase démarrée — currentCell : {hero.currentCell}, PM : {remainingPM}, cases accessibles : {reachableWithCost.Count}");
    }

    // Appelé par GridCombatManager quand le combat se termine.
    public void StopMovementPhase()
    {
        isActive = false;
        combatGridView.ClearHighlights();
        reachableWithCost.Clear();
    }

    // Remet à zéro les bonus PM — appelé au début ou redémarrage du combat.
    public void ResetBonusPM()
    {
        bonusPM = 0;
    }

    // ── CHEAT : ajoute des PM immédiatement et recalcule le surlignage ──────
    public void CheatAddPM(int amount)
    {
        remainingPM += amount;
        bonusPM     += amount;
        if (isActive && heroVisual != null)
            CalculateAndHighlight();
    }

    public void CheatSetPM(int target)
    {
        // Override seulement si la bannière est encore affichée (ResumeMovementPhase va écraser sinon)
        if (!CombatManager.PlayerCanAct) cheatPMOverride = target;
        remainingPM = target;
        if (isActive && heroVisual != null)
            CalculateAndHighlight();
    }

    // Réaffiche les cases bleues de déplacement.
    // Appelé par CombatHUDManager quand le mode sort est annulé.
    public void ReshowHighlights()
    {
        if (!isActive || heroVisual == null || remainingPM <= 0) return;
        CalculateAndHighlight();
    }

    // Appelé par CombatManager au début de chaque tour joueur.
    public void ResumeMovementPhase()
    {
        if (heroVisual == null) return;
        remainingPM = heroVisual.movePoints + bonusPM;   // base + bonus persistants
        // Appliquer le cheat PM si F2 a été pressé pendant la bannière
        if (cheatPMOverride > 0)
        {
            remainingPM     = cheatPMOverride;
            cheatPMOverride = 0;
        }
        CalculateAndHighlight();
        isActive = true;
    }

    // DÉTECTION DU CLIC

    private void Update()
    {
        if (!isActive) return;
        if (CombatManager.Instance != null && !CombatManager.PlayerCanAct) return;
        if (SpellTargetingSystem.IsSpellMode) return; // le sort prend le contrôle du clic

        if (Input.GetMouseButtonDown(0))
            HandleClick();
    }

    private void HandleClick()
    {
        Vector3 worldPos = combatCamera.ScreenToWorldPoint(Input.mousePosition);
        worldPos.z = 0;

        Vector2Int? clicked = combatGrid.WorldToCell(worldPos);

        if (clicked == null) return;

        Vector2Int targetCell = clicked.Value;

        if (!reachableWithCost.ContainsKey(targetCell))
        {
            Debug.Log($"[MovementSystem] Case {targetCell} non accessible (pas dans les {reachableWithCost.Count} cases bleues).");
            return;
        }

        StartCoroutine(MoveHeroTo(targetCell));
    }

    // DÉPLACEMENT

    private IEnumerator MoveHeroTo(Vector2Int targetCell)
    {
        isActive = false;
        IsHeroMoving = true; // bloquer les sorts pendant le déplacement

        int cost = reachableWithCost[targetCell];
        List<Vector2Int> path = ReconstructPath(heroVisual.currentCell, targetCell);

        combatGridView.ClearHighlights();
        heroVisual.PlayWalk(true);

        // Accumuler les bonus PM rencontrés — on les applique APRÈS la déduction du coût
        // pour que le joueur voie clairement le gain (PM va de 0 → +bonus, pas de 5 → 7 → 2)
        int pmBonusGained = 0;

        foreach (Vector2Int step in path)
        {
            Vector3 startPos = heroVisual.transform.position;
            Vector3 endPos   = combatGrid.CellToWorld(step);

            // Orienter le sprite
            Vector3 scale = heroVisual.transform.localScale;
            if (endPos.x < startPos.x)      scale.x = -Mathf.Abs(scale.x);
            else if (endPos.x > startPos.x) scale.x =  Mathf.Abs(scale.x);
            heroVisual.transform.localScale = scale;

            // Libérer l'ancienne case
            CombatCell old = combatGrid.GetCell(heroVisual.currentCell);
            if (old != null) old.SetOccupied(false);

            // Animer le déplacement vers cette case
            float duration = 0.2f;
            float elapsed  = 0f;
            while (elapsed < duration)
            {
                heroVisual.transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            heroVisual.transform.position = endPos;

            // Occuper la nouvelle case
            heroVisual.SetCurrentCell(step);
            CombatCell newCell = combatGrid.GetCell(step);
            if (newCell != null) newCell.SetOccupied(true);

            // ─── Ramasser le bonus si la case en contient un ───
            if (newCell != null && newCell.Type == CellType.Bonus && !newCell.BonusCollected)
            {
                newCell.CollectBonus();
                combatGridView.RefreshCellVisual(step);

                if (newCell.BonusType == BonusTileType.MovementPoints)
                {
                    // PM : accumuler pour appliquer après le déplacement
                    pmBonusGained += newCell.BonusValue;
                    Debug.Log($"[MovementSystem] ✦ Bonus PM collecté (+{newCell.BonusValue}) — sera appliqué après le déplacement.");
                }
                else
                {
                    // PA et Dégâts : appliquer immédiatement
                    ApplyBonusToHero(newCell);
                }
            }
        }

        heroVisual.PlayWalk(false);
        IsHeroMoving = false; // déplacement terminé — sorts réactivés

        // 1. Déduire le coût du déplacement
        remainingPM -= cost;
        remainingPM  = Mathf.Max(0, remainingPM);

        // 2. Ajouter le bonus PM APRÈS la déduction → le joueur voit clairement le gain
        if (pmBonusGained > 0)
        {
            bonusPM     += pmBonusGained;   // mémorisé pour tous les tours suivants
            remainingPM += pmBonusGained;
            CombatHUDManager.Instance?.RefreshHUD();
            Debug.Log($"[MovementSystem] ✦ Bonus PM appliqué ! +{pmBonusGained} PM → bonus total : {bonusPM}, PM restants : {remainingPM}");
        }

        CombatHUDManager.Instance?.OnPlayerMoved(cost);

        if (remainingPM > 0)
        {
            CalculateAndHighlight();
            isActive = true;
        }
        else
        {
            reachableWithCost.Clear();
            reachableParent.Clear();
        }
    }

    // ─────────────────────────────────────────
    // BONUS — appliqué quand le héros marche sur une case bonus
    // ─────────────────────────────────────────

    // Applique l'effet du bonus sur le héros et notifie le HUD.
    // Applique un bonus PA ou Dégâts de sort (appelé immédiatement quand le héros marche dessus).
    // Le bonus PM est traité séparément dans MoveHeroTo (après déduction du coût).
    private void ApplyBonusToHero(CombatCell bonusCell)
    {
        switch (bonusCell.BonusType)
        {
            case BonusTileType.ActionPoints:
                CombatHUDManager.Instance?.AddActionPoints(bonusCell.BonusValue);
                Debug.Log($"[MovementSystem] ✦ Bonus PA ramassé ! +{bonusCell.BonusValue} PA.");
                break;

            case BonusTileType.SpellDamage:
                CombatHUDManager.Instance?.AddBonusDamage(bonusCell.BonusValue);
                Debug.Log($"[MovementSystem] ✦ Bonus dégâts de sort ramassé ! +{bonusCell.BonusValue} dégâts.");
                break;
        }

        CombatHUDManager.Instance?.RefreshHUD();
    }

    private List<Vector2Int> ReconstructPath(Vector2Int start, Vector2Int target)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int current = target;
        while (current != start)
        {
            path.Add(current);
            if (!reachableParent.TryGetValue(current, out current)) break;
        }
        path.Reverse();
        return path;
    }

    // BFS — CASES ACCESSIBLES

    private void CalculateAndHighlight()
    {
        BFS(heroVisual.currentCell, remainingPM, out reachableWithCost, out reachableParent);

        combatGridView.ClearHighlights();
        BFS(heroVisual.currentCell, remainingPM, out reachableWithCost, out reachableParent);

        // HighlightCells attend une List<Vector2Int> des coordonnées
        combatGridView.HighlightCells(
            new List<Vector2Int>(reachableWithCost.Keys),
            combatGridView.moveHighlightColor
        );
    }

    // BFS (Breadth-First Search) = algorithme de recherche en largeur.
    // On part de startCell et on explore les voisins case par case.
    // Chaque case coûte 1 PM à traverser.
    // Retourne un dictionnaire : case → coût en PM pour l'atteindre.
    // La case de départ est exclue (on ne se déplace pas sur sa propre case).
    private void BFS(Vector2Int startCell, int pm,
                     out Dictionary<Vector2Int, int>       costs,
                     out Dictionary<Vector2Int, Vector2Int> parents)
    {
        costs   = new Dictionary<Vector2Int, int>();
        parents = new Dictionary<Vector2Int, Vector2Int>();

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        costs[startCell] = 0;
        queue.Enqueue(startCell);

        while (queue.Count > 0)
        {
            Vector2Int current     = queue.Dequeue();
            int        currentCost = costs[current];

            foreach (CombatCell neighbor in combatGrid.GetNeighbors(current))
            {
                if (costs.ContainsKey(neighbor.Coords)) continue;
                if (!neighbor.IsWalkable()) continue;

                int newCost = currentCost + 1;
                if (newCost > pm) continue;

                costs[neighbor.Coords]   = newCost;
                parents[neighbor.Coords] = current;
                queue.Enqueue(neighbor.Coords);
            }
        }

        costs.Remove(startCell);
    }
    // ─────────────────────────────────────────
    // MODIFICATION PM EXTERNE (Conversion PM -> PA)
    // ─────────────────────────────────────────
    public void ConsumePM(int amount)
    {
        if (remainingPM >= amount)
        {
            remainingPM -= amount;
            Debug.Log($"[MovementSystem] {amount} PM sacrifiés. PM restants : {remainingPM}");

            if (remainingPM > 0)
            {
                // On recalcule la zone bleue avec les nouveaux PM
                CalculateAndHighlight();
                isActive = true;
            }
            else
            {
                // Plus de PM, on efface tout
                isActive = false;
                combatGridView.ClearHighlights();
                reachableWithCost.Clear();
                reachableParent.Clear();
            }
        }
    }
}
