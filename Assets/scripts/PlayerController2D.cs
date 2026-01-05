using UnityEngine;

public class PlayerController2D : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 8f;
    public float acceleration = 60f;
    public float deceleration = 80f;
    public float jumpForce = 12f;
    public float fallMultiplier = 2.5f;

    [Header("Double Jump")]
    public bool enableDoubleJump = true;
    public float doubleJumpForce = 11f;
    public float doubleJumpCooldown = 0.15f;

    [Header("Knockback")]
    public float knockbackForceX = 8f;
    public float knockbackForceY = 6f;
    public float knockbackDuration = 0.18f; // movement lock

    [Header("Combat")]
    public float attackCD = 0.3f;
    public float attackEnableTime = 0.08f;
    public Transform attackPoint;

    [Header("Ground Check")]
    public Transform feet;
    public Vector2 feetBoxSize = new Vector2(0.6f, 0.15f);
    public LayerMask groundMask;

    [Header("Ledge Assist")]
    public float ledgeRayDistance = 0.1f;
    public float ledgeNudgeUp = 0.02f;

    [Header("Visuals")]
    public Transform visual;
    public Animator animator;

    Rigidbody2D rb;
    bool grounded;
    bool wasGrounded;

    float atkTimer;
    Collider2D hitbox;
    Vector3 attackOffset;
    float facing = 1f;

    float inputX;
    bool jumpPressed;

    int jumpsRemaining = 0;
    float doubleJumpCDTimer = 0f;

    float knockbackTimer = 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (animator == null && visual != null)
            animator = visual.GetComponent<Animator>();

        if (attackPoint != null)
        {
            hitbox = attackPoint.GetComponent<Collider2D>();
            if (hitbox != null) hitbox.enabled = false;
            attackOffset = attackPoint.localPosition;
        }

        if (groundMask == 0)
            groundMask = LayerMask.GetMask("Ground");

        jumpsRemaining = enableDoubleJump ? 1 : 0;
    }

    void Update()
    {
        inputX = Input.GetAxisRaw("Horizontal");

        if (Input.GetButtonDown("Jump"))
            jumpPressed = true;

        atkTimer -= Time.deltaTime;
        if (atkTimer <= 0f && Input.GetButtonDown("Fire1"))
            StartCoroutine(Swing());

        // Face direction (visual only)
        if (inputX != 0f)
        {
            facing = Mathf.Sign(inputX);

            if (visual != null)
                visual.localScale = new Vector3(facing, 1f, 1f);

            if (attackPoint != null)
            {
                attackPoint.localPosition = new Vector3(
                    Mathf.Abs(attackOffset.x) * facing,
                    attackOffset.y,
                    attackOffset.z
                );
            }
        }

        // Animator parameters
        if (animator != null)
        {
            animator.SetFloat("speed", Mathf.Abs(rb.linearVelocity.x));
            animator.SetBool("grounded", grounded);
        }
    }

    void FixedUpdate()
    {
        // timers
        if (doubleJumpCDTimer > 0f) doubleJumpCDTimer -= Time.fixedDeltaTime;
        if (knockbackTimer > 0f) knockbackTimer -= Time.fixedDeltaTime;

        // Ground check
        if (feet != null)
            grounded = Physics2D.OverlapBox(feet.position, feetBoxSize, 0f, groundMask);

        // Reset double jump on LAND
        if (!wasGrounded && grounded)
        {
            jumpsRemaining = enableDoubleJump ? 1 : 0;
            doubleJumpCDTimer = 0f;
        }
        wasGrounded = grounded;

        // Movement (disabled during knockback)
        if (knockbackTimer <= 0f)
        {
            float targetVx = inputX * moveSpeed;
            float vx = rb.linearVelocity.x;
            float rate = Mathf.Abs(targetVx) > 0.01f ? acceleration : deceleration;
            vx = Mathf.MoveTowards(vx, targetVx, rate * Time.fixedDeltaTime);

            rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
        }

        // Jump / Double Jump (disabled during knockback)
        if (jumpPressed)
        {
            jumpPressed = false;

            if (knockbackTimer <= 0f)
            {
                if (grounded)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                    doubleJumpCDTimer = doubleJumpCooldown;
                }
                else if (enableDoubleJump && jumpsRemaining > 0 && doubleJumpCDTimer <= 0f)
                {
                    jumpsRemaining--;
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, doubleJumpForce);
                    doubleJumpCDTimer = doubleJumpCooldown;
                }
            }
        }

        // Better fall (always applies)
        if (rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }

        // Ledge assist (only when not in knockback)
        if (knockbackTimer <= 0f && grounded && Mathf.Abs(inputX) > 0.01f && feet != null)
        {
            Vector2 dir = new Vector2(Mathf.Sign(inputX), 0f);
            RaycastHit2D hit = Physics2D.Raycast(feet.position, dir, ledgeRayDistance, groundMask);

            if (hit.collider != null)
                rb.position += Vector2.up * ledgeNudgeUp;
        }
    }

    /// <summary>
    /// Call this from enemy/hazard when the player takes contact damage.
    /// Example: pc.ApplyKnockback(enemyTransform.position);
    /// </summary>
    public void ApplyKnockback(Vector2 fromPosition)
    {
        float dir = Mathf.Sign(((Vector2)transform.position - fromPosition).x);
        if (dir == 0) dir = -facing;

        knockbackTimer = knockbackDuration;

        // Override velocity so input can't cancel it instantly
        rb.linearVelocity = new Vector2(dir * knockbackForceX, knockbackForceY);
    }

    System.Collections.IEnumerator Swing()
    {
        atkTimer = attackCD;

        if (animator != null)
            animator.SetTrigger("attack");

        yield return new WaitForSeconds(0.06f);

        if (hitbox != null)
            hitbox.enabled = true;

        yield return new WaitForSeconds(attackEnableTime);

        if (hitbox != null)
            hitbox.enabled = false;
    }

    void OnDrawGizmosSelected()
    {
        if (feet != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(feet.position, feetBoxSize);

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(feet.position, feet.position + Vector3.right * 0.1f);
            Gizmos.DrawLine(feet.position, feet.position + Vector3.left * 0.1f);
        }
    }
}
