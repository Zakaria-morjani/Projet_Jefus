using UnityEngine;
using UnityEngine.InputSystem;

public class OppVisual : MonoBehaviour
{
    [Header("Parametres de la grille")]
    public Vector2Int startCell = new Vector2Int(5, 5);
    public float cellSize = 1f;

    [Header("Stats de l'ennemi")]
    public int movePoints = 2;
    public int actionPoints = 1;
    public int damage = 8;
    public int health = 20;

    public Vector2Int currentCell { get; private set; }

    private Animator animator;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        if (animator == null)
            Debug.LogError("ANIMATOR OPP INTROUVABLE !");
        else
            Debug.Log("Animator Opp OK !");

        PlaceOnCell(startCell);
    }

    // ─────────────────────────────────────────
    // PLACEMENT SUR LA GRILLE
    // ─────────────────────────────────────────

    public void PlaceOnCell(Vector2Int cell)
    {
        currentCell = cell;
        transform.position = new Vector3(
            cell.x * cellSize + cellSize / 2f,
            cell.y * cellSize + cellSize / 2f,
            0
        );
    }

    // ─────────────────────────────────────────
    // ANIMATIONS
    // ─────────────────────────────────────────

    public void PlayWalk(bool isWalking)
    {
        animator.SetBool("Walk", isWalking);
    }

    public void PlayAttack()
    {
        animator.ResetTrigger("Attack");
        animator.SetTrigger("Attack");
    }

    public void PlayDefense()
    {
        animator.ResetTrigger("Defense");
        animator.SetTrigger("Defense");
    }

    public void PlayHit()
    {
        animator.ResetTrigger("Hit");
        animator.SetTrigger("Hit");
    }

    public void PlayDie()
    {
        animator.ResetTrigger("Die");
        animator.SetTrigger("Die");
    }

    public void PlayPause()
    {
        animator.SetBool("Walk", false);
    }

    // ─────────────────────────────────────────
    // TEST TOUCHES — a supprimer apres les tests
    // ─────────────────────────────────────────

    void Update()
    {
        if (Keyboard.current.wKey.wasPressedThisFrame)
            PlayWalk(true);

        if (Keyboard.current.wKey.wasReleasedThisFrame)
            PlayWalk(false);

        if (Keyboard.current.aKey.wasPressedThisFrame)
            PlayAttack();

        if (Keyboard.current.sKey.wasPressedThisFrame)
            PlayDefense();

        if (Keyboard.current.dKey.wasPressedThisFrame)
            PlayDie();

        if (Keyboard.current.jKey.wasPressedThisFrame)
            PlayHit();
    }

    // ─────────────────────────────────────────
    // STATS
    // ─────────────────────────────────────────

    public void SetMovePoints(int value) { movePoints = value; }
    public void SetActionPoints(int value) { actionPoints = value; }
    public void SetDamage(int value) { damage = value; }
    public void SetHealth(int value) { health = value; }

    public int GetMovePoints() => movePoints;
    public int GetActionPoints() => actionPoints;
    public int GetDamage() => damage;
    public int GetHealth() => health;

    public void TakeDamage(int amount)
    {
        health -= amount;
        Debug.Log($"Opp recoit {amount} degats. HP restants : {health}");
        if (health <= 0)
            PlayDie();
    }
}