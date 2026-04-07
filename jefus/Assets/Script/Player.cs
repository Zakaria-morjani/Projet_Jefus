using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerInput))]
public class Player : Entity
{
    private bool isMyTurn = false;
    private Vector2 moveInput;

    private Rigidbody2D rb;

    public float speed = 5f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public override void StartTurn()
    {
        print("Tour du joueur");
        isMyTurn = true;
    }

    void FixedUpdate()
    {
        if (!isMyTurn) return;

        rb.MovePosition(rb.position + moveInput * speed * Time.fixedDeltaTime);
    }

    // 🎮 déplacement WASD
    public void OnMove(InputValue value)
    {
        if (!isMyTurn) return;

        moveInput = value.Get<Vector2>();
    }

    // 🔚 fin du tour
    public void OnJump() 
    {
        if (!isMyTurn) return;

        print("Fin du tour joueur");

        isMyTurn = false;
        moveInput = Vector2.zero;

        CombatManager.Instance.EndPlayerTurn();
    }
}