using UnityEngine;
using UnityEngine.InputSystem;

public class HeroVisual : MonoBehaviour
{
    [Header("Parametres de la grille")]
    public Vector2Int startCell = new Vector2Int(0, 0);
    public float cellSize = 1f;

    [Header("Stats du heros")]
    public int movePoints = 3;
    public int actionPoints = 2;
    public int damage = 10;

    public Vector2Int currentCell { get; private set; }

    private Animator animator;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        if (animator == null)
            Debug.LogError("ANIMATOR INTROUVABLE !");
        else
            Debug.Log("Animator OK !");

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

    public void PlayWalk(bool IsWalking)
    {
        animator.SetBool("IsWalking", IsWalking);
    }

    public void PlayAttack()
    {
        animator.ResetTrigger("Attack");
        animator.SetTrigger("Attack");
    }

    public void PlayAttack_Sort()
    {
        animator.ResetTrigger("Attack_Sort");
        animator.SetTrigger("Attack_Sort");
    }

    public void PlayDie()
    {
        animator.ResetTrigger("Die");
        animator.SetTrigger("Die");
    }

    public void PlayWin()
    {
        animator.ResetTrigger("Win");
        animator.SetTrigger("Win");
    }

    public void PlayJump()
    {
        animator.ResetTrigger("Jump");
        animator.SetTrigger("Jump");
    }

    public void PlayPause()
    {
        animator.SetBool("IsWalking", false);
    }


    // ─────────────────────────────────────────
    // TEST TOUCHES — a supprimer apres les tests
    // ─────────────────────────────────────────

    void Update()
    {
        // Walk seulement quand W est tenu enfonce
        if (Keyboard.current.wKey.wasPressedThisFrame)
            PlayWalk(true);

        if (Keyboard.current.wKey.wasReleasedThisFrame)
            PlayWalk(false);  // retour a Pause automatiquement

        // Attaque
        if (Keyboard.current.aKey.wasPressedThisFrame)
            PlayAttack();
        
        //Attack_Sort
        if (Keyboard.current.sKey.wasPressedThisFrame)
            PlayAttack_Sort();

        // Die
        if (Keyboard.current.dKey.wasPressedThisFrame)
            PlayDie();

        // Jump
        if (Keyboard.current.jKey.wasPressedThisFrame)
            PlayJump();

        // Win
        if (Keyboard.current.vKey.wasPressedThisFrame)
            PlayWin();
    }

    // ─────────────────────────────────────────
    // PLACEMENT LOGIQUE (sans bouger le transform)
    // Appelé par CombatManager qui gère lui-même
    // la position monde via CombatGrid.CellToWorld()
    // ─────────────────────────────────────────

    public void SetCurrentCell(Vector2Int cell)
    {
        // Met à jour uniquement la case logique
        // sans recalculer la position avec cellSize
        currentCell = cell;
    }

    // ─────────────────────────────────────────
    // STATS
    // ─────────────────────────────────────────

    public void SetMovePoints(int value) { movePoints = value; }
    public void SetActionPoints(int value) { actionPoints = value; }
    public void SetDamage(int value) { damage = value; }

    public int GetMovePoints() => movePoints;
    public int GetActionPoints() => actionPoints;
    public int GetDamage() => damage;
}