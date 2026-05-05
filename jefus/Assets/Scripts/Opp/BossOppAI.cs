using System.Collections;
using UnityEngine;

/// <summary>
/// IA du boss.
///
/// COMBAT  : identique à OppAI (héritage, rien à changer).
///
/// OVERWORLD : patrouille sur des positions en coordonnées monde
///   définies directement dans l'Inspector (Vector2[], pas besoin de GameObjects).
///   - À chaque waypoint il s'arrête waitAtWaypoint secondes.
///   - Bloqué (obstacle) → tente la direction perpendiculaire 0.5 s,
///     puis saute au waypoint suivant.
///   - Sans waypoints → le boss reste sur place (BossOppController
///     a déjà bloqué le roam aléatoire d'OppController).
/// </summary>
public class BossOppAI : OppAI
{
    [Header("Patrouille overworld — coordonnées monde (X,Y)")]
    [Tooltip("Remplis les cases avec les coordonnées monde de tes waypoints. Pas besoin de GameObjects.")]
    [SerializeField] private Vector2[] patrolPositions;

    [Header("Réglages patrouille")]
    [SerializeField] private float patrolSpeed        = 1.5f;
    [SerializeField] private float waypointReachDist  = 0.5f;  // distance pour considérer le point atteint
    [SerializeField] private float waitAtWaypoint     = 0.8f;
    [SerializeField] private float stuckCheckInterval = 0.4f;  // fréquence de vérification blocage
    [SerializeField] private float stuckThreshold     = 0.06f; // déplacement minimum par intervalle

    private Rigidbody2D   bossRb;
    private SpriteRenderer bossSr;
    private OppVisual      bossVisual;
    private OppController  oppCtrl;
    private int            currentIndex = 0;

    // Unity appelle OppAI.Start() ET ce Start() automatiquement (message system).
    new void Start()
    {
        bossRb     = GetComponent<Rigidbody2D>();
        bossSr     = GetComponentInChildren<SpriteRenderer>();
        bossVisual = GetComponent<OppVisual>() ?? GetComponentInChildren<OppVisual>();
        oppCtrl    = GetComponent<OppController>();

        if (patrolPositions != null && patrolPositions.Length > 0)
            StartCoroutine(PatrolRoutine());
    }

    // ─────────────────────────────────────────
    // PATROUILLE OVERWORLD
    // ─────────────────────────────────────────

    private IEnumerator PatrolRoutine()
    {
        while (true)
        {
            // ── Combat en cours : OppController est désactivé → on attend ──
            if (oppCtrl != null && !oppCtrl.enabled)
            {
                if (bossRb != null) bossRb.linearVelocity = Vector2.zero;
                bossVisual?.PlayWalk(false);
                yield return new WaitForSeconds(0.1f);
                continue;
            }
            Vector2 target = patrolPositions[currentIndex];
            bossVisual?.PlayWalk(true);

            float   stuckTimer = 0f;
            Vector3 lastPos    = transform.position;

            // ── Marche vers le waypoint courant ──
            while (Vector2.Distance(transform.position, target) > waypointReachDist)
            {
                // Combat démarré en cours de route
                if (oppCtrl != null && !oppCtrl.enabled)
                {
                    if (bossRb != null) bossRb.linearVelocity = Vector2.zero;
                    goto WaypointDone;
                }

                Vector2 dir = (target - (Vector2)transform.position).normalized;
                if (bossRb != null) bossRb.linearVelocity = dir * patrolSpeed;

                // Flip sprite selon direction horizontale
                if (bossSr != null && Mathf.Abs(dir.x) > 0.05f)
                    bossSr.flipX = dir.x < 0;

                yield return null;

                // ── Détection de blocage ──
                stuckTimer += Time.deltaTime;
                if (stuckTimer >= stuckCheckInterval)
                {
                    if (Vector3.Distance(transform.position, lastPos) < stuckThreshold)
                    {
                        // Bloquer → direction perpendiculaire 0.5 s
                        Vector2 perp = new Vector2(-dir.y, dir.x);
                        if (bossRb != null) bossRb.linearVelocity = perp * patrolSpeed;
                        yield return new WaitForSeconds(0.5f);

                        // Toujours bloqué → sauter au waypoint suivant
                        float moved = Vector3.Distance(transform.position, lastPos);
                        if (moved < stuckThreshold * 2f)
                            goto WaypointDone;
                    }
                    stuckTimer = 0f;
                    lastPos    = transform.position;
                }
            }

            WaypointDone:
            if (bossRb != null) bossRb.linearVelocity = Vector2.zero;
            bossVisual?.PlayWalk(false);

            yield return new WaitForSeconds(waitAtWaypoint);
            currentIndex = (currentIndex + 1) % patrolPositions.Length;
        }
    }
}
