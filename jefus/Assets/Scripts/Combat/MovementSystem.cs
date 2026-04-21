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

    // Cases accessibles avec leur coût en PM (issu du BFS)
    // Key = coordonnées de la case, Value = PM nécessaires pour l'atteindre
    private Dictionary<Vector2Int, int> reachableWithCost = new Dictionary<Vector2Int, int>();

    // Est-ce qu'on est en phase de déplacement (en attente d'un clic) ?
    private bool isActive = false;

    // DÉMARRAGE / ARRÊT

    // Appelé par GridCombatManager quand le combat commence
    // ou quand c'est de nouveau le tour du joueur.
    public void StartMovementPhase(HeroVisual hero)
    {
        heroVisual  = hero;
        remainingPM = hero.movePoints;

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

    // DÉTECTION DU CLIC

    private void Update()
    {
        // On écoute les clics seulement en phase de déplacement
        if (!isActive || CombatHUDManager.IsSpellMode) return;

        // Input.GetMouseButtonDown(0) = clic gauche
        if (Input.GetMouseButtonDown(0))
            HandleClick();
    }

    private void HandleClick()
    {
        // Convertir la position de la souris en position monde (z=0 en 2D)
        Vector3 worldPos = combatCamera.ScreenToWorldPoint(Input.mousePosition);
        worldPos.z = 0;

        // Convertir la position monde en coordonnées logiques de la grille
        Vector2Int? clicked = combatGrid.WorldToCell(worldPos);

        Debug.Log($"[MovementSystem] Clic détecté — worldPos : {worldPos}, cell : {clicked}");

        // Si le clic est hors de la grille → ignorer
        if (clicked == null)
        {
            Debug.Log("[MovementSystem] Clic hors de la grille.");
            return;
        }

        Vector2Int targetCell = clicked.Value;

        // Si la case n'est pas dans les cases accessibles → ignorer
        if (!reachableWithCost.ContainsKey(targetCell))
        {
            Debug.Log($"[MovementSystem] Case {targetCell} non accessible (pas dans les {reachableWithCost.Count} cases bleues).");
            return;
        }

        MoveHeroTo(targetCell);
    }

    // DÉPLACEMENT

    private void MoveHeroTo(Vector2Int targetCell)
    {
        // Coût exact en PM pour atteindre cette case (calculé par BFS)
        int cost = reachableWithCost[targetCell];

        // Libérer l'ancienne case
        CombatCell oldCell = combatGrid.GetCell(heroVisual.currentCell);
        if (oldCell != null) oldCell.SetOccupied(false);

        // Déplacer le héros visuellement
        heroVisual.transform.position = combatGrid.CellToWorld(targetCell);

        // Mettre à jour la case logique du héros (sans recalculer la position)
        heroVisual.SetCurrentCell(targetCell);

        // Occuper la nouvelle case
        CombatCell newCell = combatGrid.GetCell(targetCell);
        if (newCell != null) newCell.SetOccupied(true);

        // Déduire les PM dépensés
        remainingPM -= cost;

        // Effacer les anciens surlignages
        combatGridView.ClearHighlights();

        heroVisual.movePoints = remainingPM;
        if (CombatHUDManager.Instance != null)
        {
            CombatHUDManager.Instance.UpdateHealthBar();
        }
        if (remainingPM > 0)
        {
            // Recalculer les cases accessibles depuis la nouvelle position
            CalculateAndHighlight();
            Debug.Log($"Héros déplacé en {targetCell} — PM restants : {remainingPM}");
        }
        else
        {
            // Plus de PM : désactiver le déplacement pour ce tour
            isActive = false;
            reachableWithCost.Clear();
            Debug.Log("Plus de PM — déplacement impossible.");
        }
    }

    // BFS — CASES ACCESSIBLES

    // Calcule les cases accessibles puis les surligne en bleu.
    private void CalculateAndHighlight()
    {
        reachableWithCost = BFS(heroVisual.currentCell, remainingPM);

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
    private Dictionary<Vector2Int, int> BFS(Vector2Int startCell, int pm)
    {
        // visited = cases explorées avec leur coût
        Dictionary<Vector2Int, int> visited = new Dictionary<Vector2Int, int>();

        // Queue = file d'attente pour explorer les cases dans l'ordre
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        // Ajouter la case de départ avec coût 0
        visited[startCell] = 0;
        queue.Enqueue(startCell);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int currentCost   = visited[current];

            // Explorer les 4 voisins (haut, bas, gauche, droite)
            foreach (CombatCell neighbor in combatGrid.GetNeighbors(current))
            {
                // Déjà visité → passer
                if (visited.ContainsKey(neighbor.Coords)) continue;

                // Case bloquée (obstacle ou occupée) → passer
                if (!neighbor.IsWalkable()) continue;

                int newCost = currentCost + 1;

                // Trop loin (dépasse le budget PM) → passer
                if (newCost > pm) continue;

                // Case accessible → l'ajouter
                visited[neighbor.Coords] = newCost;
                queue.Enqueue(neighbor.Coords);
            }
        }

        // Enlever la case de départ : on ne "se déplace" pas sur sa propre case
        visited.Remove(startCell);
        return visited;
    }
}
