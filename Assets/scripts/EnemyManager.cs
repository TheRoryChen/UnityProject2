using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    int enemiesAlive;

    void Start()
    {
        enemiesAlive = FindObjectsOfType<EnemyDeathReporter>().Length;
        Debug.Log($"[EnemyManager] Enemies alive at start: {enemiesAlive}");

        if (enemiesAlive <= 0)
        {
            Debug.LogWarning("[EnemyManager] No enemies found. Loading next scene.");
            SceneLoader.Instance.LoadNext();
        }
    }

    public void NotifyEnemyDied()
    {
        enemiesAlive--;
        Debug.Log($"[EnemyManager] Enemy died. Remaining: {enemiesAlive}");

        if (enemiesAlive <= 0)
        {
            Debug.Log("[EnemyManager] All enemies dead -> LoadNext()");
            SceneLoader.Instance.LoadNext();
        }
    }
}
