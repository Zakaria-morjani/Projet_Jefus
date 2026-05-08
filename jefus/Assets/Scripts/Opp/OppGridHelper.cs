using System.Collections.Generic;
using UnityEngine;

public class OppGridHelper : MonoBehaviour
{
    [SerializeField] private CombatGrid combatGrid;

    public int Distance(Vector2Int a, Vector2Int b)
        => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    public bool IsAtMelee(Vector2Int oppCell, Vector2Int heroCell)
        => Distance(oppCell, heroCell) == 1;

    public bool IsAtRange(Vector2Int oppCell, Vector2Int heroCell, int rangedRange)
        => Distance(oppCell, heroCell) <= rangedRange;

    public Vector2Int? FindClosestAdjacentCell(Vector2Int from, Vector2Int heroCell, int maxPM)
    {
        var cases = TrouverCasesAccessibles(from, maxPM);
        return CaseLaPlusProcheduHeros(cases, heroCell);
    }

    public Vector2Int? FindFurthestCell(Vector2Int from, Vector2Int heroCell, int maxPM)
    {
        var cases = TrouverCasesAccessibles(from, maxPM);
        return CaseLaPlusLoinDuHeros(cases, heroCell);
    }

    private List<Vector2Int> TrouverCasesAccessibles(Vector2Int depart, int maxPM)
    {
        var distances = new Dictionary<Vector2Int, int> { [depart] = 0 };
        var file = new Queue<Vector2Int>();
        file.Enqueue(depart);

        while (file.Count > 0)
        {
            var actuelle = file.Dequeue();
            if (distances[actuelle] >= maxPM) continue;
            foreach (CombatCell voisin in combatGrid.GetNeighbors(actuelle))
            {
                if (distances.ContainsKey(voisin.Coords) || !voisin.IsWalkable()) continue;
                distances[voisin.Coords] = distances[actuelle] + 1;
                file.Enqueue(voisin.Coords);
            }
        }
        distances.Remove(depart);
        return new List<Vector2Int>(distances.Keys);
    }

    private Vector2Int? CaseLaPlusProcheduHeros(List<Vector2Int> cases, Vector2Int positionHeros)
    {
        Vector2Int? meilleure = null;
        int distanceMin = int.MaxValue;
        foreach (var case_ in cases)
        {
            int dist = Distance(case_, positionHeros);
            if (dist < distanceMin) { distanceMin = dist; meilleure = case_; }
        }
        return meilleure;
    }

    private Vector2Int? CaseLaPlusLoinDuHeros(List<Vector2Int> cases, Vector2Int positionHeros)
    {
        Vector2Int? meilleure = null;
        int distanceMax = -1;
        foreach (var case_ in cases)
        {
            int dist = Distance(case_, positionHeros);
            if (dist > distanceMax) { distanceMax = dist; meilleure = case_; }
        }
        return meilleure;
    }
}