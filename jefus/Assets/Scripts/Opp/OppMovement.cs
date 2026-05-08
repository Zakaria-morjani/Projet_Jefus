using System.Collections;
using UnityEngine;

/// <summary>Gère uniquement les déplacements du monstre.</summary>
public class OppMovement : MonoBehaviour
{
    [SerializeField] private CombatGrid combatGrid;
    [SerializeField] private float stepDuration = 0.4f;

    private OppVisual oppVisual;
    private OppGridHelper gridHelper;

    void Awake()
    {
        oppVisual = GetComponent<OppVisual>() ?? GetComponentInChildren<OppVisual>();
        gridHelper = GetComponent<OppGridHelper>();
    }

    /// <summary>Rapproche le monstre du héros.</summary>
    public IEnumerator SeRapprocher(Vector2Int heroCell, int pm)
    {
        Vector2Int? cible = gridHelper.FindClosestAdjacentCell(oppVisual.currentCell, heroCell, pm);
        Debug.Log($"[Mouvement] SeRapprocher → cible : {cible} avec {pm} PM");
        if (cible == null) { Debug.Log("[Mouvement] Aucune case accessible pour s'approcher"); yield break; }
        yield return StartCoroutine(DeplacerVers(cible.Value));
    }

    /// <summary>Éloigne le monstre du héros.</summary>
    public IEnumerator Fuir(Vector2Int heroCell, int pm)
    {
        Vector2Int? cible = gridHelper.FindFurthestCell(oppVisual.currentCell, heroCell, pm);
        Debug.Log($"[Mouvement] Fuir → cible : {cible} avec {pm} PM");
        if (cible == null) { Debug.Log("[Mouvement] Aucune case accessible pour fuir"); yield break; }
        yield return StartCoroutine(DeplacerVers(cible.Value));
    }

    /// <summary>Déplace le monstre case par case vers une destination.</summary>
    private IEnumerator DeplacerVers(Vector2Int destination)
    {
        oppVisual.PlayWalk(true);
        CombatCell oldCell = combatGrid.GetCell(oppVisual.currentCell);
        if (oldCell != null) oldCell.SetOccupied(false);

        Vector3 startPos = oppVisual.transform.position;
        Vector3 endPos = combatGrid.CellToWorld(destination);
        float elapsed = 0f;

        while (elapsed < stepDuration)
        {
            oppVisual.transform.position = Vector3.Lerp(startPos, endPos, elapsed / stepDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        oppVisual.transform.position = endPos;
        oppVisual.SetCurrentCell(destination);
        combatGrid.GetCell(destination)?.SetOccupied(true);
        oppVisual.PlayWalk(false);
    }
}