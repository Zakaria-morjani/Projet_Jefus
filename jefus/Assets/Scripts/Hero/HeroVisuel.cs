using System.Collections;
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
    private int baseMovePoints;
    private int baseActionPoints;
    private Transform faceTarget;

    void Start()
    {
        baseMovePoints = movePoints;
        baseActionPoints = actionPoints;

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

    void Update()
    {
        // 1. Si le HeroController est actif, on est dans l'Overworld. On le laisse gérer le regard.
        HeroController controller = GetComponent<HeroController>();
        if (controller != null && controller.enabled) return;

        // 2. On détermine qui regarder (l'adversaire)
        Transform targetToFace = faceTarget;

        // Si aucune cible n'est définie manuellement, on cherche l'adversaire (Opp ou Boss) dans la scène
        if (targetToFace == null)
        {
            OppVisual opp = Object.FindFirstObjectByType<OppVisual>();
            if (opp != null)
            {
                targetToFace = opp.transform;
            }
        }

        // 3. On oriente le SpriteRenderer proprement
        if (targetToFace != null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();

            if (sr != null)
            {
                float dx = targetToFace.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.01f)
                {
                    // Si dx < 0, l'ennemi est à gauche, on active le flipX
                    sr.flipX = dx < 0;
                }
            }
        }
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

    // ─────────────────────────────────────────
    // PLACEMENT LOGIQUE (sans bouger le transform)
    // ─────────────────────────────────────────

    public void SetCurrentCell(Vector2Int cell)
    {
        currentCell = cell;
    }

    // ─────────────────────────────────────────
    // ANIMATIONS
    // ─────────────────────────────────────────

    public void PlayWalk(bool isWalking)
    {
        animator.SetBool("IsWalking", isWalking);
    }

    public void PlayAttack()
    {
        animator.ResetTrigger("Attack");
        animator.SetTrigger("Attack");
        SoundManager.Instance?.PlayAttack();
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

    public void PlayHit()
    {
        if (animator == null) return;
        animator.ResetTrigger("Hit");
        animator.SetTrigger("Hit");
    }

    public void PlayDefense()
    {
        if (animator == null) return;
        animator.ResetTrigger("Defense");
        animator.SetTrigger("Defense");
    }

    public void PlayPause()
    {
        animator.SetBool("IsWalking", false);
    }

    // ─────────────────────────────────────────
    // RÉACTION AUX ATTAQUES
    // ─────────────────────────────────────────

    public void ReactToAttack(int damage)
    {
        if (health <= 0) return;
        StartCoroutine(ReactCoroutine(damage));
    }

    private IEnumerator ReactCoroutine(int damage)
    {
        if (Random.value < 0.3f)
        {
            int reduced = Mathf.Max(1, damage / 2);
            PlayDefense();
            yield return new WaitForSeconds(0.35f);
            ApplyDamageInternal(reduced);
        }
        else
        {
            PlayHit();
            yield return null;
            ApplyDamageInternal(damage);
        }
    }

    private void ApplyDamageInternal(int amount)
    {
        health -= amount;
        health = Mathf.Max(0, health);
        PlayerStatsManager.Instance?.AddDamageTaken(amount);
        Debug.Log($"[HeroVisual] Héros reçoit {amount} dégâts. HP restants : {health}");
        CombatHUDManager.Instance?.UpdateHealthBars();
        if (health <= 0)
            StartCoroutine(DieAndTriggerDefeat());
    }

    private IEnumerator DieAndTriggerDefeat()
    {
        SoundManager.Instance?.PlayDie();
        PlayDie();
        yield return new WaitForSeconds(1.2f);
        GridCombatManager.Instance?.TriggerDefeat();
    }

    // ─────────────────────────────────────────
    // RESET & STATS
    // ─────────────────────────────────────────
    public void ResetStats()
    {
        health = maxHealth;
        movePoints = baseMovePoints;
        actionPoints = baseActionPoints;
        if (animator != null)
            animator.Rebind();
    }

    public void SetMovePoints(int value) { movePoints = value; }
    public void SetActionPoints(int value) { actionPoints = value; }
    public void SetDamage(int value) { damage = value; }
    public int GetMovePoints() => movePoints;
    public int GetActionPoints() => actionPoints;
    public int GetDamage() => damage;

    // Augmente définitivement PM et PA (survit aux ResetStats entre les combats).
    public void AddPermanentStats(int extraPM, int extraPA)
    {
        baseMovePoints   += extraPM;
        baseActionPoints += extraPA;
        movePoints       += extraPM;
        actionPoints     += extraPA;
    }

    public void TakeDamage(int amount)
    {
        health -= amount;
        health = Mathf.Max(0, health);
        Debug.Log($"[HeroVisual] Héros reçoit {amount} dégâts. HP restants : {health}");
        CombatHUDManager.Instance?.UpdateHealthBars();
        if (health <= 0)
            StartCoroutine(DieAndTriggerDefeat());
    }
}