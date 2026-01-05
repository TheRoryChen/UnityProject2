using UnityEngine;

public class EnemyDeathReporter : MonoBehaviour
{
    Health health;
    EnemyManager manager;
    bool reported;

    void Awake()
    {
        health = GetComponent<Health>();
        manager = FindObjectOfType<EnemyManager>();

        if (health == null)
            Debug.LogError($"[EnemyDeathReporter] No Health found on {name}", this);

        if (manager == null)
            Debug.LogError($"[EnemyDeathReporter] No EnemyManager found in scene for {name}", this);
    }

    void OnEnable()
    {
        if (health != null)
            health.onDeath += HandleDeath;
    }

    void OnDisable()
    {
        if (health != null)
            health.onDeath -= HandleDeath;
    }

    void HandleDeath()
    {
        if (reported) return;
        reported = true;

        if (manager != null)
            manager.NotifyEnemyDied();
    }
}
