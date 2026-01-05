using UnityEngine;

public class DamageOnTrigger : MonoBehaviour
{
    [Header("Damage Settings")]
    public int damage = 10;
    [Tooltip("Only objects with this tag will be damaged.")]
    public string targetTag = "Player";

    [Tooltip("If true, this hitbox can damage multiple things each time it enters.")]
    public bool damageOnEnter = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!damageOnEnter) return;

        TryDamage(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        // Optional: if you ever want continuous damage,
        // you can call TryDamage here with a cooldown.
    }

    void TryDamage(Collider2D other)
    {
        if (!other.CompareTag(targetTag)) return;

        // Look for Health on the object or its parent
        Health hp = other.GetComponent<Health>();
        if (hp == null)
            hp = other.GetComponentInParent<Health>();

        if (hp != null)
        {
            hp.Damage(damage);
        }
    }
}
