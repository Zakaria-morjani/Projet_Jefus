using System.Collections;
using UnityEngine;

/// <summary>
/// IA du boss.
///
/// COMBAT  : identique à OppAI (héritage, rien à changer).
///
/// OVERWORLD : patrouille sur des Transform (GameObjects) définis dans l'Inspector.
///   - S'il n'y a pas de points de patrouille, OppController prendra le relais pour du déplacement aléatoire.
///   - S'arrête proprement quand le combat s'enclenche (oppCtrl désactivé).
/// </summary>
public class BossOppAI : OppAI
{
    [Header("Patrouille overworld — Points de passage (Transforms)")]
    [Tooltip("Glisse ici tes GameObjects WP (WP_1, WP_2, etc.). Vide = déplacement aléatoire.")]
    [SerializeField] private Transform[] patrolPoints;

    [Header("Réglages patrouille")]
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float waypointReachDist = 0.5f;  // distance pour considérer le point atteint
    [SerializeField] private float waitAtWaypoint = 0.8f;
    [SerializeField] private float stuckCheckInterval = 0.4f;  // fréquence de vérification blocage
    [SerializeField] private float stuckThreshold = 0.06f; // déplacement minimum par intervalle

    private Rigidbody2D bossRb;
    private SpriteRenderer bossSr;
    private OppVisual bossVisual;
    private OppController oppCtrl;
    private int currentIndex = 0;

    // Gère l'état de collision pour éviter que la patrouille force dans le mur
    private bool isBouncing = false;

    public bool HasPatrolPoints() => patrolPoints != null && patrolPoints.Length > 0;

    /// <summary>
    /// Redémarre la patrouille — appelé par GridCombatManager après la fin d'un combat.
    /// </summary>
    public void RestartPatrol()
    {
        StopAllCoroutines();
        StartCoroutine(DelayedInit());
    }

    // Utiliser OnEnable avec un délai évite de masquer ("hide") les fonctions Awake() et Start() cruciales de OppAI
    void OnEnable()
    {
        StartCoroutine(DelayedInit());
    }

    private IEnumerator DelayedInit()
    {
        // Attend 1 frame pour s'assurer que OppAI.Awake() et OppAI.Start() ont bien terminé leur travail
        yield return null;

        bossRb = GetComponent<Rigidbody2D>();
        bossSr = GetComponentInChildren<SpriteRenderer>();
        bossVisual = GetComponent<OppVisual>() ?? GetComponentInChildren<OppVisual>();
        oppCtrl = GetComponent<OppController>();

        if (HasPatrolPoints())
        {
            StartCoroutine(PatrolRoutine());
        }
    }

    // ─────────────────────────────────────────
    // PATROUILLE OVERWORLD
    // ─────────────────────────────────────────

    private IEnumerator PatrolRoutine()
    {
        while (true)
        {
            // ── Si le combat commence (Arene), on met tout en pause ──
            if (oppCtrl != null && !oppCtrl.enabled)
            {
                StopOverworldMovement();
                yield return new WaitForSeconds(0.1f);
                continue;
            }

            // On récupère la position X,Y du Transform (WP) actuel
            Vector2 target = patrolPoints[currentIndex].position;
            yield return StartCoroutine(MoveToWaypoint(target));

            if (oppCtrl != null && oppCtrl.enabled)
            {
                yield return new WaitForSeconds(waitAtWaypoint);
                currentIndex = (currentIndex + 1) % patrolPoints.Length;
            }
        }
    }

    private IEnumerator MoveToWaypoint(Vector2 target)
    {
        bossVisual?.PlayWalk(true);
        float stuckTimer = 0f;
        Vector3 lastPos = transform.position;

        while (Vector2.Distance(transform.position, target) > waypointReachDist)
        {
            // Arrêt immédiat si le combat démarre
            if (oppCtrl != null && !oppCtrl.enabled)
            {
                StopOverworldMovement();
                yield break;
            }

            // Si on ne subit pas un rebond de collision, on avance
            if (!isBouncing)
            {
                Vector2 dir = (target - (Vector2)transform.position).normalized;
                if (bossRb != null) bossRb.linearVelocity = dir * patrolSpeed;

                if (bossSr != null && Mathf.Abs(dir.x) > 0.05f)
                    bossSr.flipX = dir.x < 0;

                // Détection de blocage (sans collision claire)
                stuckTimer += Time.deltaTime;
                if (stuckTimer >= stuckCheckInterval)
                {
                    if (Vector3.Distance(transform.position, lastPos) < stuckThreshold)
                    {
                        Vector2 perp = new Vector2(-dir.y, dir.x);
                        OnBump(perp); // Force un rebond perpendiculaire
                    }
                    stuckTimer = 0f;
                    lastPos = transform.position;
                }
            }
            else
            {
                // Réinitialise le timer anti-blocage pendant un rebond
                stuckTimer = 0f;
                lastPos = transform.position;
            }

            yield return null;
        }

        StopOverworldMovement();
    }

    /// <summary>
    /// Appelée par BossOppController quand le boss heurte un objet
    /// </summary>
    public void OnBump(Vector2 bounceDir)
    {
        if (isBouncing || (oppCtrl != null && !oppCtrl.enabled)) return;
        StartCoroutine(BounceRoutine(bounceDir));
    }

    private IEnumerator BounceRoutine(Vector2 bounceDir)
    {
        isBouncing = true;
        if (bossRb != null) bossRb.linearVelocity = bounceDir * patrolSpeed;
        yield return new WaitForSeconds(0.5f);
        isBouncing = false;
    }

    private void StopOverworldMovement()
    {
        if (bossRb != null) bossRb.linearVelocity = Vector2.zero;
        bossVisual?.PlayWalk(false);
    }
}