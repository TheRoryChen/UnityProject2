using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health")]
    public int maxHP = 30;
    public int startHP = -1; // -1 = start at maxHP

    [NonSerialized] public int currentHP;

    public Action<int, int> onChange;
    public Action onDeath;

    bool isDead = false;

    void Awake()
    {
        currentHP = (startHP >= 0) ? startHP : maxHP;
        isDead = currentHP <= 0;

        Debug.Log($"[Health] Awake on {name} HP={currentHP}/{maxHP} isDead={isDead}", this);
    }

    void Start()
    {
        // Fire initial UI update AFTER everything enabled/subscribed
        onChange?.Invoke(currentHP, maxHP);
        if (isDead) onDeath?.Invoke();

        Debug.Log($"[Health] Start notify on {name} HP={currentHP}/{maxHP}", this);
    }

    void Update()
    {
        // Debug: press L to damage THIS object
        if (Input.GetKeyDown(KeyCode.L))
        {
            Debug.Log($"[Health] L pressed on {name} -> Damage(1)", this);
            Damage(1);
        }
    }

    public void Damage(int amount)
    {
        Debug.Log($"[Health] Damage({amount}) on {name} isDead={isDead} currentHP={currentHP}", this);

        if (isDead || amount <= 0) return;

        currentHP = Mathf.Max(0, currentHP - amount);
        onChange?.Invoke(currentHP, maxHP);

        if (currentHP == 0) Die();
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;

        currentHP = Mathf.Min(maxHP, currentHP + amount);
        onChange?.Invoke(currentHP, maxHP);
    }

    public void Kill()
    {
        if (isDead) return;

        currentHP = 0;
        onChange?.Invoke(currentHP, maxHP);
        Die();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        onDeath?.Invoke();
    }
}
