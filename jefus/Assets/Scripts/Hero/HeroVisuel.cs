using UnityEngine;

public class HeroVisual : MonoBehaviour
{
    [Header("Parametres de la grille")]
    public Vector2Int startCell = new Vector2Int(0, 0);
    public float cellSize = 1f;

    [Header("Stats du heros")]
    public int movePoints = 5;
    public int actionPoints = 2;
    public int damage = 5;
    public int maxHealth = 25;
    public int health = 25;

    public Vector2Int currentCell { get; private set; }

    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (animator == null)
            animator = GetComponentInParent<Animator>();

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
    // PLACEMENT LOGIQUE (sans bouger le transform)
    // Appelé par CombatManager qui gère lui-même
    // la position monde via CombatGrid.CellToWorld()
    // ─────────────────────────────────────────

    public void SetCurrentCell(Vector2Int cell)
    {
        currentCell = cell;
    }

    // ─────────────────────────────────────────
    // ANIMATIONS — appelées par HeroController
    // ─────────────────────────────────────────

    public void PlayWalk(bool isWalking)
    {
        animator.SetBool("IsWalking", isWalking);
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
    // RESET
    // ─────────────────────────────────────────
    public void ResetStats()
    {
        health = maxHealth;
        movePoints = 5;
        actionPoints = 2;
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

    public void TakeDamage(int amount)
    {
        health -= amount;
        health = Mathf.Max(0, health);
        Debug.Log($"[HeroVisual] Héros reçoit {amount} dégâts. HP restants : {health}");
        if (health <= 0)
        {
            PlayDie();
            GridCombatManager.Instance?.TriggerDefeat();
        }
    }
}