using UnityEngine;

/// <summary>
/// Détermine l'état comportemental du monstre selon ses PV.
/// </summary>
public enum BehaviorState 
{ Agressif, 
   Defensif, 
   Critique 
}

public class OppBehaviorState : MonoBehaviour
{
    private OppVisual oppVisual;

    void Awake() => oppVisual = GetComponent<OppVisual>()
                             ?? GetComponentInChildren<OppVisual>();

    /// <summary>Retourne l'état actuel selon le % de PV.</summary>
    public BehaviorState GetCurrentState()
    {
        float ratio = (float)oppVisual.health / oppVisual.maxHealth;
        if (ratio > 0.50f) return BehaviorState.Agressif;
        if (ratio > 0.30f) return BehaviorState.Defensif;


        return BehaviorState.Critique;
    }

    public bool IsAgressif() => GetCurrentState() == BehaviorState.Agressif;
    public bool IsDefensif() => GetCurrentState() == BehaviorState.Defensif;
    public bool IsCritique() => GetCurrentState() == BehaviorState.Critique;
}