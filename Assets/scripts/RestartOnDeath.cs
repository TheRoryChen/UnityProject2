using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartOnDeath : MonoBehaviour
{
    public Health health;

    void Awake()
    {
        if (health == null) health = GetComponent<Health>();
        if (health != null) health.onDeath += OnDeath;
    }

    void OnDestroy()
    {
        if (health != null) health.onDeath -= OnDeath;
    }

    void OnDeath()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
