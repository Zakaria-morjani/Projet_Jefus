using System.Collections;
using UnityEngine;

public class OppVisual : MonoBehaviour
{
    [Header("Parametres de la grille")]
    public Vector2Int startCell = new Vector2Int(5, 5);
    public float cellSize = 1f;

    [Header("Stats de l'ennemi")]
    public int movePoints = 5;
    public int actionPoints = 2;
    public int health = 20;
    public int maxHealth = 20;

    [Header("Sorts")]
    public int meleeDamage  = 7;
    public int meleePACost  = 3;
    public int rangedDamage = 3;
    public int rangedPACost = 2;
    public int rangedRange  = 5;

    public Vector2Int currentCell { get; private set; }

    private Animator animator;
    private int baseMovePoints;
    private int baseActionPoints;
    private Transform faceTarget;
    private SpriteRenderer facingSR;

    void Awake()
    {
        facingSR = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (animator == null)
            animator = GetComponentInParent<Animator>();

        if (animator == null)
            Debug.LogError("ANIMATOR OPP INTROUVABLE !");
        else
            Debug.Log("Animator Opp OK !");
    }

    void Start()
    {
        baseMovePoints   = movePoints;
        baseActionPoints = actionPoints;

        // PlaceOnCell(startCell) supprimé — les monstres restent à leur
        // position placée manuellement dans la Scene. GridCombatManager
        // gère le placement sur la grille au début du combat.
    }

    void Update()
    {
        if (faceTarget == null || facingSR == null) return;
        float dx = faceTarget.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.01f) return;
        facingSR.flipX = dx < 0; // héros à gauche → retourner le sprite vers la gauche
    }

    public void SetFaceTarget(Transform target) { faceTarget = target; }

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

    public void SetCurrentCell(Vector2Int cell)
    {
        currentCell = cell;
    }

    // ─────────────────────────────────────────
    // ANIMATIONS — appelées par OppController (map) et CombatManager (arene)
    // ─────────────────────────────────────────

    public void PlayWalk(bool isWalking)
    {
        animator.SetBool("Walk", isWalking);
    }

    public void PlayPause()
    {
        animator.SetBool("Walk", false);
    }

    public void PlayAttack()
    {
        animator.ResetTrigger("Attack");
        animator.SetTrigger("Attack");
        SoundManager.Instance?.PlayAttack();
    }

    public void PlayAttackRanged()
    {
        bool hasSort = false;
        foreach (var p in animator.parameters)
            if (p.name == "Attack_Sort") { hasSort = true; break; }

        string trigger = hasSort ? "Attack_Sort" : "Attack";
        animator.ResetTrigger(trigger);
        animator.SetTrigger(trigger);
        SoundManager.Instance?.PlayAttackDistance();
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

    // ─────────────────────────────────────────
    // RESET
    // ─────────────────────────────────────────
    public void ResetStats()
    {
        health       = maxHealth;
        movePoints   = baseMovePoints;    // valeur Inspector
        actionPoints = baseActionPoints;
        if (animator != null)
            animator.Rebind();
    }

    // ─────────────────────────────────────────
    // STATS
    // ─────────────────────────────────────────
    public void SetMovePoints(int value) { movePoints = value; }
    public void SetActionPoints(int value) { actionPoints = value; }
    public void SetHealth(int value) { health = value; }

    public int GetMovePoints() => movePoints;
    public int GetActionPoints() => actionPoints;
    public int GetHealth() => health;

    public void TakeDamage(int amount)
    {
        if (health <= 0) return;  // déjà mort, ignorer
        health -= amount;
        health = Mathf.Max(0, health);
        Debug.Log($"[OppVisual] Opp reçoit {amount} dégâts. HP restants : {health}");
        if (health <= 0)
        {
            animator?.ResetTrigger("Hit");
            animator?.ResetTrigger("Defense");
            StartCoroutine(DieAndTriggerVictory());
        }
    }

    private IEnumerator DieAndTriggerVictory()
    {
        PlayDie();
        yield return new WaitForSeconds(1.2f);
        GridCombatManager.Instance?.TriggerVictory();
    }
}
