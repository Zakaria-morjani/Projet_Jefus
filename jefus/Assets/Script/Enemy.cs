using System;
using UnityEngine;

public class Enemy : Entity
{
    public override void StartTurn()
    {
        print("Tour du monstre");

        Invoke("EndTurn", 2f);
    }

    void EndTurn()
    {
        CombatManager.Instance.EndEnemyTurn();
    }
}