using UnityEngine;
using UnityEngine.InputSystem;

public class Player : Entity
{
    private bool isMyTurn = false;
    public float cellSize = 1f;

    public override void StartTurn()
    {
        print("Tour du joueur");
        isMyTurn = true;
    }

    void Update()
    {
        if (!isMyTurn) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 mouseWorld = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());

            // Snap à la grille
            Vector2 targetCell = new Vector2(
                Mathf.Round(mouseWorld.x / cellSize) * cellSize,
                Mathf.Round(mouseWorld.y / cellSize) * cellSize
            );

            MoveToCell(targetCell);
        }
    }

    void MoveToCell(Vector2 targetPos)
    {
        Vector2 diff = targetPos - (Vector2)transform.position;

        // Seulement cases adjacentes
        if (Mathf.Abs(diff.x) + Mathf.Abs(diff.y) > cellSize * 1.5f)
        {
            print("Case trop loin !");
            return;
        }

        transform.position = targetPos;
        print("Joueur déplacé en " + targetPos);
    }

    public void EndTurn()
    {
        if (!isMyTurn) return;
        isMyTurn = false;
        CombatManager.Instance.EndPlayerTurn();
    }
}