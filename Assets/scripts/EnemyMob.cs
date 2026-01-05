using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class EnemyMob : MonoBehaviour
{
    [Header("Movement")]
    public Transform target;       // drag the Player transform here
    public float moveSpeed = 2.5f;

    [Header("Attack")]
    public int touchDamage = 10;
    public float knockbackForce = 4f;

    Rigidbody2D rb;
    Health health;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
    }

    void FixedUpdate()
    {
        if (target == null) return;

        // Move horizontally towards player
        Vector2 pos = rb.position;
        Vector2 targetPos = new Vector2(target.position.x, pos.y);
        Vector2 dir = (targetPos - pos).normalized;

        rb.linearVelocity = new Vector2(dir.x * moveSpeed, rb.linearVelocity.y);

        // Flip sprite to face player (optional)
        if (dir.x != 0f)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Sign(dir.x) * Mathf.Abs(s.x);
            transform.localScale = s;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;

        Health playerHp = collision.collider.GetComponent<Health>();
        if (playerHp != null)
        {
            playerHp.Damage(touchDamage);

            // simple knockback
            Rigidbody2D playerRb = collision.collider.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                Vector2 dir = (collision.collider.transform.position - transform.position).normalized;
                playerRb.AddForce(dir * knockbackForce, ForceMode2D.Impulse);
            }
        }
    }
}
