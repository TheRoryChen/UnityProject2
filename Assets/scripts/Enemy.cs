using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BossController2D : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public float activationDistance = 12f;

    [Header("Movement")]
    public float walkSpeed = 3.5f;
    public float stopDistance = 2.2f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.8f, 0.15f);
    public LayerMask groundMask;

    [Header("Attack Ranges")]
    public float meleeRange = 2.2f;
    public float dashRangeMin = 4f;
    public float dashRangeMax = 10f;
    public float slamRangeMin = 3f;
    public float slamRangeMax = 12f;

    [Header("Melee")]
    public int meleeDamage = 15;
    public float meleeWindup = 0.25f;
    public float meleeRecovery = 0.35f;

    [Header("Dash / Charge")]
    public float dashSpeed = 12f;
    public float dashWindup = 0.35f;
    public float dashDuration = 0.35f;
    public float dashRecovery = 0.6f;
    public int dashDamage = 20;

    [Header("Jump Slam")]
    public float jumpForceY = 12f;
    public float jumpForceX = 6f;
    public float slamWindup = 0.25f;
    public float slamRadius = 2.5f;
    public int slamDamage = 25;
    public float slamRecovery = 0.7f;

    [Header("Damage Filtering")]
    public LayerMask playerHitMask; // set to Player layer

    [Header("Boss Loop")]
    public float attackDecisionInterval = 1.2f; // how often boss chooses an attack
    public float globalCooldown = 1.0f;         // minimum time between attacks

    [Header("Optional Visuals")]
    public Transform visual;
    public Animator animator;

    Rigidbody2D rb;
    bool activated;
    bool grounded;
    float facing = 1f;

    float decisionTimer;
    float globalTimer;

    enum State { Idle, Chase, Windup, Attacking, Recovery }
    State state = State.Idle;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        if (!target)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) target = p.transform;
        }

        if (groundMask == 0) groundMask = LayerMask.GetMask("Ground");
        if (playerHitMask == 0) playerHitMask = LayerMask.GetMask("Player");
    }

    void Update()
    {
        if (!target) return;

        // Activate
        if (!activated)
        {
            if (Vector2.Distance(transform.position, target.position) <= activationDistance)
            {
                activated = true;
                state = State.Chase;
                decisionTimer = 0f;
                globalTimer = 0f;
            }
            else return;
        }

        // Grounded
        if (groundCheck != null)
            grounded = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundMask);

        // Face player
        float dx = target.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.05f) facing = Mathf.Sign(dx);

        if (visual != null)
            visual.localScale = new Vector3(Mathf.Abs(visual.localScale.x) * facing, visual.localScale.y, visual.localScale.z);

        // Timers
        decisionTimer -= Time.deltaTime;
        globalTimer -= Time.deltaTime;

        // Animator hooks (optional)
        if (animator != null)
        {
            animator.SetFloat("speed", Mathf.Abs(rb.linearVelocity.x));
            animator.SetBool("grounded", grounded);
        }

        // Decide attacks periodically while chasing
        if (state == State.Chase && decisionTimer <= 0f && globalTimer <= 0f)
        {
            decisionTimer = attackDecisionInterval;
            TryPickAndStartAttack();
        }
    }

    void FixedUpdate()
    {
        if (!activated || !target) return;

        if (state != State.Chase) return;

        // Simple chase
        float dx = target.position.x - transform.position.x;
        float absDx = Mathf.Abs(dx);

        if (absDx <= stopDistance)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float dir = Mathf.Sign(dx);
        rb.linearVelocity = new Vector2(dir * walkSpeed, rb.linearVelocity.y);
    }

    void TryPickAndStartAttack()
    {
        float dist = Vector2.Distance(transform.position, target.position);

        // Priority: if close -> melee
        if (dist <= meleeRange)
        {
            StartCoroutine(Melee());
            return;
        }

        // If in slam range and grounded -> slam
        if (grounded && dist >= slamRangeMin && dist <= slamRangeMax && Random.value < 0.5f)
        {
            StartCoroutine(JumpSlam());
            return;
        }

        // If in dash range and grounded -> dash
        if (grounded && dist >= dashRangeMin && dist <= dashRangeMax)
        {
            StartCoroutine(Dash());
            return;
        }

        // Otherwise: just keep chasing
    }

    IEnumerator Melee()
    {
        state = State.Windup;
        globalTimer = globalCooldown;

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (animator != null) animator.SetTrigger("melee");
        Debug.Log("BOSS: MELEE windup");

        yield return new WaitForSeconds(meleeWindup);

        state = State.Attacking;
        Debug.Log("BOSS: MELEE hit");

        Vector2 centre = (Vector2)transform.position + Vector2.right * facing * 1.0f;
        Collider2D hit = Physics2D.OverlapCircle(centre, 1.0f, playerHitMask);
        if (hit != null)
        {
            var hp = hit.GetComponentInParent<Health>();
            if (hp != null) hp.Damage(meleeDamage);
        }

        state = State.Recovery;
        yield return new WaitForSeconds(meleeRecovery);

        state = State.Chase;
    }

    IEnumerator Dash()
    {
        state = State.Windup;
        globalTimer = globalCooldown;

        rb.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetTrigger("dash");
        Debug.Log("BOSS: DASH windup");

        yield return new WaitForSeconds(dashWindup);

        state = State.Attacking;
        Debug.Log("BOSS: DASH go");

        float t = 0f;
        while (t < dashDuration)
        {
            rb.linearVelocity = new Vector2(facing * dashSpeed, rb.linearVelocity.y);

            // damage if we touch player during dash
            Collider2D hit = Physics2D.OverlapCircle((Vector2)transform.position, 1.0f, playerHitMask);
            if (hit != null)
            {
                var hp = hit.GetComponentInParent<Health>();
                if (hp != null) hp.Damage(dashDamage);
            }

            t += Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = Vector2.zero;

        state = State.Recovery;
        Debug.Log("BOSS: DASH recovery");
        yield return new WaitForSeconds(dashRecovery);

        state = State.Chase;
    }

    IEnumerator JumpSlam()
    {
        state = State.Windup;
        globalTimer = globalCooldown;

        rb.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetTrigger("slam");
        Debug.Log("BOSS: SLAM windup");

        yield return new WaitForSeconds(slamWindup);

        state = State.Attacking;
        Debug.Log("BOSS: SLAM jump");

        rb.linearVelocity = new Vector2(facing * jumpForceX, jumpForceY);

        // wait for landing
        while (!grounded)
            yield return null;

        Debug.Log("BOSS: SLAM land AOE");

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, slamRadius, playerHitMask);
        foreach (var h in hits)
        {
            var hp = h.GetComponentInParent<Health>();
            if (hp != null) hp.Damage(slamDamage);
        }

        state = State.Recovery;
        yield return new WaitForSeconds(slamRecovery);

        state = State.Chase;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(groundCheck ? groundCheck.position : transform.position, groundCheckSize);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, meleeRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, slamRadius);
    }
}
