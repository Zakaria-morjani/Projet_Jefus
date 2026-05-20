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
    [Header("Effets Visuels")]
    public ParticleSystem healParticles; 
    public int health = 25;
    public bool isDefending = true;

    public Vector2Int currentCell { get; private set; }

    private Animator animator;
    private int baseMovePoints;
    private int baseActionPoints;
    private Transform faceTarget;
    private HeroController heroController;
    private SpriteRenderer cachedSR;
    private OppVisual cachedOppForFacing;
    private Coroutine flashCoroutine;

    void Start()
    {
        baseMovePoints   = movePoints;
        baseActionPoints = actionPoints;

        animator = GetComponent<Animator>()
                ?? GetComponentInChildren<Animator>()
                ?? GetComponentInParent<Animator>();
        if (animator == null)
            Debug.LogError("[HeroVisual] Animator introuvable !");

        heroController = GetComponent<HeroController>();
        cachedSR = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        PlaceOnCell(startCell);
    }

    void Update()
    {
        // Dans l'Overworld (HeroController actif), le regard est géré par HeroController.
        if (heroController != null && heroController.enabled) return;

        // En combat, utiliser la cible assignée ; en fallback, trouver l'OppVisual (résultat mis en cache).
        Transform targetToFace = faceTarget;
        if (targetToFace == null)
        {
            if (cachedOppForFacing == null)
                cachedOppForFacing = Object.FindFirstObjectByType<OppVisual>();
            if (cachedOppForFacing != null)
                targetToFace = cachedOppForFacing.transform;
        }

        if (targetToFace != null && cachedSR != null)
        {
            float dx = targetToFace.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.01f)
                cachedSR.flipX = dx < 0;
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

    public int GetBaseActionPoints()
    {
        return baseActionPoints;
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
        // Si le mode défense est actif, on réduit les dégâts de 50%
        if (isDefending)
        {
            amount = Mathf.RoundToInt(amount * 0.5f);
            Debug.Log($"[HeroVisual] Défense active ! Dégâts réduits à : {amount}");
        }

        health -= amount;
        health = Mathf.Max(0, health);
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashRed());
        PlayerStatsManager.Instance?.AddDamageTaken(amount);
        Debug.Log($"[HeroVisual] Héros reçoit {amount} dégâts. HP restants : {health}");

        CombatHUDManager.Instance?.RefreshHUD();

        if (health <= 0)
            StartCoroutine(DieAndTriggerDefeat());
    }

    private IEnumerator FlashRed()
    {
        if (cachedSR != null) cachedSR.color = Color.red;
        yield return new WaitForSeconds(0.2f);
        if (cachedSR != null) cachedSR.color = Color.white;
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
        if (isDefending)
        {
            amount = Mathf.RoundToInt(amount * 0.5f);
        }

        health -= amount;
        health = Mathf.Max(0, health);
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashRed());
        PlayerStatsManager.Instance?.AddDamageTaken(amount);

        CombatHUDManager.Instance?.RefreshHUD();

        if (health <= 0)
            StartCoroutine(DieAndTriggerDefeat());
    }
    // ─────────────────────────────────────────
    // SOIN
    // ─────────────────────────────────────────
    public void Heal(int amount)
    {
        if (health <= 0) return; // Un héros mort ne se soigne pas

        health += amount;
        health = Mathf.Min(health, maxHealth); // On s'assure de ne pas dépasser le max

        Debug.Log($"[HeroVisual] Héros soigné de {amount} PV. HP actuels : {health}");

        if (healParticles != null)
        {
            healParticles.Play();
        }
        // On prévient l'UI de se mettre à jour
        CombatHUDManager.Instance?.UpdateHealthBars();
    }

    // ─── GESTION DE LA POSTURE DE DÉFENSE EN CONTINU ───
    public void SetDefensePosture(bool active)
    {
        isDefending = active;
        if (animator != null)
        {
            // On active ou désactive la garde prolongée dans l'Animator
            animator.SetBool("IsDefending", active);

            // On déclenche quand même l'animation initiale au moment du clic
            if (active)
            {
                animator.ResetTrigger("Defense");
                animator.SetTrigger("Defense");
            }
        }
    }
}

