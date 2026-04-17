using UnityEngine;

public class OppController : MonoBehaviour
{
    private Rigidbody2D rb;
    private OppVisual oppVisual;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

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
    }

    void Update()
    {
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
}
