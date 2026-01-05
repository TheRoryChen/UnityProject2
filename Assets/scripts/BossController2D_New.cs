using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BossController2D_New : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public float activationDistance = 14f;

    [Header("Movement")]
    public float runSpeed = 4.0f;
    [Tooltip("Must be smaller than meleeRange. Script auto-fixes if not.")]
    public float stopDistance = 1.5f;

    [Header("Strafe / Backstep (makes boss harder)")]
    [Range(0f, 1f)] public float strafeChance = 0.25f;
    public float strafeSpeed = 2.5f;
    public float strafeTime = 0.45f;
    public float strafeCooldown = 1.0f;

    [Header("Attack (Sword Sweep)")]
    public float meleeRange = 2.2f;
    public float windupTime = 0.18f;
    public float recoveryTime = 0.35f;
    public float attackCooldown = 0.9f;

    [Header("Leap Slash (optional, uses same attack anim)")]
    public bool enableLeapSlash = true;
    public float leapMinRange = 3.0f;
    public float leapMaxRange = 7.0f;
    [Range(0f, 1f)] public float leapChance = 0.55f;
    public float leapForceX = 10f;
    public float leapForceY = 9f;

    [Header("Phase 2 (low HP)")]
    [Range(0.1f, 0.9f)] public float phase2AtHpPercent = 0.45f;
    public float phase2SpeedMult = 1.25f;
    public float phase2CooldownMult = 0.75f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.9f, 0.15f);
    public LayerMask groundMask;

    [Header("Visual / Animation")]
    public Transform visual;                 // assign Boss/Visual here
    public SpriteRenderer spriteRenderer;    // usually on Visual
    public Animator animator;                // usually on Visual
    public bool invertFlip = false;          // tick if sprite faces wrong direction by default

    [Header("Hitbox (enable only during attack)")]
    public GameObject attackHitbox;          // set to your sword hitbox GO (inactive by default)
    public float fallbackHitboxOnDelay = 0.08f;   // if no animation events
    public float fallbackHitboxOnTime = 0.12f;

    Rigidbody2D rb;
    Health health;

    bool activated;
    bool grounded;

    bool busy;                 // true while strafing/attacking
    float nextAttackTime;
    float nextStrafeTime;

    float facing = 1f;         // +1 right, -1 left

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        health = GetComponent<Health>();

        // Auto-find player
        if (target == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) target = p.transform;
        }

        // Auto-find Visual
        if (visual == null)
        {
            var v = transform.Find("Visual");
            if (v) visual = v;
        }

        // Force: use Animator/SpriteRenderer ONLY under Visual
        if (visual != null)
        {
            if (animator == null) animator = visual.GetComponentInChildren<Animator>(true);
            if (spriteRenderer == null) spriteRenderer = visual.GetComponentInChildren<SpriteRenderer>(true);
        }

        if (groundMask == 0) groundMask = LayerMask.GetMask("Ground");

        if (attackHitbox != null) attackHitbox.SetActive(false);

        // Safety: stopDistance must be smaller than meleeRange
        if (stopDistance >= meleeRange)
            stopDistance = Mathf.Max(0.2f, meleeRange - 0.6f);
    }

    void Update()
    {
        if (target == null) return;

        // Activate
        if (!activated)
        {
            if (Vector2.Distance(transform.position, target.position) <= activationDistance)
                activated = true;
            else
                return;
        }

        // Grounded
        if (groundCheck != null)
            grounded = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundMask);

        // Facing + flip
        UpdateFacingAndFlip();

        // Animator params
        if (animator != null)
            animator.SetFloat("speed", Mathf.Abs(GetXVelocity()));

        // Attack decision
        if (!busy && Time.time >= nextAttackTime)
        {
            float dist = Vector2.Distance(transform.position, target.position);

            // Leap in mid range sometimes (harder)
            if (enableLeapSlash && grounded && dist >= leapMinRange && dist <= leapMaxRange && Random.value < GetLeapChance())
            {
                StartCoroutine(Co_LeapSlash());
                return;
            }

            // Normal sweep
            if (dist <= meleeRange)
            {
                StartCoroutine(Co_SweepAttack());
                return;
            }
        }
    }

    void FixedUpdate()
    {
        if (!activated || target == null) return;
        if (busy) return;

        float dx = target.position.x - transform.position.x;
        float absDx = Mathf.Abs(dx);

        // If close, stop (but stopDistance is guaranteed < meleeRange)
        if (absDx <= stopDistance)
        {
            SetXVelocity(0f);
            return;
        }

        // Strafe/backstep sometimes but not spammy
        if (Time.time >= nextStrafeTime && grounded && Random.value < strafeChance)
        {
            nextStrafeTime = Time.time + strafeCooldown;
            StartCoroutine(Co_StrafeBackstep());
            return;
        }

        float dir = Mathf.Sign(dx);
        SetXVelocity(dir * GetRunSpeed());
    }

    void UpdateFacingAndFlip()
    {
        float dx = target.position.x - transform.position.x;

        if (Mathf.Abs(dx) > 0.05f)
            facing = Mathf.Sign(dx);

        if (spriteRenderer != null)
        {
            bool faceLeft = dx < 0f;
            spriteRenderer.flipX = invertFlip ? !faceLeft : faceLeft;
        }
        else if (visual != null)
        {
            float sx = Mathf.Abs(visual.localScale.x);
            float sign = invertFlip ? -facing : facing;
            visual.localScale = new Vector3(sx * sign, visual.localScale.y, visual.localScale.z);
        }
    }

    IEnumerator Co_StrafeBackstep()
    {
        EnterBusyFailsafe(2.0f);

        float dir = -facing;
        float t = 0f;

        while (t < strafeTime)
        {
            SetXVelocity(dir * strafeSpeed);
            t += Time.deltaTime;
            yield return null;
        }

        SetXVelocity(0f);
        ExitBusy();
    }

    IEnumerator Co_SweepAttack()
    {
        EnterBusyFailsafe(3.0f);

        nextAttackTime = Time.time + GetAttackCooldown();

        // stop movement to telegraph
        SetXVelocity(0f);

        if (animator != null) animator.SetTrigger("attack");

        // windup
        yield return new WaitForSeconds(windupTime);

        // If you DIDN'T add animation events yet, do fallback hitbox timing
        if (attackHitbox != null && !attackHitbox.activeSelf)
        {
            yield return new WaitForSeconds(fallbackHitboxOnDelay);
            attackHitbox.SetActive(true);
            yield return new WaitForSeconds(fallbackHitboxOnTime);
            attackHitbox.SetActive(false);
        }

        // recovery
        yield return new WaitForSeconds(recoveryTime);

        ExitBusy();
    }

    IEnumerator Co_LeapSlash()
    {
        EnterBusyFailsafe(3.5f);

        nextAttackTime = Time.time + GetAttackCooldown();

        if (animator != null) animator.SetTrigger("attack");

        // small windup
        SetXVelocity(0f);
        yield return new WaitForSeconds(windupTime);

        // leap
        SetVelocity(new Vector2(facing * (leapForceX * GetPhaseSpeedMult()), leapForceY));

        // hitbox mid-air if no animation events
        if (attackHitbox != null && !attackHitbox.activeSelf)
        {
            yield return new WaitForSeconds(0.10f);
            attackHitbox.SetActive(true);
            yield return new WaitForSeconds(0.12f);
            attackHitbox.SetActive(false);
        }

        yield return new WaitForSeconds(recoveryTime + 0.15f);

        ExitBusy();
    }

    // ===== Animation Events (BEST timing) =====
    // Add events in your Boss_Attack clip calling HitboxOn / HitboxOff
    public void HitboxOn()
    {
        if (attackHitbox != null) attackHitbox.SetActive(true);
    }

    public void HitboxOff()
    {
        if (attackHitbox != null) attackHitbox.SetActive(false);
    }

    // ===== Busy failsafe (prevents "attack once then never again") =====
    void EnterBusyFailsafe(float maxSeconds)
    {
        busy = true;
        CancelInvoke(nameof(ForceUnbusy));
        Invoke(nameof(ForceUnbusy), maxSeconds);
    }

    void ExitBusy()
    {
        CancelInvoke(nameof(ForceUnbusy));
        busy = false;
    }

    void ForceUnbusy()
    {
        busy = false;
    }

    // ===== Phase helpers =====
    float GetHpPercent()
    {
        if (health == null || health.maxHP <= 0) return 1f;
        return (float)health.currentHP / health.maxHP;
    }

    bool InPhase2() => GetHpPercent() <= phase2AtHpPercent;

    float GetPhaseSpeedMult() => InPhase2() ? phase2SpeedMult : 1f;

    float GetRunSpeed() => runSpeed * GetPhaseSpeedMult();

    float GetAttackCooldown() => attackCooldown * (InPhase2() ? phase2CooldownMult : 1f);

    float GetLeapChance() => InPhase2() ? Mathf.Min(0.9f, leapChance + 0.2f) : leapChance;

    // ===== Rigidbody velocity helpers (Unity 6 + older) =====
    float GetXVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity.x;
#else
        return rb.velocity.x;
#endif
    }

    void SetXVelocity(float x)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
#else
        rb.velocity = new Vector2(x, rb.velocity.y);
#endif
    }

    void SetVelocity(Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}
