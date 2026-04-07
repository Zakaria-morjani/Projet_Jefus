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

    public void EndPlayerTurn()
    {
        StartEnemyTurn();
    }

    void StartEnemyTurn()
    {
        print("=== TOUR MONSTRE ===");

        UIManager.Instance.HideTurn(); // 👈 disparaît

        enemy.StartTurn();
    }

    public void EndEnemyTurn()
    {
        StartPlayerTurn();
    }
}