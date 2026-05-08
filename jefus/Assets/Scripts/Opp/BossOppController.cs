using UnityEngine;

/// <summary>
/// Déplacement du boss sur la map.
/// - Masse massive : le héros ne peut absolument pas pousser le boss.
/// - S'il a des points de patrouille dans BossOppAI, il les suit et gère ses collisions intelligemment.
/// - S'il n'en a pas, il hérite du mouvement aléatoire de OppController.
/// </summary>
public class BossOppController : OppController
{
    private Rigidbody2D bossRb;

    void Awake()
    {
        bossRb = GetComponent<Rigidbody2D>();
        if (bossRb != null)
        {
            // Masse extrême pour empêcher le héros de le pousser
            bossRb.mass = 100000f;
        }

        BossOppAI ai = GetComponent<BossOppAI>();
        if (ai != null && ai.HasPatrolPoints())
        {
            overrideMovement = true; // BossOppAI prend le contrôle
        }
        else
        {
            overrideMovement = false; // OppController gère le roam aléatoire standard
        }
    }

    void OnCollisionEnter2D(Collision2D col)
    {
        // Ignore le héros et les autres monstres
        if (col.gameObject.CompareTag("Player")) return;
        if (col.gameObject.GetComponent<OppController>() != null) return;

        if (bossRb == null) return;

        // Calcul de la direction de rebond
        Vector2 bounce = -col.relativeVelocity.normalized;
        if (bounce == Vector2.zero)
        {
            bounce = (transform.position - col.transform.position).normalized;
        }

        float angle = Random.Range(45f, 135f) * (Random.value > 0.5f ? 1f : -1f);
        bounce = Quaternion.Euler(0, 0, angle) * bounce;

        BossOppAI ai = GetComponent<BossOppAI>();
        if (ai != null && ai.HasPatrolPoints())
        {
            // Déclenche un changement de direction via l'IA pour ne pas entrer en conflit avec la patrouille
            ai.OnBump(bounce.normalized);
        }
        else
        {
            // Si pas de patrouille, comportement aléatoire classique
            bossRb.linearVelocity = bounce.normalized * 2f;
        }
    }
}