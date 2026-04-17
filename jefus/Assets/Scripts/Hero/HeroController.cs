using UnityEngine;
using UnityEngine.InputSystem;

public class HeroController : MonoBehaviour
{
    public float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Vector2 movement;
    private HeroVisual heroVisual;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        heroVisual = GetComponent<HeroVisual>();
        if (heroVisual == null)
            heroVisual = GetComponentInChildren<HeroVisual>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (heroVisual == null)
            Debug.LogError("HeroVisual introuvable !");
        if (animator == null)
            Debug.LogError("Animator introuvable !");
    }

    void Update()
    {
        movement = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) movement.y += 1;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) movement.y -= 1;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) movement.x -= 1;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) movement.x += 1;
        }

        movement = movement.normalized;

        bool isMoving = movement != Vector2.zero;

        // Passer par HeroVisual si disponible, sinon directement sur l'Animator
        if (heroVisual != null)
        {
            if (isMoving) heroVisual.PlayWalk(true);
            else heroVisual.PlayPause();
        }
        else if (animator != null)
        {
            animator.SetBool("IsWalking", isMoving);
        }

        if (movement.x != 0 && spriteRenderer != null)
            spriteRenderer.flipX = movement.x < 0;
    }

    void FixedUpdate()
    {
        rb.MovePosition(rb.position + movement * moveSpeed * Time.fixedDeltaTime);
    }
}
