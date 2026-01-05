using UnityEngine;

public class HurtFlash : MonoBehaviour
{
    public SpriteRenderer sr;
    public Color flashColor = Color.red;
    public float flashTime = 0.1f;
    Color originalColor;
    Health health;

    void Awake()
    {
        health = GetComponent<Health>();
        sr = GetComponent<SpriteRenderer>();
        originalColor = sr.color;
    }

    void OnEnable()
    {
        if (health != null)
            health.onChange += OnHealthChanged;   // FIX
    }

    void OnDisable()
    {
        if (health != null)
            health.onChange -= OnHealthChanged;
    }

    void OnHealthChanged(int currentHP, int maxHP)   // FIX
    {
        StopAllCoroutines();
        StartCoroutine(FlashRoutine());
    }

    System.Collections.IEnumerator FlashRoutine()
    {
        sr.color = flashColor;
        yield return new WaitForSeconds(flashTime);
        sr.color = originalColor;
    }
}
