using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("UI")]
    public GameObject pausePanel;       // assign PausePanel here
    public string mainMenuScene = "MainMenu"; // exact name of your main menu scene

    public static bool IsPaused { get; private set; }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused)
                Resume();
            else
                Pause();
        }
    }

    public void Pause()
    {
        if (pausePanel != null)
            pausePanel.SetActive(true);

        Time.timeScale = 0f;   // freeze game
        IsPaused = true;
    }

    public void Resume()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;   // unfreeze
        IsPaused = false;
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;   // make sure game is unfrozen
        IsPaused = false;
        SceneManager.LoadScene(mainMenuScene);
    }
}
