using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class HardFlyingEnemy : MonoBehaviour
{
    [Header("Target")]
    public Transform target;              // drag Player here
    public float activationDistance = 10f;

    [Header("Movement")]
    public float moveSpeed = 4f;          // normal hover speed
    public float hoverDistance = 3f;      // ideal distance from player
    public float verticalOffset = 1.5f;   // tries to stay a bit above player

    [Header("Dash Attack")]
    public float dashSpeed = 12f;         // how fast the dash is
    public float dashRange = 6f;          // only dash if within this distance
    public float dashDuration = 0.25f;    // how long the dash lasts
    public float dashCooldown = 2f;       // time between dashes
    public float dashWindupTime = 0.25f;  // short delay before dash starts

    [Header("Enrage (low HP = harder)")]
    public Health health;                 // drag the Health script here
    [Range(0f, 1f)] public float enrageThreshold = 0.4f; // 40% HP
    public float enragedSpeedMultiplier = 1.5f;
    public float enragedDashMultiplier = 1.4f;

    [Header("Visual")]
    public Transform visual;              // optional, for flipping sprite

    Rigidbody2D rb;
    bool activated;
    bool enraged;

    enum State { Idle, Hover, Windup, Dash, Recover }
    State state = State.Idle;

    float dashTimer;
    float stateTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (!target)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p) target = p.transform;
        }
    }

    void Update()
    {
        if (!target) return;

        // Check activation
        if (!activated)
        {
            float dist = Vector2.Distance(transform.position, target.position);
            if (dist <= activationDistance)
            {
                activated = true;
                state = State.Hover;
            }
        }

        // Enrage check
        if (!enraged && health != null && health.currentHP <= health.maxHP * enrageThreshold)
        {
            enraged = true;
            moveSpeed *= enragedSpeedMultiplier;
            dashSpeed *= enragedDashMultiplier;
        }

        // Dash cooldown timer
        dashTimer -= Time.deltaTime;

        switch (state)
        {
            case State.Hover:
                TryStartDash();
                break;

            case State.Windup:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    state = State.Dash;
                    stateTimer = dashDuration;
                    // lock in dash direction toward current player position
                    Vector2 dir = (target.position - transform.position).normalized;
                    rb.linearVelocity = dir * dashSpeed;
                }
                break;

            case State.Dash:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    state = State.Recover;
                    stateTimer = 0.2f;
                    rb.linearVelocity = Vector2.zero;
                }
                break;

            case State.Recover:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    state = State.Hover;
                }
                break;
        }

        // Flip to face player (visual only)
        if (visual && target)
        {
            float dx = target.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.01f)
            {
                float facing = Mathf.Sign(dx);
                visual.localScale = new Vector3(Mathf.Abs(visual.localScale.x) * facing,
                                                visual.localScale.y,
                                                visual.localScale.z);
            }
        }
    }

    void FixedUpdate()
    {
        if (!activated || state != State.Hover || target == null) return;

        // Desired hover position around player
        Vector2 toPlayer = target.position - transform.position;
        float dist = toPlayer.magnitude;

        // Keep a ring around the player
        Vector2 desiredPos = (Vector2)target.position +
                             (toPlayer.normalized * -hoverDistance) +   // stay around
                             Vector2.up * verticalOffset;               // a bit above

        Vector2 moveDir = (desiredPos - (Vector2)transform.position).normalized;
        float speed = moveSpeed;

        // small slowdown when very close
        if (dist < hoverDistance * 0.7f)
            speed *= 0.5f;

        rb.linearVelocity = moveDir * speed;
    }

    void TryStartDash()
    {
        if (!target) return;

        if (dashTimer > 0f) return; // still on cooldown

        float dist = Vector2.Distance(transform.position, target.position);
        if (dist > dashRange) return;

        // enter windup state
        state = State.Windup;
        stateTimer = dashWindupTime;
        dashTimer = dashCooldown;

        // small stop before dash
        rb.linearVelocity = Vector2.zero;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, activationDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, dashRange);
    }
}
