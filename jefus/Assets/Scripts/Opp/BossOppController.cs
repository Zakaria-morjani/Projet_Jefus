using UnityEngine;

/// <summary>
/// Déplacement du boss sur la map.
/// - Masse 100 : le héros ne peut pas pousser le boss.
/// - Mouvement aléatoire hérité d'OppController.
/// - OnCollisionEnter2D : dévie dans une direction aléatoire perpendiculaire
///   quand il percute un obstacle (mur, arbre, etc.).
/// </summary>
public class BossOppController : OppController
{
    private Rigidbody2D bossRb;

    new void Awake()
    {
        bossRb = GetComponent<Rigidbody2D>();
        if (bossRb != null) bossRb.mass = 100f;
        overrideMovement = false; // OppController gère le roam aléatoire
    }

    void OnCollisionEnter2D(Collision2D col)
    {
        // Ignore le héros et les autres monstres
        if (col.gameObject.CompareTag("Player")) return;
        if (col.gameObject.GetComponent<OppController>() != null) return;

        // Déviation : direction opposée légèrement aléatoire
        if (bossRb == null) return;
        Vector2 bounce = -col.relativeVelocity.normalized;
        // Ajouter une rotation aléatoire entre 45° et 135° pour ne pas repartir droit dans le mur
        float angle = Random.Range(45f, 135f) * (Random.value > 0.5f ? 1f : -1f);
        bounce = Quaternion.Euler(0, 0, angle) * bounce;
        bossRb.linearVelocity = bounce.normalized * bossRb.linearVelocity.magnitude;
    }
}
