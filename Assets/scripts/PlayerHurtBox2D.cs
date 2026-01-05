using UnityEngine;

public class PlayerHurtbox2D : MonoBehaviour
{
    public Health health;
    public int damage = 1;
    public float invulnTime = 0.5f;

    [Header("Knockback")]
    public bool applyKnockback = true;

    float nextHitTime;
    PlayerController2D playerController;

    void Awake()
    {
        if (health == null)
            health = GetComponentInParent<Health>();

        playerController = GetComponentInParent<PlayerController2D>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryDamage(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        // Optional: if you WANT damage over time while staying inside the enemy,
        // keep this. If you only want "one hit per contact", you can delete this method.
        TryDamage(other);
    }

    void TryDamage(Collider2D other)
    {
        if (Time.time < nextHitTime) return;

        // Anything tagged Enemy hurts the player
        if (!other.CompareTag("Enemy")) return;

        if (health != null)
        {
            health.Damage(damage);
            nextHitTime = Time.time + invulnTime;

            // Knock the player away from the enemy
            if (applyKnockback && playerController != null)
            {
                playerController.ApplyKnockback(other.transform.position);
            }

            Debug.Log($"Player took {damage} from {other.name}");
        }
    }
}
