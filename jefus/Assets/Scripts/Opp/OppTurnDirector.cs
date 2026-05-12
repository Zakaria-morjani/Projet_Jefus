using System.Collections;
using UnityEngine;

/// <summary>Orchestre le tour selon l'état comportemental.</summary>
public class OppTurnDirector : MonoBehaviour
{
    [SerializeField] private bool debugForceCoince = false;
    private OppVisual oppVisual;
    private OppBehaviorState behaviorState;
    private OppMovement movement;
    private OppCombatActions actions;
    private HeroVisual heroVisual;
    private OppGridHelper gridHelper;

    void Awake()
    {
        oppVisual = GetComponent<OppVisual>() ?? GetComponentInChildren<OppVisual>();
        behaviorState = GetComponent<OppBehaviorState>();
        movement = GetComponent<OppMovement>();
        actions = GetComponent<OppCombatActions>();
        gridHelper = GetComponent<OppGridHelper>();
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
        yield return StartCoroutine(movement.SeRapprocher(heroVisual.currentCell, oppVisual.movePoints));
        yield return StartCoroutine(actions.AttaquerCAC(oppVisual.actionPoints));
    }

    private IEnumerator TourDefensif()
    {
        int pmApproche = oppVisual.movePoints / 2;
        int pmFuite = oppVisual.movePoints - pmApproche;
        yield return StartCoroutine(movement.SeRapprocher(heroVisual.currentCell, pmApproche));
        yield return StartCoroutine(actions.AttaquerCAC(oppVisual.actionPoints));
        if (heroVisual.health <= 0)
            yield break;
        yield return StartCoroutine(movement.Fuir(heroVisual.currentCell, pmFuite));
    }

    private IEnumerator TourCritique()
    {
        bool heroAPortee = gridHelper.IsAtRange(oppVisual.currentCell, heroVisual.currentCell, oppVisual.rangedRange);

        bool coince = debugForceCoince || gridHelper.EstCoince(oppVisual.currentCell, oppVisual.movePoints);
       // bool coince = gridHelper.EstCoince(oppVisual.currentCell, oppVisual.movePoints);

        if (coince && !heroAPortee) yield break;
        if (!heroAPortee) { yield return StartCoroutine(movement.Fuir(heroVisual.currentCell, oppVisual.movePoints)); yield break; }

        yield return StartCoroutine(actions.AttaquerDistance(oppVisual.actionPoints));
        if (heroVisual.health <= 0) 
            yield break;   
         yield return StartCoroutine(movement.Fuir(heroVisual.currentCell, oppVisual.movePoints));
    }
}