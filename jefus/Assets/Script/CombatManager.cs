using System;
using UnityEngine;

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance;

    public Player player;
    public Enemy enemy;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        StartPlayerTurn();
    }

    public void StartPlayerTurn()
    {
        print("=== TOUR JOUEUR ===");

        UIManager.Instance.ShowPlayerTurn();

        player.StartTurn();
    }

    void StartEnemyTurn()
    {
        print("=== TOUR MONSTRE ===");
        UIManager.Instance.ShowEnemyTurn();
        enemy.StartTurn();
    }

    public void EndPlayerTurn()
    {
        StartEnemyTurn();
    }

    public void EndEnemyTurn()
    {
        StartPlayerTurn();
    }
}