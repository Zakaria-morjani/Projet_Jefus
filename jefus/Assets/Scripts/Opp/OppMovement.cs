using System.Collections;
using System.Collections.Generic;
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
    public IEnumerator DeplacerVers(Vector2Int destination)
    {
        combatGrid.GetCell(oppVisual.currentCell)?.SetOccupied(false);
        oppVisual.PlayWalk(true);
        yield return StartCoroutine(AnimerDeplacement(destination));
        oppVisual.SetCurrentCell(destination);
        combatGrid.GetCell(destination)?.SetOccupied(true);
        oppVisual.PlayWalk(false);
    }

    private IEnumerator AnimerDeplacement(Vector2Int destination)
    {
        Vector3 debut = oppVisual.transform.position;
        Vector3 fin = combatGrid.CellToWorld(destination);
        float duree = gridHelper.Distance(oppVisual.currentCell, destination) * stepDuration;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duree)
        {
            oppVisual.transform.position = Vector3.Lerp(debut, fin, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        oppVisual.transform.position = fin;
    }
}