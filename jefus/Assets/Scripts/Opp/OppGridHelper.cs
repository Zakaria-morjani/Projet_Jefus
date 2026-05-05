using UnityEngine;

/// <summary>
/// Utilitaires de grille : distance et cases valides.
/// </summary>
public class OppGridHelper : MonoBehaviour
{
    [SerializeField] private CombatGrid combatGrid;

    /// <summary>Distance Manhattan entre deux cases.</summary>
    public int Distance(Vector2Int a, Vector2Int b)
        => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    /// <summary>Vérifie si le héros est à portée CAC (distance 1).</summary>
    public bool IsAtMelee(Vector2Int oppCell, Vector2Int heroCell)
        => Distance(oppCell, heroCell) == 1;

    /// <summary>Vérifie si le héros est à portée du sort à distance.</summary>
    public bool IsAtRange(Vector2Int oppCell, Vector2Int heroCell, int rangedRange)
        => Distance(oppCell, heroCell) <= rangedRange;

    /// <summary>Trouve la case libre la plus éloignée du héros via les voisins.</summary>
    public Vector2Int? FindFurthestCell(Vector2Int from, Vector2Int heroCell, int maxPM)
    {
        Vector2Int? best = null;
        int bestDist = -1;
        ExploreVoisins(from, maxPM, heroCell, ref best, ref bestDist, searchFurthest: true);
        return best;
    }

    /// <summary>Trouve la case adjacente au héros la plus proche.</summary>
    public Vector2Int? FindClosestAdjacentCell(Vector2Int from, Vector2Int heroCell, int maxPM)
    {
        Vector2Int? best = null;
        int bestDist = int.MaxValue;
        ExploreVoisins(from, maxPM, heroCell, ref best, ref bestDist, searchFurthest: false);
        return best;
    }

    /// <summary>Explore les voisins accessibles pour trouver la meilleure case.</summary>
    private void ExploreVoisins(Vector2Int from, int maxPM, Vector2Int heroCell,
        ref Vector2Int? best, ref int bestDist, bool searchFurthest)
    {
        foreach (CombatCell neighbor in combatGrid.GetNeighbors(from))
        {
            if (!neighbor.IsWalkable()) continue;
            int distFromStart = Distance(from, neighbor.Coords);
            if (distFromStart > maxPM) continue;

            int distToHero = Distance(neighbor.Coords, heroCell);

            if (searchFurthest && distToHero > bestDist)
            {
                bestDist = distToHero;
                best = neighbor.Coords;
            }
            else if (!searchFurthest && distToHero == 1 && distFromStart < bestDist)
            {
                bestDist = distFromStart;
                best = neighbor.Coords;
            }
        }
    }
}