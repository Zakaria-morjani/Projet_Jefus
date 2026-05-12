using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

    public IEnumerator SeRapprocher(Vector2Int heroCell, int pm)
    {
        Vector2Int? cible = gridHelper.FindClosestAdjacentCell(oppVisual.currentCell, heroCell, pm);
        if (cible == null) yield break;
        yield return StartCoroutine(DeplacerVers(cible.Value));
    }

    public IEnumerator Fuir(Vector2Int heroCell, int pm)
    {
        Vector2Int? cible = gridHelper.FindFurthestCell(oppVisual.currentCell, heroCell, pm);
        if (cible == null) yield break;
        yield return StartCoroutine(DeplacerVers(cible.Value));
    }

    public IEnumerator DeplacerVers(Vector2Int destination)
    {
        List<Vector2Int> chemin = gridHelper.TrouverChemin(oppVisual.currentCell, destination);
        oppVisual.PlayWalk(true);
        foreach (Vector2Int prochaine in chemin)
        {
            combatGrid.GetCell(oppVisual.currentCell)?.SetOccupied(false);
            yield return StartCoroutine(AnimerUnPas(prochaine));
            oppVisual.SetCurrentCell(prochaine);
            combatGrid.GetCell(prochaine)?.SetOccupied(true);
        }
        oppVisual.PlayWalk(false);
    }

    private IEnumerator AnimerUnPas(Vector2Int destination)
    {
        Vector3 debut = oppVisual.transform.position;
        Vector3 fin = combatGrid.CellToWorld(destination);
        for (float t = 0f; t < 1f; t += Time.deltaTime / stepDuration)
        {
            oppVisual.transform.position = Vector3.Lerp(debut, fin, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        oppVisual.transform.position = fin;
    }
}