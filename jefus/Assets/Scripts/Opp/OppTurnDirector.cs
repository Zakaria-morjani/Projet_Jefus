using System.Collections;
using UnityEngine;

/// <summary>Orchestre le tour selon l'état comportemental.</summary>
public class OppTurnDirector : MonoBehaviour
{
    private OppVisual oppVisual;
    private OppBehaviorState behaviorState;
    private OppMovement movement;
    private OppCombatActions actions;
    private HeroVisual heroVisual;

    void Awake()
    {
        oppVisual = GetComponent<OppVisual>() ?? GetComponentInChildren<OppVisual>();
        behaviorState = GetComponent<OppBehaviorState>();
        movement = GetComponent<OppMovement>();
        actions = GetComponent<OppCombatActions>();
    }

    public void Init(HeroVisual hero)
    {
        heroVisual = hero;
        actions.Init(hero);
    }

    public IEnumerator ExecuteTurn()
    {
        Debug.Log($"[TurnDirector] État actuel : {behaviorState.GetCurrentState()}");
        switch (behaviorState.GetCurrentState())
        {
            case BehaviorState.Agressif: yield return StartCoroutine(TourAgressif()); break;
            case BehaviorState.Defensif: yield return StartCoroutine(TourDefensif()); break;
            case BehaviorState.Critique: yield return StartCoroutine(TourCritique()); break;

              
        }
    }

    private IEnumerator TourAgressif()
    {
        yield return StartCoroutine(movement.SeRapprocher
            (heroVisual.currentCell, 
            oppVisual.movePoints));
        yield return StartCoroutine(actions.AttaquerCAC(oppVisual.actionPoints));
    }

    private IEnumerator TourDefensif()
    {
        int pmApproche = oppVisual.movePoints / 2;
        int pmFuite = oppVisual.movePoints - pmApproche;
        yield return StartCoroutine(movement.SeRapprocher(heroVisual.currentCell, pmApproche));
        yield return StartCoroutine(actions.AttaquerCAC(oppVisual.actionPoints));
        yield return StartCoroutine(movement.Fuir(heroVisual.currentCell, pmFuite));
    }

    private IEnumerator TourCritique()
    {
        yield return StartCoroutine(movement.Fuir(heroVisual.currentCell, oppVisual.movePoints / 2));
        yield return StartCoroutine(actions.AttaquerDistance(oppVisual.actionPoints));
        yield return StartCoroutine(movement.Fuir(heroVisual.currentCell, oppVisual.movePoints / 2));
    }
}