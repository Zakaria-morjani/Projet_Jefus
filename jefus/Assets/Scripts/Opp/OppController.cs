using System.Collections;
using UnityEngine;

public class OppController : MonoBehaviour
{
    private Rigidbody2D rb;
    private OppVisual oppVisual;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    [Header("Déplacement aléatoire sur la map")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float minWaitTime = 1f;
    [SerializeField] private float maxWaitTime = 4f;
    [SerializeField] private float minMoveTime = 1f;
    [SerializeField] private float maxMoveTime = 2.5f;

    private bool canRoam = true;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        oppVisual = GetComponent<OppVisual>();
        if (oppVisual == null)
            oppVisual = GetComponentInChildren<OppVisual>();

        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Lance la routine de déplacement automatique si on a un Rigidbody
        if (rb != null)
        {
            StartCoroutine(RoamRoutine());
        }
    }

    void Update()
    {
        // Ton code original pour gérer les animations reste le même
        bool isMoving = rb != null && rb.linearVelocity.sqrMagnitude > 0.01f;

        if (oppVisual != null)
        {
            if (isMoving) oppVisual.PlayWalk(true);
            else oppVisual.PlayPause();
        }
        else if (animator != null)
        {
            animator.SetBool("Walk", isMoving);
        }

        // Flip du sprite selon le déplacement horizontal
        if (rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.01f && spriteRenderer != null)
            spriteRenderer.flipX = rb.linearVelocity.x < 0;
    }

    /// <summary>
    /// Coroutine qui alterne entre pauses et déplacements dans une direction aléatoire.
    /// </summary>
    private IEnumerator RoamRoutine()
    {
        while (canRoam)
        {
            // 1. Phase de pause
            if (rb != null) rb.linearVelocity = Vector2.zero;
            float waitTime = Random.Range(minWaitTime, maxWaitTime);
            yield return new WaitForSeconds(waitTime);

            // 2. Choisir une direction aléatoire
            Vector2 randomDirection = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;

            // 3. Phase de mouvement
            if (rb != null) rb.linearVelocity = randomDirection * moveSpeed;
            float moveTime = Random.Range(minMoveTime, maxMoveTime);
            yield return new WaitForSeconds(moveTime);
        }
    }

    /// <summary>
    /// Appelle cette fonction quand le combat commence pour stopper le déplacement sur la map.
    /// </summary>
    public void StopRoaming()
    {
        canRoam = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        StopAllCoroutines();
    }
}